using CI.Core.Combat;
using CI.Core.Enemies;
using CI.Core.Session;
using CI.Core.Shared;

static class RegressionCases
{
    public static void Run(Fixtures fixtures, Suite suite)
    {
        suite.Run("RG-01", "Regression Core", "BG-01 / UC08", "GameSession.Tick",
            "Laser packets hurt during an active sweep", () =>
        {
            var state = LaserFixture();
            using var game = Open(state, fixtures, new CueRecorder());
            Fixtures.Advance(game, 12);
            var packet = game.Projectiles.First(shot => shot.kind == ProjectileKind.Laser);
            game.SetDirection(default);
            state.ship.position = packet.position;
            int initialHp = game.Ship.hp;
            Fixtures.Advance(game, 1);
            Expect.True(state.enemies[0].laserRemaining > 0, "Fixture still has an active sweep");
            Expect.Equal(initialHp - fixtures.Balance().Enemy(EnemyKind.Robot).damage, game.Ship.hp, "Active laser damage");
        });

        suite.Run("RG-02", "Regression Core", "BG-01 / UC03", "GameSession.Tick",
            "Missile removes laser packets before collision", () =>
        {
            var state = LaserFixture();
            using var game = Open(state, fixtures, new CueRecorder());
            Fixtures.Advance(game, 12);
            state.ship.position = game.Projectiles.First(shot => shot.kind == ProjectileKind.Laser).position;
            int initialHp = game.Ship.hp;
            game.RequestMissile();
            Fixtures.Advance(game, 1);
            Expect.Equal(BossState.Staggered, state.enemies[0].phase, "Missile interrupted Robot");
            Expect.Equal(initialHp, game.Ship.hp, "Interrupted laser caused no damage");
            Expect.True(game.Projectiles.All(shot => shot.kind != ProjectileKind.Laser), "No stale laser remains");
        });

        suite.Run("RG-03", "Regression Core", "BG-02 / R12", "GameSession constructor",
            "Reject a non-fighting return phase for a saved staggered boss", () =>
        {
            var state = LaserFixture();
            var robot = state.enemies[0];
            robot.phase = BossState.Staggered;
            robot.nextPhase = BossState.Entering;
            robot.stagger = .5f;
            Expect.Throws<GameException>(() => { using var game = Open(state, fixtures, new CueRecorder()); });
        });

        suite.Run("RG-04", "Regression Core", "BG-03 / UC08", "Boss.StaggeredState",
            "Crossing an HP threshold while staggered announces the new phase exactly once", () =>
        {
            var state = new GameSnapshot { mode = PlayMode.Campaign, levelId = 4, wave = 1, ship = Fixtures.ActiveShip() };
            var mother = Fixtures.Stationary(EnemyKind.Mother, 100, new V2(0, 2));
            mother.phase = BossState.Phase2;
            mother.summoned = true;
            state.enemies.Add(mother);
            var events = new CueRecorder();
            using var game = Open(state, fixtures, events);
            game.RequestMissile();
            Fixtures.Advance(game, 95);
            Expect.Equal(BossState.Enraged, mother.phase, "Damage crossed the quarter-health threshold");
            var phases = events.Events.Where(item => item.Kind == GameEventKind.Phase).ToArray();
            Expect.Equal(1, phases.Length, "Only the final phase is announced");
            Expect.Equal(GameCue.MotherPhase, phases[0].Cue, "Mother transition cue");
        });

        suite.Run("RG-05", "Regression Core", "BG-05 / R11", "EndlessWaveGenerator.Generate",
            "Largest supported wave and budget stay populated and bounded", () =>
        {
            var balance = fixtures.Balance();
            var rules = new EndlessDefinition { initialBudget = int.MaxValue, increasePerWave = int.MaxValue, maxEnemies = 24 };
            var wave = new EndlessWaveGenerator(balance, rules).Generate(int.MaxValue, new RandomState());
            Expect.Equal(24, wave.groups.Sum(group => group.count), "Late wave fills up to the configured cap");
        });

        suite.Run("RG-06", "Regression Core", "DOC-04 / R10", "LootTable.EnemyKilled",
            "Pity counts actual common drops and guarantees a rare item on the next defeat", () =>
        {
            var balance = fixtures.Balance();
            balance.items = new ItemDefinition[]
            {
                new() { name = "Common", weight = 100000 },
                new() { name = "Rare", weight = 1, rare = true }
            };
            var state = new GameSnapshot { pity = balance.pityLimit - 1, random = new RandomState { value = 7000 } };
            var loot = new LootTable(balance);
            loot.EnemyKilled(state, default, false);
            Expect.Equal(0, state.loot.Count, "Seeded no-drop defeat");
            Expect.Equal(balance.pityLimit - 1, state.pity, "No-drop defeat preserves pity");
            loot.EnemyKilled(state, default, true);
            Expect.Equal(balance.pityLimit, state.pity, "Common drop reaches the pity threshold");
            loot.EnemyKilled(state, default, false);
            Expect.Equal(2, state.loot.Count, "The next defeat forces an item");
            Expect.Equal(ItemKind.Crystal, state.loot[1].kind, "The forced item came from the rare table");
            Expect.Equal(0, state.pity, "Rare item resets the streak");
        });

        suite.Run("RG-07", "Regression Core", "AR-01 / R12", "GameSession.Capture",
            "A paused save captures detached ship, enemy, projectile, loot and RNG state", () =>
        {
            var state = LaserFixture();
            state.projectiles.Add(new ProjectileSnapshot { kind = ProjectileKind.Ion, hitsRemaining = 2, hitEnemies = new List<int> { 7 } });
            state.loot.Add(new LootSnapshot { kind = ItemKind.Crystal, position = new V2(1, 1) });
            using var game = Open(state, fixtures, new CueRecorder());
            game.TogglePause();
            GameSnapshot saved = game.Capture("time");
            saved.ship.hp = 1;
            saved.enemies[0].hp = 2;
            saved.projectiles[0].hitEnemies.Clear();
            saved.loot[0].position = default;
            saved.random.Next();
            Expect.Equal("time", saved.savedAt, "Save timestamp appears on copy");
            Expect.Equal(100, game.Ship.hp, "Ship HP in live session");
            Expect.Equal(450, game.Enemies[0].hp, "Enemy HP in live session");
            Expect.Equal(7, game.Projectiles[0].hitEnemies.Single(), "Live piercing hit history");
            Expect.Equal(1f, game.Items[0].position.y, "Live loot position");
            Expect.Equal(29, state.random.value, "Live RNG state");
        });

        suite.Run("RG-08", "Regression Core", "AR-01 / R09", "GameSession and IEnemyPool",
            "A replacement enemy factory supplies collidable enemies and their hit cue", () =>
        {
            var state = new GameSnapshot
            {
                mode = PlayMode.Campaign, levelId = 1, wave = 1, nextEnemyId = 1, waveDelay = 1.25f, ship = Fixtures.ActiveShip()
            };
            state.enemies.Add(Fixtures.Stationary(EnemyKind.Scout, 1, new V2(0, 1)));
            state.projectiles.Add(new ProjectileSnapshot { kind = ProjectileKind.Ion, damage = 4, radius = .08f,
                hitsRemaining = 1, lifetime = 7, position = new V2(0, 1), velocity = new V2(0, 1) });
            var balance = fixtures.Balance();
            var events = new CueRecorder();
            var pool = new EnemyPool(balance, new TestEnemyCreator(), new BossCreator());
            using var game = TestSessions.Open(state, balance, new CampaignMode(fixtures.Level(1)), events, pool);
            Fixtures.Advance(game, 1);
            Expect.Equal(0, game.Enemies.Count, "Custom target was damaged and returned to the pool");
            Expect.Equal(1, events.Count(GameCue.MetalHit), "Custom target supplied its own hit cue");
            Expect.Equal(0, events.Count(GameCue.PlasmaHit), "Default poultry cue was bypassed by polymorphism");
        });
    }

    private static GameSnapshot LaserFixture()
    {
        var state = new GameSnapshot { mode = PlayMode.Campaign, levelId = 6, wave = 1, ship = Fixtures.ActiveShip() };
        var robot = Fixtures.Stationary(EnemyKind.Robot, 450, new V2(0, 2));
        robot.warning = .01f;
        state.enemies.Add(robot);
        return state;
    }

    private static GameSession Open(GameSnapshot state, Fixtures fixtures, CueRecorder events) =>
        TestSessions.Open(state, fixtures.Balance(), new CampaignMode(fixtures.Level(state.levelId)), events);

    private sealed class TestEnemyCreator : EnemyCreator
    {
        public override Enemy CreateEnemy(EnemyKind kind, EnemyDefinition definition) =>
            new TestEnemy(definition);
    }

    private sealed class TestEnemy : Enemy
    {
        public TestEnemy(EnemyDefinition definition) : base(definition, new NoMovement(), null) { }
        public override GameCue ProjectileHitCue => GameCue.MetalHit;
    }
}
