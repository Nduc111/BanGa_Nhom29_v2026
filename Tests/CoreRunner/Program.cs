using CI.Core.Combat;
using CI.Core.Enemies;
using CI.Core.Session;
using CI.Core.Shared;
using System.Globalization;
using System.Text.Json;

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: CoreRunner <configs> <result.csv> [case_id_filter]");
    return 2;
}
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var configs = new Fixtures(args[0]);
var resultPath = Path.GetFullPath(args[1]);
var resultDirectory = Path.GetDirectoryName(resultPath)!;
Directory.CreateDirectory(resultDirectory);
var suite = new Suite(resultPath, args.Length > 2 ? args[2] : "");
CoreCases.RunUnits(configs, suite);
CoreCases.RunIntegration(configs, suite);
RegressionCases.Run(configs, suite);
if (args.Length == 2)
{
    SimulatedPlay.Run(configs, suite);
    SimulatedPlay.Measure(configs, resultDirectory);
}
return suite.Complete();

sealed class Suite
{
    private readonly string _path;
    private readonly string _filter;
    private readonly List<string> _lines = new()
    {
        "id,kind,requirement,target,description,verdict,elapsed_ms,actual"
    };
    private int _failed;
    public Suite(string path, string filter) { _path = path; _filter = filter; }

    public void Run(string id, string kind, string requirement, string target, string name, Action test)
    {
        if (!id.StartsWith(_filter, StringComparison.OrdinalIgnoreCase)) return;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            test();
            Record(id, kind, requirement, target, name, "PASS", timer.Elapsed.TotalMilliseconds, "Assertions matched.");
        }
        catch (Exception ex)
        {
            Record(id, kind, requirement, target, name, "FAIL", timer.Elapsed.TotalMilliseconds,
                ex.GetType().Name + ": " + ex.Message);
        }
    }

    public void Record(string id, string kind, string requirement, string target, string name,
        string verdict, double elapsedMs, string actual)
    {
        _lines.Add(string.Join(",", new[] { id, kind, requirement, target, name, verdict,
            elapsedMs.ToString("F3", CultureInfo.InvariantCulture), actual }.Select(Escape)));
        if (verdict == "FAIL") _failed++;
        Console.WriteLine(id + " " + verdict + " " + name + " | " + actual);
    }

    public int Complete()
    {
        File.WriteAllLines(_path, _lines, new System.Text.UTF8Encoding(true));
        Console.WriteLine($"Total {_lines.Count - 1}, failed {_failed}");
        return _failed == 0 && _lines.Count > 1 ? 0 : 1;
    }

    private static string Escape(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
}

static class Expect
{
    public static void True(bool actual, string name)
    {
        if (!actual) throw new InvalidOperationException(name);
    }

    public static void Equal<T>(T expected, T actual, string name)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"{name}: expected {expected}, got {actual}.");
    }

    public static void Near(float expected, float actual, string name, float tolerance = .001f)
    {
        if (!float.IsFinite(actual) || MathF.Abs(expected - actual) > tolerance)
            throw new InvalidOperationException($"{name}: expected {expected} ± {tolerance}, got {actual}.");
    }

    public static void Throws<T>(Action test) where T : Exception
    {
        try { test(); }
        catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name + ".");
    }
}

sealed class Fixtures
{
    private readonly string _root;
    private readonly JsonSerializerOptions _json = new() { IncludeFields = true };
    public Fixtures(string root) => _root = root;
    public T Read<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(_root, name)), _json)!;
    public Balance Balance() => Read<Balance>("balance.json");
    public LevelDefinition Level(int id) => Read<LevelDefinition>($"level_{id:00}.json");
    public EndlessDefinition Endless() => Read<EndlessDefinition>("endless.json");
    public static ShipSnapshot ActiveShip(int hp = 100, int lives = 3) =>
        new() { hp = hp, lives = lives, state = ShipState.Active, position = new V2(0, -3) };
    public static EnemySnapshot Stationary(EnemyKind kind, int hp, V2 position, int id = 1) =>
        new() { id = id, kind = kind, hp = hp, phase = BossState.Phase1, position = position,
            previous = position, origin = position, fireTimer = 100 };
    public static void Advance(GameSession game, int count)
    {
        for (int i = 0; i < count; i++) game.Tick(GameSession.FixedStep);
    }
}

sealed class CueRecorder : IGameEventBus
{
    public readonly List<GameEvent> Events = new();
    public event Action<GameEvent> Published;
    public void Publish(GameEventKind kind, string text = null, V2 position = default, GameCue cue = GameCue.None)
    {
        var item = new GameEvent(kind, text, position, cue);
        Events.Add(item);
        Published?.Invoke(item);
    }
    public void Publish(GameCue cue, V2 position = default) => Publish(GameEventKind.Cue, position: position, cue: cue);
    public int Count(GameCue cue) => Events.Count(e => e.Cue == cue);
}

sealed class FixedTarget : IPlayerTarget
{
    public V2 Position { get; init; }
    public V2 Velocity { get; init; }
}

sealed class NoMovement : IMovementStrategy
{
    public int Calls { get; private set; }
    public void Move(EnemySnapshot state, EnemyDefinition data, IPlayerTarget player, float dt) => Calls++;
}

sealed class FixedInput : IInputProvider
{
    public InputFrame Frame { get; init; }
    public int Calls { get; private set; }
    public InputFrame Poll() { Calls++; return Frame; }
}
