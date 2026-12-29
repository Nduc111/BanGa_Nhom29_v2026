using CI.Core.Combat;
using CI.Core.Enemies;
using CI.Core.Session;
using CI.Core.Shared;
using System.Diagnostics;

static class SimulatedPlay
{
    public static void Run(Fixtures fixtures, Suite suite)
    {
        int index = 1;
        foreach (PlayMode mode in Enum.GetValues<PlayMode>())
        {
            int levelCount = mode == PlayMode.Campaign ? 6 : 1;
            for (int level = 1; level <= levelCount; level++)
            foreach (int seed in new[] { 29, 911, 137 })
                Scenario(fixtures, suite, mode, level, seed, index++);
        }
    }

    private static void Scenario(Fixtures fixtures, Suite suite, PlayMode mode, int level, int seed, int index)
    {
        var sw = Stopwatch.StartNew();
        var balance = fixtures.Balance();
        IModeRules rules = mode switch
        {
            PlayMode.Campaign => new CampaignMode(fixtures.Level(level)),
            PlayMode.Endless => new EndlessMode(new EndlessWaveGenerator(balance, fixtures.Endless())),
            _ => new BossRushMode()
        };
        var snapshot = GameSession.NewGame(mode, level, balance, seed);
        var bus = new GameEventBus();
        var cues = new HashSet<GameCue>();
        bus.Published += item => { if (item.Cue != GameCue.None) cues.Add(item.Cue); };
        using var game = TestSessions.Open(snapshot, balance, rules, bus);
        var controller = new InputHandler(new Pilot(game, balance, seed));
        int largestWave = 0, mostProjectiles = 0;
        int invalid = 0;
        for (int tick = 0; tick < 180 * 60 && game.State == SessionState.Playing; tick++)
        {
            if (mode == PlayMode.Endless && game.WavesCompleted >= 10) break;
            controller.Poll(game);
            game.Tick(GameSession.FixedStep);
            largestWave = Math.Max(largestWave, game.Enemies.Count);
            mostProjectiles = Math.Max(mostProjectiles, game.Projectiles.Count);
            if (!float.IsFinite(game.Ship.position.x) || !float.IsFinite(game.Ship.position.y) ||
                game.Ship.hp < 0 || game.Ship.hp > balance.maxHp || game.Ship.lives < 0 ||
                game.Projectiles.Any(shot => !float.IsFinite(shot.position.x) || !float.IsFinite(shot.position.y)))
                invalid++;
        }
        bool cleared = mode == PlayMode.Endless ? game.WavesCompleted >= 10 : game.State == SessionState.Won;
        suite.Record($"SIM-{index:00}", "Gameplay simulation", mode == PlayMode.Campaign ? "UC01/UC02/UC08/R04" : "UC09",
            "GameSession + InputHandler", $"{mode} L{level} seed={seed}", cleared && invalid == 0 ? "PASS" : "FAIL",
            sw.Elapsed.TotalMilliseconds, $"State {game.State}, wave {game.Wave}, cleared {game.WavesCompleted}, " +
            $"{game.Elapsed:F1}s gameplay, score {game.Score}, lives {game.Ship.lives}, HP {game.Ship.hp}, " +
            $"enemies max {largestWave}, projectiles max {mostProjectiles}, invalid ticks {invalid}, cues {string.Join("/", cues.OrderBy(c => c))}");
    }

    public static void Measure(Fixtures fixtures, string outputDirectory)
    {
        var output = new List<string> { "case,steps,simulated_s,p50_ms,p95_ms,max_ms,managed_alloc_kb,working_set_mb,gen0_collections,invalid_steps" };
        MeasureTick(fixtures, output, "1800-step-normal", 1800, 40);
        MeasureTick(fixtures, output, "1800-step-elevated", 1800, 360);
        MeasureTick(fixtures, output, "1800-step-projectile-cap", 1800, 720);
        MeasureTick(fixtures, output, "30-min-logical-endurance", 108000, 40);
        File.WriteAllLines(Path.Combine(outputDirectory, "headless-performance.csv"), output, new System.Text.UTF8Encoding(true));
    }

    private static void MeasureTick(Fixtures fixtures, List<string> results, string name, int steps, int projectiles)
    {
        var balance = fixtures.Balance();
        var snapshot = GameSession.NewGame(PlayMode.Endless, 1, balance, 29);
        snapshot.ship.shield = (steps + 600) * GameSession.FixedStep;
        var rules = new EndlessMode(new EndlessWaveGenerator(balance, fixtures.Endless()));
        using var game = TestSessions.Open(snapshot, balance, rules, new GameEventBus());
        for (int i = 0; i < 60; i++) game.Tick(GameSession.FixedStep);
        var timings = new double[steps];
        long allocation = GC.GetAllocatedBytesForCurrentThread();
        int collections = GC.CollectionCount(0);
        int invalid = 0;
        for (int i = 0; i < steps; i++)
        {
            if (i % 120 == 0)
            {
                // Deliberate load injection outside the timed region. The real resolver handles each packet.
                for (int p = snapshot.projectiles.Count; p < projectiles; p++)
                    snapshot.projectiles.Add(new ProjectileSnapshot
                    {
                        lifetime = 3, hitsRemaining = 1, damage = 2, kind = ProjectileKind.Egg, hostile = true,
                        radius = .13f, position = new V2((p % 31 - 15) * .45f, 1 + (p % 6) * .31f),
                        velocity = new V2(.02f * (p % 3), -1.8f)
                    });
            }
            long start = Stopwatch.GetTimestamp();
            game.Tick(GameSession.FixedStep);
            timings[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (!float.IsFinite(game.Elapsed) || game.Projectiles.Count > 720 || game.Enemies.Count > 24) invalid++;
        }
        allocation = GC.GetAllocatedBytesForCurrentThread() - allocation;
        collections = GC.CollectionCount(0) - collections;
        Array.Sort(timings);
        long memory = Process.GetCurrentProcess().WorkingSet64;
        results.Add($"{name},{steps},{steps / 60.0:F2},{timings[steps / 2]:F5}," +
            $"{timings[(int)(steps * .95)]:F5},{timings[^1]:F5},{allocation / 1024.0:F1},{memory / 1048576.0:F1},{collections},{invalid}");
    }
}
