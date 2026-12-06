using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    public enum SimEventType : byte
    {
        PlayerShot,
        PlayerHit,
        PlayerDied,
        EnemySpawned,
        EnemyHit,
        EnemyKilled,
        EnemyShot,
        BulletImpact,
        Rewind,
        RoomLocked,
        RoomCleared,
        FloorEntered,
        Victory,
    }

    public struct SimEvent
    {
        public SimEventType Type;
        public FixVec2 Pos;
        /// <summary>Position secondaire (ex : point de départ d'un rewind).</summary>
        public FixVec2 Pos2;
        public int Value;
    }

    /// <summary>
    /// Sortie à sens unique de la simulation vers la présentation (sons, particules, secousses).
    /// Ces événements NE font PAS partie de l'état : ils sont vidés à chaque tick, jamais relus par
    /// la simulation, et donc exclus du hash. La simulation n'a aucune référence vers la présentation.
    /// </summary>
    public sealed class SimEvents
    {
        private readonly List<SimEvent> _events = new List<SimEvent>();
        private readonly bool _enabled;

        public SimEvents() : this(true) { }
        private SimEvents(bool enabled) { _enabled = enabled; }

        /// <summary>Instance qui ignore tout (tests, re-simulation rapide). Ne stocke rien.</summary>
        public static readonly SimEvents Discard = new SimEvents(false);

        public int Count => _events.Count;
        public SimEvent this[int i] => _events[i];

        public void Clear() => _events.Clear();

        public void Emit(SimEventType type, FixVec2 pos, int value = 0)
        {
            if (_enabled) _events.Add(new SimEvent { Type = type, Pos = pos, Value = value });
        }

        public void Emit(SimEventType type, FixVec2 pos, FixVec2 pos2, int value = 0)
        {
            if (_enabled) _events.Add(new SimEvent { Type = type, Pos = pos, Pos2 = pos2, Value = value });
        }
    }
}
