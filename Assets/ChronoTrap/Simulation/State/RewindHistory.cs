namespace ChronoTrap.Sim
{
    /// <summary>
    /// Historique du joueur pour la capacité de rewind : buffer circulaire de mini-snapshots
    /// (position + PV) sur les N derniers ticks.
    ///
    /// Choix de stratégie (voir document) : seul le joueur remonte le temps, le monde continue.
    /// Un snapshot du sous-état joueur coûte 20 octets ; 120 ticks = 2,4 Ko, accès O(1).
    /// Le rejeu d'entrées serait ici absurde (il faudrait re-simuler tout le monde pour retrouver
    /// une seule position) et les deltas n'apporteraient presque rien sur un état aussi petit.
    ///
    /// L'historique fait partie de l'état de la simulation : il est sérialisé (dans l'ordre logique,
    /// du plus ancien au plus récent, indépendamment de la position de la tête du buffer).
    /// </summary>
    public sealed class RewindHistory
    {
        public readonly int Capacity;
        private readonly FixVec2[] _pos;
        private readonly int[] _hp;
        private int _head;   // prochain emplacement d'écriture
        public int Count { get; private set; }

        public RewindHistory(int capacity)
        {
            Capacity = capacity;
            _pos = new FixVec2[capacity];
            _hp = new int[capacity];
        }

        public void Push(FixVec2 pos, int hp)
        {
            _pos[_head] = pos;
            _hp[_head] = hp;
            _head = (_head + 1) % Capacity;
            if (Count < Capacity) Count++;
        }

        public void Clear()
        {
            _head = 0;
            Count = 0;
        }

        /// <summary>Entrée i, 0 = la plus ancienne, Count-1 = la plus récente.</summary>
        public FixVec2 PosAt(int i) => _pos[Physical(i)];
        public int HpAt(int i) => _hp[Physical(i)];

        private int Physical(int logical) => ((_head - Count + logical) % Capacity + Capacity) % Capacity;

        public void Write(StateWriter w)
        {
            w.WriteInt(Count);
            for (int i = 0; i < Count; i++)
            {
                w.WriteVec(PosAt(i));
                w.WriteInt(HpAt(i));
            }
        }

        public void ReadInto(StateReader r)
        {
            Clear();
            int count = r.ReadInt();
            for (int i = 0; i < count; i++)
            {
                FixVec2 p = r.ReadVec();
                int hp = r.ReadInt();
                Push(p, hp);
            }
        }
    }
}
