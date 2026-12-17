using CI.Core.Combat;
using CI.Core.Session;
using CI.Core.Shared;

sealed class Pilot : IInputProvider
{
    private readonly GameSession _game;
    private readonly Balance _balance;
    private readonly int _seed;
    private readonly V2[] _directions = {
        new V2(0,0), new V2(-1,0), new V2(1,0), new V2(0,1), new V2(0,-1),
        new V2(-.7071f,.7071f), new V2(.7071f,.7071f), new V2(-.7071f,-.7071f), new V2(.7071f,-.7071f)
    };
    private V2 _move;
    private float _nextChoice;
    private bool _missile;
    private int _previousWave = -1;
    private float _lastMissile = -10;
    public Pilot(GameSession game, Balance balance, int seed) { _game = game; _balance = balance; _seed = seed; }
    public InputFrame Poll()
    {
        float now = _game.Elapsed;
        _missile = false;
        if (now >= _nextChoice)
        {
            _nextChoice = now + .055f;
            Choose();
        }
        return new InputFrame(_move, true, _missile);
    }

    private void Choose()
    {
        var ship = _game.Ship;
        float now = _game.Elapsed;
        var targets = _game.Enemies.Where(e => e.phase is not BossState.Entering and not BossState.Dying &&
            e.position.y > ship.position.y + .65f && e.position.y < 4.35f).ToArray();
        var target = targets.OrderBy(e => MathF.Abs(e.position.x - ship.position.x) * .9f +
            MathF.Abs(e.position.y - ship.position.y) * .10f + e.hp * .007f).FirstOrDefault();
        var nearLoot = _game.Items.Where(l => l.position.y > ship.position.y - .45f &&
            (l.position - ship.position).LengthSquared < 10).OrderBy(l => (l.position - ship.position).LengthSquared).FirstOrDefault();
        float desiredX = target?.position.x ?? 0;
        if (target != null)
        {
            float prediction = Math.Clamp((target.position.x - target.previous.x) * 120 * (target.position.y - ship.position.y) /
                _balance.Weapon(ship.weapon).speed, -2, 2);
            desiredX += prediction;
        }
        float desiredY = -2.45f + (_seed % 3) * .22f;
        if (nearLoot != null && nearLoot.kind != ItemKind.Drumstick)
        {
            desiredX = nearLoot.position.x;
            desiredY = Math.Clamp(nearLoot.position.y - .48f, -3.75f, -1.35f);
        }
        var threat = _game.Projectiles.Where(s => s.hostile && (s.position - ship.position).LengthSquared < 85).ToArray();
        var laserBoss = _game.Mode == PlayMode.BossRush
            ? targets.FirstOrDefault(e => e.kind == EnemyKind.Robot && (e.warning > 0 || e.laserRemaining > 0))
            : null;
        float best = float.MaxValue;
        foreach (var direction in _directions)
        {
            float cost = 0;
            for (int step = 1; step <= 7; step++)
            {
                float dt = step * .082f;
                V2 pos = ship.position + direction * _balance.shipSpeed * Math.Min(dt, .27f);
                if (Math.Abs(pos.x) > 7.55f || Math.Abs(pos.y) > 4.05f) cost += 11;
                if (step == 3) cost += MathF.Pow(pos.x - desiredX, 2) * .65f + MathF.Pow(pos.y - desiredY, 2) * 1.20f;
                if (ship.shield > dt + .05f || (ship.state == ShipState.Invulnerable && ship.stateRemaining > dt + .05f)) continue;
                if (laserBoss != null)
                {
                    float futureSweep = laserBoss.warning > 0 ? dt - laserBoss.warning : .8f - laserBoss.laserRemaining + dt;
                    float distanceBelow = laserBoss.position.y - pos.y;
                    if (futureSweep >= 0 && futureSweep <= .8f && distanceBelow > .45f)
                    {
                        float rayX = laserBoss.position.x + MathF.Tan(-.64f + 1.6f * futureSweep) * distanceBelow;
                        float gap = MathF.Abs(pos.x - rayX);
                        if (gap < .85f) cost += (.85f - gap) * 150;
                    }
                    if (laserBoss.warning > 0 && distanceBelow > 2 && MathF.Abs(pos.x - laserBoss.position.x) < distanceBelow * .78f)
                        cost += 6;
                }
                foreach (var shot in threat)
                {
                    float dist = (shot.position + shot.velocity * dt - pos).LengthSquared;
                    if (dist < .60f) cost += Math.Max(0, .60f - dist) * 160;
                }
                foreach (var enemy in targets)
                {
                    float radius = _balance.Enemy(enemy.kind).radius + .43f;
                    float dist = (enemy.position - pos).LengthSquared;
                    if (dist < radius * radius) cost += 24;
                }
            }
            if (cost >= best) continue;
            best = cost;
            _move = direction;
        }
        var boss = targets.FirstOrDefault(e => e.kind is EnemyKind.Mother or EnemyKind.Robot);
        if (_game.Mode == PlayMode.BossRush)
        {
            if (ship.missiles > 0 && laserBoss != null && laserBoss.warning > 0 && now - _lastMissile > 1.85f)
            {
                _missile = true;
                _lastMissile = now;
            }
            return;
        }
        if (ship.missiles > 0 && now - _lastMissile > 1.85f &&
            ((boss != null && boss.phase is BossState.Phase2 or BossState.Enraged && boss.hp > 50) ||
             (boss == null && (_game.LevelId is not 4 and not 6) && targets.Length >= 10 && now > 1.2f && _game.Wave != _previousWave) ||
             (best > 25 && targets.Length >= 4)))
        {
            _missile = true;
            _previousWave = _game.Wave;
            _lastMissile = now;
        }
    }
}
