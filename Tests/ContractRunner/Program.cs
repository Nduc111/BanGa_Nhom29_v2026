using System;
using CI.Core.Domain;
using CI.Core.Session;
using CI.Core.Shared;

var settings = new Balance();
var events = new GameEventBus();
var waves = new TestWaves();
var mode = new EndlessMode(waves);
var state = GameSession.NewGame(PlayMode.Endless, 1, settings, 42);
var probe = new RecordingLoop();
using var session = new GameSession(state, settings, mode, events, (model, balance, bus) =>
{
    if (model != state || balance != settings || bus != events)
        throw new Exception("Incorrect dependencies");
    return probe;
});
Check("DI01", waves.Number == 1 && probe.Wave == waves.Definition && probe.Spawns == 1,
    "alternate wave and combat implementations receive the same initial wave");
session.SetDirection(new V2(-1, 0));
session.RequestFire();
session.RequestMissile();
session.Tick(GameSession.FixedStep);
Check("DI02", probe.Steps == 1 && probe.Fired && probe.Missile && probe.X == -1 && probe.Difficulty == 1,
    "input reaches combat once");
session.TogglePause();
session.Tick(.1f);
var saved = session.Capture("paused");
Check("DI03", probe.Steps == 1 && saved.elapsed == GameSession.FixedStep, "pause suppresses combat");
session.TogglePause();
session.Tick(GameSession.FixedStep);
Check("DI04", probe.Steps == 2 && !probe.Fired && !probe.Missile && probe.X == 0, "no stale controls");
events.Publish(GameEventKind.Item);
events.Publish(GameEventKind.Damage);
Check("DI05", probe.Resets == 1, "only damage resets combo");
session.Dispose();
events.Publish(GameEventKind.Damage);
Check("DI06", probe.Resets == 1, "disposed session ignores damage");
var second = GameSession.NewGame(PlayMode.Endless, 1, settings, 42);
using var replay = new GameSession(second, settings, mode, events, (model, _, _) => new LosingLoop(model));
replay.Tick(GameSession.FixedStep);
Check("DI07", replay.State == SessionState.Lost && session.State == SessionState.Playing && probe.Steps == 2,
    "swap implementation at composition root, original session unaffected");

static void Check(string id, bool pass, string message)
{
    Console.WriteLine(id + "\t" + (pass ? "PASS" : "FAIL") + "\t" + message);
    if (!pass) Environment.ExitCode = 1;
}

sealed class TestWaves : IWaveGenerator
{
    public int Number;
    public readonly WaveDefinition Definition = new WaveDefinition { name = "probe" };
    public WaveDefinition Generate(int wave, RandomState random)
    {
        Number = wave;
        return Definition;
    }
}

sealed class RecordingLoop : ICombatLoop
{
    public int Steps, Spawns, Resets, Difficulty;
    public float X;
    public bool Fired, Missile;
    public WaveDefinition Wave;
    public void Spawn(WaveDefinition wave) { Wave = wave; Spawns++; }
    public void ResetCombo() => Resets++;
    public void Step(float dt, V2 direction, bool fire, bool missile, int difficulty)
    {
        Steps++; X = direction.x; Fired = fire; Missile = missile; Difficulty = difficulty;
    }
}

sealed class LosingLoop : ICombatLoop
{
    private readonly GameSnapshot _state;
    public LosingLoop(GameSnapshot state) => _state = state;
    public void Spawn(WaveDefinition wave) { }
    public void ResetCombo() => _state.combo = 0;
    public void Step(float dt, V2 direction, bool fire, bool missile, int difficulty) => _state.ship.lives = 0;
}
