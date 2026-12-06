namespace ChronoTrap.Sim
{
    // PCG32. Son état fait partie de l'état de simulation (sérialisé et hashé).
    // System.Random n'est pas utilisé : son implémentation peut changer d'un runtime à l'autre.
    public sealed class DeterministicRandom
    {
        private const ulong Multiplier = 6364136223846793005UL;

        public ulong State { get; private set; }
        public ulong Increment { get; private set; }

        public DeterministicRandom(ulong seed, ulong stream = 0xDA3E39CB94B95BDBUL)
        {
            State = 0;
            Increment = (stream << 1) | 1UL;
            NextUInt();
            State += seed;
            NextUInt();
        }

        private DeterministicRandom() { }

        public static DeterministicRandom FromRawState(ulong state, ulong increment)
        {
            return new DeterministicRandom { State = state, Increment = increment };
        }

        public uint NextUInt()
        {
            ulong old = State;
            State = unchecked(old * Multiplier + Increment);
            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorShifted >> rot) | (xorShifted << ((-rot) & 31));
        }

        // Tirage par rejet pour éviter le biais du modulo.
        public int Range(int min, int maxExclusive)
        {
            uint span = (uint)(maxExclusive - min);
            if (span == 0) return min;
            uint threshold = (uint)(-span) % span;
            uint r;
            do { r = NextUInt(); } while (r < threshold);
            return min + (int)(r % span);
        }


        public void Write(StateWriter w)
        {
            w.WriteULong(State);
            w.WriteULong(Increment);
        }

        public static DeterministicRandom Read(StateReader r)
        {
            ulong state = r.ReadULong();
            ulong inc = r.ReadULong();
            return FromRawState(state, inc);
        }
    }
}
