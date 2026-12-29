using CI.Core.Combat;
using CI.Core.Enemies;
using CI.Core.Session;
using CI.Core.Shared;

static class CoreCases
{
    public static void RunUnits(Fixtures f, Suite suite)
    {
        void U(string id, string requirement, string target, string name, Action action) =>
            suite.Run("UT-" + id, "Unit", requirement, target, name, action);

        U("01", "R01", "Shared.cs Health", "Clamp maximum and minimum health on construction", () =>
        {
            Expect.Equal(100, new Health(100, 135).Current, "Above maximum");
            Expect.Equal(0, new Health(100, -4).Current, "Negative initial HP");
            Expect.Equal(1, new Health(0, 1).Max, "Invalid max normalised");
        });
        U("02", "R01", "Shared.cs Health.TakeDamage", "Handle exact zero and overkill", () =>
        {
            var hp = new Health(100, 1);
            hp.TakeDamage(1);
            Expect.Equal(0, hp.Current, "Exact lethal hit");
            hp.TakeDamage(int.MaxValue);
            Expect.Equal(0, hp.Current, "Overkill boundary");
        });
        U("03", "R01", "Shared.cs Health.Heal", "Ignore negative healing and saturate above maximum", () =>
        {
            var hp = new Health(100, 98);
            hp.Heal(-10);
            Expect.Equal(98, hp.Current, "Negative healing");
            hp.Heal(int.MaxValue);
            Expect.Equal(100, hp.Current, "Overflow-safe healing");
        });
        U("04", "UC01", "Combat.cs Spaceship.Tick", "Diagonal movement has the same speed as axial movement", () =>
        {
            var ship = new Spaceship(Fixtures.ActiveShip(), f.Balance(), new CueRecorder());
            ship.Tick(.2f, new V2(1, 1));
            Expect.Near(1.24f, MathF.Sqrt((ship.Position - new V2(0, -3)).LengthSquared), "Travel distance");
            Expect.Near(ship.Position.x, ship.Position.y + 3, "45 degree direction");
        });
        U("05", "UC01", "Combat.cs Spaceship.Tick", "Clamp ship at two opposite arena corners", () =>
        {
            var ship = new Spaceship(Fixtures.ActiveShip(), f.Balance(), new CueRecorder());
            ship.Tick(40, new V2(1, 1));
            Expect.Near(7.77f, ship.Position.x, "Right boundary");
            Expect.Near(4.27f, ship.Position.y, "Upper boundary");
            ship.Tick(40, new V2(-1, -1));
            Expect.Near(-7.77f, ship.Position.x, "Left boundary");
            Expect.Near(-4.27f, ship.Position.y, "Lower boundary");
        });
        U("06", "R02", "Combat.cs Spaceship.TakeDamage", "Lethal hit costs exactly one life and one weapon level", () =>
        {
            var state = Fixtures.ActiveShip(hp: 1);
            state.level = 3;
            var bus = new CueRecorder();
            var ship = new Spaceship(state, f.Balance(), bus);
            Expect.True(ship.TakeDamage(new DamageInfo(1, default)), "Lethal collision is handled");
            Expect.True(!ship.TakeDamage(new DamageInfo(80, default)), "Second hit during explosion is blocked");
            Expect.Equal(2, state.lives, "Lost lives");
            Expect.Equal(2, state.level, "Weapon level");
            Expect.Equal(1, bus.Count(GameCue.ShipExplosion), "Explosion cue count");
        });
        U("07", "R02", "Combat.cs ShipStateMachine.Tick", "Respawn and two-second invulnerability boundary", () =>
        {
            var state = Fixtures.ActiveShip(hp: 1);
            var ship = new Spaceship(state, f.Balance(), new CueRecorder());
            ship.TakeDamage(new DamageInfo(1, default));
            ship.Tick(.549f, default);
            Expect.Equal(ShipState.Exploding, state.state, "Before respawn");
            ship.Tick(.002f, default);
            Expect.Equal(ShipState.Invulnerable, state.state, "At respawn");
            Expect.Equal(100, state.hp, "Restored HP");
            ship.Tick(1.999f, default);
            Expect.True(!ship.TakeDamage(new DamageInfo(1, default)), "Before immunity expires");
            ship.Tick(.002f, default);
            Expect.True(ship.TakeDamage(new DamageInfo(1, default)), "After immunity expires");
            Expect.Equal(99, state.hp, "Damage after expiry");
        });
        U("08", "R02", "Combat.cs Spaceship.Fire", "Exploding and destroyed ships cannot fire", () =>
        {
            var state = Fixtures.ActiveShip(hp: 1, lives: 1);
            var shots = new List<ProjectileSnapshot>();
            var emitter = new ProjectileEmitter(shots);
            var ship = new Spaceship(state, f.Balance(), new CueRecorder());
            ship.TakeDamage(new DamageInfo(1, default));
            ship.Fire(emitter);
            ship.Tick(1, default);
            Expect.Equal(ShipState.Destroyed, state.state, "Destroyed state");
            ship.Fire(emitter);
            Expect.Equal(0, shots.Count, "No bullets");
        });
        U("09", "UC01", "Combat.cs Spaceship.Fire", "Shot cooldown blocks below threshold, reopens at zero", () =>
        {
            var shots = new List<ProjectileSnapshot>();
            var emitter = new ProjectileEmitter(shots);
            var ship = new Spaceship(Fixtures.ActiveShip(), f.Balance(), new CueRecorder());
            ship.Fire(emitter);
            ship.Tick(.159f, default);
            ship.Fire(emitter);
            Expect.Equal(1, shots.Count, "Before cooldown");
            ship.Tick(.002f, default);
            ship.Fire(emitter);
            Expect.Equal(2, shots.Count, "After cooldown");
        });
        U("10", "R07", "Combat.cs Spaceship.Collect", "Crystal changes level four to five and only later gives points", () =>
        {
            var state = new GameSnapshot { ship = Fixtures.ActiveShip(), score = 10 };
            state.ship.level = 4;
            var rules = f.Balance();
            var bus = new CueRecorder();
            var ship = new Spaceship(state.ship, rules, bus);
            var score = new ScoreSystem(state, rules);
            ship.Collect(ItemKind.Crystal, score);
            Expect.Equal(5, state.ship.level, "New level");
            Expect.Equal(10L, state.score, "Score while entering level 5");
            ship.Collect(ItemKind.Crystal, score);
            Expect.Equal(510L, state.score, "Overflow crystal bonus");
            Expect.Equal(1, bus.Count(GameCue.WeaponPowerup), "Level cue");
            Expect.Equal(1, bus.Count(GameCue.PointsAward), "Points cue");
        });
        U("11", "UC02", "Combat.cs Spaceship.Collect", "Gift toggles both directions without changing level", () =>
        {
            var state = new GameSnapshot { ship = Fixtures.ActiveShip() };
            state.ship.level = 4;
            var rules = f.Balance();
            var ship = new Spaceship(state.ship, rules, new CueRecorder());
            var score = new ScoreSystem(state, rules);
            ship.Collect(ItemKind.Gift, score);
            Expect.Equal(WeaponKind.Neutron, state.ship.weapon, "First gift");
            ship.Collect(ItemKind.Gift, score);
            Expect.Equal(WeaponKind.Ion, state.ship.weapon, "Second gift");
            Expect.Equal(4, state.ship.level, "Weapon level preserved");
        });
        U("12", "UC02", "Combat.cs Spaceship.Collect/Tick", "Shield blocks hits until expiry and signals exactly once", () =>
        {
            var state = new GameSnapshot { ship = Fixtures.ActiveShip() };
            var rules = f.Balance();
            var bus = new CueRecorder();
            var ship = new Spaceship(state.ship, rules, bus);
            ship.Collect(ItemKind.Shield, new ScoreSystem(state, rules));
            ship.Tick(7.99f, default);
            Expect.True(!ship.TakeDamage(new DamageInfo(35, default)), "Shield absorbs hit");
            ship.Tick(.02f, default);
            ship.Tick(.02f, default);
            Expect.True(ship.TakeDamage(new DamageInfo(35, default)), "Hit after shield");
            Expect.Equal(65, state.ship.hp, "HP");
            Expect.Equal(1, bus.Count(GameCue.ShieldOff), "Expiry event");
        });
        U("13", "R08", "Combat.cs Spaceship.UseMissile", "Launcher caps inventory and emits one empty cue after depletion", () =>
        {
            var state = new GameSnapshot { ship = Fixtures.ActiveShip() };
            state.ship.missiles = 5;
            var rules = f.Balance();
            var bus = new CueRecorder();
            var ship = new Spaceship(state.ship, rules, bus);
            ship.Collect(ItemKind.Missile, new ScoreSystem(state, rules));
            Expect.Equal(5, state.ship.missiles, "Inventory cap");
            for (int i = 0; i < 5; i++) Expect.True(ship.UseMissile(), "Launch while inventory remains");
            Expect.True(!ship.UseMissile(), "Blocked without ammo");
            Expect.Equal(0, state.ship.missiles, "Non-negative inventory");
            Expect.Equal(1, bus.Count(GameCue.MissileEmpty), "Empty feedback");
        });
        U("14", "R06", "Combat.cs ScoreSystem", "Combo uses inclusive 1.5 second boundary and caps at five", () =>
        {
            var state = new GameSnapshot { sinceKill = 1.5f, combo = 4 };
            var score = new ScoreSystem(state, f.Balance());
            Expect.Equal(500L, score.EnemyKilled(100, 1), "Inclusive threshold");
            Expect.Equal(500L, score.EnemyKilled(100, 1), "Combo cap");
            score.Tick(1.501f);
            Expect.Equal(100L, score.EnemyKilled(100, 1), "After combo expires");
            Expect.Equal(1100L, state.score, "Cumulative score");
        });
        U("15", "R06", "Combat.cs ScoreSystem.AddScore", "Cumulative score saturates at long maximum", () =>
        {
            var state = new GameSnapshot { score = long.MaxValue - 7 };
            var score = new ScoreSystem(state, f.Balance());
            score.AddScore(9);
            score.AddScore(-10);
            Expect.Equal(long.MaxValue, state.score, "Saturated score");
        });
        U("16", "R06", "Combat.cs ScoreSystem.EnemyKilled", "Large allowed base score avoids intermediate int overflow", () =>
        {
            var state = new GameSnapshot { combo = 4, sinceKill = .1f };
            var score = new ScoreSystem(state, f.Balance());
            Expect.Equal(19327352823L, score.EnemyKilled(int.MaxValue, 9), "High-score multiplication");
        });
        U("17", "R09", "Collisions.cs ContinuousCollision.Sweep", "Fast projectile hits through target between ticks", () =>
        {
            bool result = ContinuousCollision.Sweep(new V2(-10, 0), new V2(10, 0), default, default, .5f, out float time);
            Expect.True(result, "No tunnelling");
            Expect.Near(.475f, time, "Contact time");
        });
        U("18", "R09", "Collisions.cs ContinuousCollision.Sweep", "Exact grazing contact hits, one millimetre outside misses", () =>
        {
            Expect.True(ContinuousCollision.Sweep(new V2(-2, .5f), new V2(2, .5f), default, default, .5f, out _), "Touch");
            Expect.True(!ContinuousCollision.Sweep(new V2(-2, .501f), new V2(2, .501f), default, default, .5f, out _), "Near miss");
        });
        U("19", "R09", "Collisions.cs ContinuousCollision.Sweep", "Stationary overlap and separation take separate branches", () =>
        {
            Expect.True(ContinuousCollision.Sweep(default, default, default, default, .25f, out float time), "Initial overlap");
            Expect.Near(0, time, "Immediate contact");
            Expect.True(!ContinuousCollision.Sweep(new V2(.3f, 0), new V2(.3f, 0), default, default, .25f, out _), "Stationary separation");
        });
        U("20", "R09", "Combat.cs ProjectileEmitter", "A reused projectile clears old hits and restores hostility", () =>
        {
            var shots = new List<ProjectileSnapshot>();
            var emitter = new ProjectileEmitter(shots) { Piercing = true };
            emitter.Spawn(default, new V2(0, 1), 4, ProjectileKind.Ion);
            ProjectileSnapshot original = shots.Single();
            original.hitEnemies.Add(7);
            original.hitsRemaining = 1;
            emitter.ReleaseAt(0);
            emitter.Spawn(new V2(2, 1), new V2(0, -1), 6, ProjectileKind.Egg);
            ProjectileSnapshot rented = shots.Single();
            Expect.True(ReferenceEquals(original, rented), "Pool reuse");
            Expect.True(rented.hostile && !rented.piercing && rented.hitEnemies.Count == 0 && rented.hitsRemaining == 1,
                "Reset for enemy egg");
            Expect.Near(2, rented.previous.x, "History reset");
        });
        U("21", "R10", "Combat.cs LootTable.EnemyKilled", "Pity produces a rare drop and resets its counter", () =>
        {
            var state = new GameSnapshot { pity = 12, random = new RandomState { value = 29 } };
            var rules = f.Balance();
            new LootTable(rules).EnemyKilled(state, new V2(2, 1), false);
            Expect.Equal(1, state.loot.Count, "Forced drop count");
            Expect.True(rules.Item(state.loot[0].kind).rare, "Rare item");
            Expect.Equal(0, state.pity, "Reset counter");
            Expect.Near(2, state.loot[0].position.x, "Drop origin");
        });
        U("22", "UC08", "Enemies.cs ArmoredChicken.TakeDamage", "Armour mitigation applies only to frontal non-piercing shots", () =>
        {
            var movement = new NoMovement();
            var unit = new ArmoredChicken(f.Balance().Enemy(EnemyKind.Armored), movement, null);
            unit.Reset(Fixtures.Stationary(EnemyKind.Armored, 8, default));
            unit.TakeDamage(new DamageInfo(4, new V2(0, 1)));
            Expect.Equal(7, unit.Health.Current, "Frontal reduction");
            unit.TakeDamage(new DamageInfo(4, new V2(0, 1), true));
            Expect.Equal(3, unit.Health.Current, "Piercing bypass");
            unit.TakeDamage(new DamageInfo(2, new V2(0, -1)));
            Expect.Equal(1, unit.Health.Current, "Rear exposure");
        });
        U("23", "UC08", "Enemies.cs Boss.Stagger", "Entering boss refuses stun and damage", () =>
        {
            var balance = f.Balance();
            var movement = new NoMovement();
            var boss = new Boss(balance.Enemy(EnemyKind.Mother), movement, new MotherAttack());
            var state = Fixtures.Stationary(EnemyKind.Mother, 300, default);
            state.phase = BossState.Entering;
            boss.Reset(state);
            boss.Stagger(1.5f);
            Expect.True(!boss.TakeDamage(new DamageInfo(3, default)), "Entering guard");
            Expect.Equal(BossState.Entering, state.phase, "Cannot stun entering boss");
            Expect.Equal(300, boss.Health.Current, "Entering HP");
        });
        U("24", "ALG-AIM", "Enemies.cs InterceptSolver.Aim", "Solve feasible moving-target interception", () =>
        {
            V2 aim = InterceptSolver.Aim(default, new V2(10, 0), new V2(0, 3), 5);
            Expect.Near(4f, aim.x, "X velocity in world units per second");
            Expect.Near(3f, aim.y, "Y velocity in world units per second");
        });
        U("25", "ALG-AIM", "Enemies.cs InterceptSolver.Aim", "Fallback to direct aiming when target outruns projectile", () =>
        {
            V2 aim = InterceptSolver.Aim(default, new V2(2, 0), new V2(12, 0), 5);
            Expect.Near(5, aim.x, "Fallback direct velocity");
            Expect.Near(0, aim.y, "Fallback Y");
        });
        U("26", "ALG-BEZ", "Enemies.cs BezierPath.Sample", "Arc length sampler clamps endpoint distances", () =>
        {
            var path = new BezierPath();
            path.Set(default, new V2(1, 0), new V2(2, 0), new V2(3, 0));
            Expect.Near(3, path.Length, "Length of straight Bezier");
            Expect.Near(0, path.Sample(-1).x, "Clamp at start");
            Expect.Near(1.5f, path.Sample(1.5f).x, "Midpoint");
            Expect.Near(3, path.Sample(9).x, "Clamp at end");
        });
        U("27", "R11", "Enemies.cs EndlessWaveGenerator.Generate", "Boss cadence alternates at waves ten and twenty", () =>
        {
            var generator = new EndlessWaveGenerator(f.Balance(), f.Endless());
            Expect.True(generator.Generate(9, new RandomState()).groups.All(g => !EnemyPool.IsBoss(g.kind)), "Wave nine no boss");
            Expect.Equal(EnemyKind.Mother, generator.Generate(10, new RandomState()).groups.Single().kind, "Wave ten");
            Expect.Equal(EnemyKind.Robot, generator.Generate(20, new RandomState()).groups.Single().kind, "Wave twenty");
        });
        U("28", "R11", "Enemies.cs EndlessWaveGenerator.Generate", "Very large positive Endless budget spawns a capped wave", () =>
        {
            var rules = f.Endless();
            rules.increasePerWave = int.MaxValue;
            var generator = new EndlessWaveGenerator(f.Balance(), rules);
            int population = generator.Generate(2, new RandomState()).groups.Sum(g => g.count);
            Expect.True(population >= 1 && population <= rules.maxEnemies, "Positive budget gave " + population + " enemies.");
        });
        U("29", "UC02", "Combat.cs IonBlaster/NeutronGun", "Check distinct five-level projectile patterns", () =>
        {
            var rules = f.Balance();
            var ion = new IonBlaster(rules.Weapon(WeaponKind.Ion));
            var neutron = new NeutronGun(rules.Weapon(WeaponKind.Neutron));
            var levels = new[] { 1, 1, 2, 2, 3 };
            for (int level = 1; level <= 5; level++)
            {
                var ionShots = new List<ProjectileSnapshot>();
                var spread = new List<ProjectileSnapshot>();
                ion.Fire(default, level, new ProjectileEmitter(ionShots));
                neutron.Fire(default, level, new ProjectileEmitter(spread));
                Expect.Equal(levels[level - 1], ionShots.Count, "Ion count");
                Expect.Equal(level, spread.Count, "Neutron count");
                if (level >= 2)
                    Expect.True(spread.First().velocity.x < 0 && spread.Last().velocity.x > 0, "Neutron fans out");
            }
        });
        U("30", "UC02", "Combat.cs RapidFireDecorator/PiercingDecorator", "Stack rapid fire and piercing without leaking to ordinary shots", () =>
        {
            var state = new GameSnapshot { ship = Fixtures.ActiveShip() };
            var rules = f.Balance();
            var ship = new Spaceship(state.ship, rules, new CueRecorder());
            var score = new ScoreSystem(state, rules);
            var shots = new List<ProjectileSnapshot>();
            var emitter = new ProjectileEmitter(shots);
            ship.Collect(ItemKind.Piercing, score);
            ship.Collect(ItemKind.Rapid, score);
            ship.Fire(emitter);
            Expect.Near(.1f, state.ship.cooldown, "Faster Ion cooldown");
            Expect.Equal(3, shots[0].hitsRemaining, "Piercing hits");
            Expect.True(!emitter.Piercing, "Transient emitter flag reset");
            ship.Tick(10.1f, default);
            ship.Fire(emitter);
            Expect.Equal(1, shots[1].hitsRemaining, "Ordinary shot after expiry");
            Expect.Near(.16f, state.ship.cooldown, "Ordinary cooldown after expiry");
        });
        U("31", "R09", "Collisions.cs SpatialHashGrid.Query", "A target in multiple cells is only returned once", () =>
        {
            var robot = new Boss(f.Balance().Enemy(EnemyKind.Robot), new NoMovement(), new RobotAttack());
            robot.Reset(Fixtures.Stationary(EnemyKind.Robot, 450, new V2(.9f, .9f), 11));
            var grid = new SpatialHashGrid();
            var result = new List<ITargetCollider>();
            grid.Rebuild(new ITargetCollider[] { robot });
            grid.Query(new V2(-1, -1), new V2(3, 3), .15f, result);
            Expect.Equal(1, result.Count, "Deduplicated target count");
            Expect.Equal(11, result[0].Id, "Preserved identity");
        });
    }

    public static void RunIntegration(Fixtures f, Suite suite)
    {
        void I(string id, string requirement, string target, string name, Action action) =>
            suite.Run("IT-" + id, "Integration Core", requirement, target, name, action);

        I("01", "UC01", "Combat.cs InputHandler; GameSession.Tick", "Injected input produces movement and a shot in the same session tick", () =>
        {
            var balance = f.Balance();
            var snapshot = GameSession.NewGame(PlayMode.Campaign, 1, balance, 29);
            using var game = TestSessions.Open(snapshot, balance, new CampaignMode(f.Level(1)), new CueRecorder());
            var fake = new FixedInput { Frame = new InputFrame(new V2(1, 0), true, false) };
            new InputHandler(fake).Poll(game);
            game.Tick(GameSession.FixedStep);
            Expect.Equal(1, fake.Calls, "Input poll count");
            Expect.True(game.Ship.position.x > .05f, "Applied ship movement");
            Expect.Equal(ProjectileKind.Ion, game.Projectiles.Single().kind, "Normal projectile emitted");
        });
        I("02", "UC07/R12", "GameSession.TogglePause/Capture", "Pause freezes simulation and only paused sessions can be captured", () =>
        {
            var balance = f.Balance();
            var snapshot = GameSession.NewGame(PlayMode.Campaign, 1, balance, 29);
            using var game = TestSessions.Open(snapshot, balance, new CampaignMode(f.Level(1)), new CueRecorder());
            game.Tick(.05f);
            Expect.Throws<GameException>(() => game.Capture("active"));
            game.TogglePause();
            float time = game.Elapsed;
            game.RequestFire();
            game.RequestMissile();
            Fixtures.Advance(game, 120);
            Expect.Near(time, game.Elapsed, "Paused time");
            Expect.Equal(0, game.Projectiles.Count, "No actions while paused");
            Expect.Equal("qa", game.Capture("qa").savedAt, "Saved while paused");
            game.TogglePause();
            Fixtures.Advance(game, 1);
            Expect.True(game.Elapsed > time, "Resume advances time");
            Expect.Equal(2, game.Ship.missiles, "Blocked missile");
        });
        I("03", "R04/R06/R10", "Collisions.cs CombatResolver; GameSession.ResolveDefeatedEnemies", "Final collision produces score, a drop, and victory", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            snapshot.pity = 12;
            snapshot.enemies.Add(Fixtures.Stationary(EnemyKind.Scout, 1, new V2(0, 1)));
            snapshot.projectiles.Add(Shot(ProjectileKind.Ion, new V2(0, 1), damage: 4));
            var bus = new CueRecorder();
            using var game = TestSessions.Open(snapshot, balance, SingleWave(), bus);
            Fixtures.Advance(game, 1);
            Expect.Equal(SessionState.Won, game.State, "Final outcome");
            Expect.Equal(100L, game.Score, "Score from the projectile kill");
            Expect.Equal(1, game.Items.Count, "Item from the defeated enemy");
            Expect.Equal(1, bus.Count(GameCue.ChickenDefeat), "Kill event");
        });
        I("04", "R03/R05", "GameSession.EvaluateOutcome", "Tie in the final tick is a loss", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            snapshot.ship.hp = snapshot.ship.lives = 1;
            snapshot.enemies.Add(Fixtures.Stationary(EnemyKind.Scout, 1, new V2(0, 1)));
            snapshot.projectiles.Add(Shot(ProjectileKind.Ion, new V2(0, 1), damage: 4));
            snapshot.projectiles.Add(Shot(ProjectileKind.Egg, snapshot.ship.position, damage: 3, hostile: true));
            var bus = new CueRecorder();
            using var game = TestSessions.Open(snapshot, balance, SingleWave(), bus);
            Fixtures.Advance(game, 1);
            Expect.Equal(0, game.Enemies.Count, "Final enemy destroyed");
            Expect.Equal(0, game.Ship.lives, "Final life lost");
            Expect.Equal(SessionState.Lost, game.State, "Tie must count as loss");
            Expect.Equal(1, bus.Events.Count(x => x.Kind == GameEventKind.Outcome), "One final outcome");
        });
        I("05", "R08/UC08", "GameSession.LaunchMissile; Enemies.cs Boss.TakeMissile", "Missile hurts both systems and stuns a boss", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            snapshot.enemies.Add(Fixtures.Stationary(EnemyKind.Mother, 300, new V2(0, 2)));
            snapshot.enemies.Add(Fixtures.Stationary(EnemyKind.Scout, 3, new V2(2, 2), 2));
            var bus = new CueRecorder();
            using var game = TestSessions.Open(snapshot, balance, SingleWave(), bus);
            game.RequestMissile();
            Fixtures.Advance(game, 1);
            var boss = game.Enemies.Single();
            Expect.Equal(270, boss.hp, "Thirty percent of missile damage");
            Expect.Equal(BossState.Staggered, boss.phase, "Boss stun");
            Expect.True(boss.stagger > 1.4f, "Stun time");
            Expect.Equal(1, game.Ship.missiles, "One missile consumed");
            Expect.Equal(1, bus.Count(GameCue.MissileExplosion), "Missile feedback cue");
        });
        I("06", "R09/R06", "Collisions.cs CombatResolver; GameSession.OnEvent", "Enemy egg damages the ship and resets combo", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            snapshot.combo = 4;
            snapshot.enemies.Add(Fixtures.Stationary(EnemyKind.Scout, 3, new V2(1, 2)));
            snapshot.projectiles.Add(Shot(ProjectileKind.Egg, snapshot.ship.position, damage: 6, hostile: true));
            var bus = new CueRecorder();
            using var game = TestSessions.Open(snapshot, balance, SingleWave(), bus);
            Fixtures.Advance(game, 1);
            Expect.Equal(94, game.Ship.hp, "HP decreased");
            Expect.Equal(1, game.Combo, "Combo reset");
            Expect.Equal(1, bus.Count(GameCue.EggSplat), "Impact feedback");
            Expect.Equal(0, game.Projectiles.Count, "Egg removed");
        });
        I("07", "R09/UC02", "Collisions.cs CombatResolver; Combat.cs Spaceship", "Shield protects ship while colliding with a diver", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            snapshot.ship.shield = 1;
            snapshot.enemies.Add(Fixtures.Stationary(EnemyKind.Diver, 3, snapshot.ship.position));
            using var game = TestSessions.Open(snapshot, balance, SingleWave(), new CueRecorder());
            Fixtures.Advance(game, 1);
            Expect.Equal(100, game.Ship.hp, "Shield protects");
            Expect.Equal(0, game.Enemies.Count, "Diver destroyed");
            Expect.Equal(SessionState.Won, game.State, "Collision resolved in same tick");
        });
        I("08", "UC02", "GameSession.TickItems; Spaceship.Collect", "Overlap collects one drumstick and extends combo", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            snapshot.combo = 4;
            snapshot.sinceKill = 1.1f;
            snapshot.enemies.Add(Fixtures.Stationary(EnemyKind.Scout, 3, new V2(2, 2)));
            snapshot.loot.Add(new LootSnapshot { kind = ItemKind.Drumstick, position = snapshot.ship.position });
            var bus = new CueRecorder();
            using var game = TestSessions.Open(snapshot, balance, SingleWave(), bus);
            Fixtures.Advance(game, 3);
            Expect.Equal(50L, game.Score, "One score award");
            Expect.Equal(4, game.Combo, "Combo preserved");
            Expect.True(snapshot.sinceKill < .1f, "Combo timer refreshed");
            Expect.Equal(1, bus.Count(GameCue.DrumstickPickup), "Single collect event");
        });
        I("09", "R04", "GameSession.EvaluateOutcome/SpawnNextWave", "Wave only advances after the configured gap", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            snapshot.waveDelay = 1.25f;
            using var game = TestSessions.Open(snapshot, balance, new CampaignMode(f.Level(1)), new CueRecorder());
            Fixtures.Advance(game, 70);
            Expect.Equal(1, game.Wave, "Before 1.25-second gap");
            Fixtures.Advance(game, 8);
            Expect.Equal(2, game.Wave, "After 1.25-second gap");
            Expect.Equal(1, game.WavesCompleted, "Completed-wave state");
            Expect.True(game.Enemies.Count > 0, "Spawned the configured wave");
        });
        I("10", "UC08", "Enemies.cs Boss.Transition/StaggeredState", "Resuming the same boss phase emits no new transition", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            var boss = Fixtures.Stationary(EnemyKind.Mother, 160, new V2(0, 2));
            boss.phase = BossState.Phase2;
            boss.summoned = true;
            snapshot.enemies.Add(boss);
            var bus = new CueRecorder();
            using var game = TestSessions.Open(snapshot, balance, SingleWave(), bus);
            game.RequestMissile();
            Fixtures.Advance(game, 95);
            Expect.Equal(BossState.Phase2, game.Enemies.Single().phase, "Boss resumes same phase");
            Expect.Equal(0, bus.Count(GameCue.MotherPhase), "Spurious phase transition");
        });
        I("11", "UC08/R09", "Enemies.cs Boss.SweepLaser; BattleSceneArt.DrawLaser", "Laser packets cannot harm after the beam is extinguished", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            var robot = Fixtures.Stationary(EnemyKind.Robot, 450, new V2(0, 2));
            robot.warning = .01f;
            snapshot.enemies.Add(robot);
            var bus = new CueRecorder();
            using var game = TestSessions.Open(snapshot, balance, SingleWave(), bus);
            ProjectileSnapshot survivor = null;
            for (int i = 0; i < 64; i++)
            {
                Fixtures.Advance(game, 1);
                if (bus.Count(GameCue.LaserSweep) == 0 || robot.laserRemaining > 0) continue;
                survivor = game.Projectiles.FirstOrDefault(p => p.kind == ProjectileKind.Laser &&
                    MathF.Abs(p.position.x) < 7 && MathF.Abs(p.position.y) < 4);
                break;
            }
            Expect.True(bus.Count(GameCue.LaserSweep) == 1, "Test must first exercise the sweep");
            if (survivor != null)
            {
                int hp = game.Ship.hp;
                game.Ship.position = survivor.position;
                Fixtures.Advance(game, 1);
                throw new InvalidOperationException("Beam timer 0 with a laser packet in arena. HP changed from " +
                    hp + " to " + game.Ship.hp + " after moving the fixture ship onto it.");
            }
        });
        I("12", "R12", "GameSession constructor", "Legacy saves route untyped active player shots and eggs", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            snapshot.ship.weapon = WeaponKind.Neutron;
            var bolt = Shot(ProjectileKind.Unknown, new V2(1, 0), damage: 4);
            var egg = Shot(ProjectileKind.Unknown, new V2(2, 1), damage: 6, hostile: true);
            egg.radius = .13f;
            snapshot.projectiles.Add(bolt);
            snapshot.projectiles.Add(egg);
            using var game = TestSessions.Open(snapshot, balance, SingleWave(), new CueRecorder());
            Expect.Equal(ProjectileKind.Neutron, game.Projectiles[0].kind, "Legacy player projectile");
            Expect.Equal(ProjectileKind.Egg, game.Projectiles[1].kind, "Legacy hostile projectile");
            Expect.True(!game.Projectiles[0].hostile && game.Projectiles[1].hostile, "Friendly/enemy flags");
        });
        I("13", "UC10", "GameSession.NewGame; Spaceship", "Replay starts with fresh HP, ammo, score, and wave", () =>
        {
            var balance = f.Balance();
            var old = FixtureGame();
            old.ship.hp = 32;
            old.ship.missiles = 0;
            old.ship.level = 5;
            old.score = 999;
            old.wave = 3;
            using (var oldGame = TestSessions.Open(old, balance, new CampaignMode(f.Level(1)), new CueRecorder()))
                Fixtures.Advance(oldGame, 1);
            var snapshot = GameSession.NewGame(PlayMode.Campaign, 1, balance, 29);
            using var game = TestSessions.Open(snapshot, balance, new CampaignMode(f.Level(1)), new CueRecorder());
            Expect.Equal(100, game.Ship.hp, "Full HP");
            Expect.Equal(2, game.Ship.missiles, "Fresh ammo");
            Expect.Equal(1, game.Ship.level, "Reset gun level");
            Expect.Equal(0L, game.Score, "Fresh score");
            Expect.Equal(1, game.Wave, "First wave only");
        });
        I("14", "R01/UC09", "GameSession.NewGame; BossRushMode", "Boss Rush starts with one life and alternating bosses", () =>
        {
            var balance = f.Balance();
            var snapshot = GameSession.NewGame(PlayMode.BossRush, 1, balance, 29);
            var mode = new BossRushMode();
            using var game = TestSessions.Open(snapshot, balance, mode, new CueRecorder());
            Expect.Equal(1, game.Ship.lives, "Boss Rush lives");
            Expect.Equal(EnemyKind.Mother, game.Enemies.Single().kind, "First boss");
            Expect.True(!mode.Complete(1), "Second boss required");
            Expect.Equal(EnemyKind.Robot, mode.Wave(2, new RandomState()).groups.Single().kind, "Second boss");
        });
        I("15", "UC08/R12", "Enemies.cs Boss.StaggeredState; GameSession.Tick", "Malformed next-phase fixture remains safe at stun expiry", () =>
        {
            var balance = f.Balance();
            var snapshot = FixtureGame();
            var boss = Fixtures.Stationary(EnemyKind.Robot, 400, new V2(0, 2));
            boss.phase = BossState.Staggered;
            boss.stagger = .005f;
            boss.nextPhase = (BossState)99;
            snapshot.enemies.Add(boss);
            try
            {
                using var game = TestSessions.Open(snapshot, balance, SingleWave(), new CueRecorder());
                Fixtures.Advance(game, 3);
                Expect.True(Enum.IsDefined(typeof(BossState), game.Enemies.Single().phase), "Malformed enum propagated");
            }
            catch (GameException)
            {
                // A controlled rejection at the boundary is also an acceptable result.
            }
        });
    }

    private static CampaignMode SingleWave() => new CampaignMode(new LevelDefinition
    {
        difficulty = 1,
        waves = new[] { new WaveDefinition { name = "QA", groups = new[] { new EnemyGroup { kind = EnemyKind.Scout, count = 1 } } } }
    });
    private static GameSnapshot FixtureGame() => new()
    {
        levelId = 1, wave = 1, ship = Fixtures.ActiveShip(), nextEnemyId = 21, sinceKill = 2
    };
    private static ProjectileSnapshot Shot(ProjectileKind kind, V2 position, int damage, bool hostile = false) =>
        new() { kind = kind, position = position, previous = position, damage = damage, hostile = hostile,
            lifetime = 7, hitsRemaining = 1, radius = .1f };
}
