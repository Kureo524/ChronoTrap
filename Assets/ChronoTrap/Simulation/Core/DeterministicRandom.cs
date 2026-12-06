namespace ChronoTrap.Sim
{
    /// <summary>
    /// Générateur PCG32 (O'Neill, 2014). Son état (2 x 64 bits) fait partie de l'état de la
    /// simulation : il est sérialisé dans les snapshots et inclus dans le hash.
    /// On n'utilise jamais UnityEngine.Random ni System.Random (implémentation non garantie
    /// stable entre versions de runtime).
    /// </summary>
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

        /// <summary>Entier dans [min, maxExclusive[ (rejet pour éviter le biais du modulo).</summary>
        public int Range(int min, int maxExclusive)
        {
            uint span = (uint)(maxExclusive - min);
            if (span == 0) return min;
            uint threshold = (uint)(-span) % span;
            uint r;
            do { r = NextUInt(); } while (r < threshold);
            return min + (int)(r % span);
        }

        /// <summary>Vrai avec une probabilité de percent %.</summary>
        public bool Chance(int percent) => Range(0, 100) < percent;

        /// <summary>Valeur dans [0, 1[ en virgule fixe.</summary>
        public Fix NextFix01() => Fix.FromRaw(NextUInt() & 0xFFFF);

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
