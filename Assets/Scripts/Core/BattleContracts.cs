using CI.Core.Shared;

namespace CI.Core.Domain
{
    // The session owns the snapshot. A combat adapter updates it in place.
    public interface ICombatLoop
    {
        void Spawn(WaveDefinition wave);
        void Step(float dt, V2 direction, bool fire, bool missile, int difficulty);
        void ResetCombo();
    }

    public delegate ICombatLoop CreateCombat(GameSnapshot state, Balance balance, IGameEventBus events);

    public interface IWaveGenerator
    {
        WaveDefinition Generate(int wave, RandomState random);
    }
}
