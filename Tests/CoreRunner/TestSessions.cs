using CI.Core.Combat;
using CI.Core.Enemies;
using CI.Core.Session;
using CI.Core.Shared;

static class TestSessions
{
    public static GameSession Open(GameSnapshot state, Balance balance, IModeRules mode, IGameEventBus events,
        IEnemyPool pool = null) =>
        new GameSession(state, balance, mode, events, (snapshot, settings, bus) =>
            new CombatLoop(snapshot, settings, bus, pool ?? EnemyPool.CreateDefault(settings)));
}
