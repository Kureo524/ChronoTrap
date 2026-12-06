namespace ChronoTrap.Sim
{
    /// <summary>
    /// Fonctions mathématiques déterministes en virgule fixe.
    /// Les angles sont exprimés en 1/256e de tour (0..255) : la visée du joueur est
    /// quantifiée sur 256 directions côté présentation, la simulation ne voit jamais d'angle flottant.
    /// </summary>
    public static class FixMath
    {
        /// <summary>
        /// sin(2*pi*i/256) * 65536, arrondi. Table générée hors-ligne puis figée dans le code :
        /// aucun appel à Math.Sin à l'exécution, donc aucune variation possible entre plateformes.
        /// </summary>
        private static readonly int[] SinTable =
        {
            0, 1608, 3216, 4821, 6424, 8022, 9616, 11204,
            12785, 14359, 15924, 17479, 19024, 20557, 22078, 23586,
            25080, 26558, 28020, 29466, 30893, 32303, 33692, 35062,
            36410, 37736, 39040, 40320, 41576, 42806, 44011, 45190,
            46341, 47464, 48559, 49624, 50660, 51665, 52639, 53581,
            54491, 55368, 56212, 57022, 57798, 58538, 59244, 59914,
            60547, 61145, 61705, 62228, 62714, 63162, 63572, 63944,
            64277, 64571, 64827, 65043, 65220, 65358, 65457, 65516,
            65536, 65516, 65457, 65358, 65220, 65043, 64827, 64571,
            64277, 63944, 63572, 63162, 62714, 62228, 61705, 61145,
            60547, 59914, 59244, 58538, 57798, 57022, 56212, 55368,
            54491, 53581, 52639, 51665, 50660, 49624, 48559, 47464,
            46341, 45190, 44011, 42806, 41576, 40320, 39040, 37736,
            36410, 35062, 33692, 32303, 30893, 29466, 28020, 26558,
            25080, 23586, 22078, 20557, 19024, 17479, 15924, 14359,
            12785, 11204, 9616, 8022, 6424, 4821, 3216, 1608,
            0, -1608, -3216, -4821, -6424, -8022, -9616, -11204,
            -12785, -14359, -15924, -17479, -19024, -20557, -22078, -23586,
            -25080, -26558, -28020, -29466, -30893, -32303, -33692, -35062,
            -36410, -37736, -39040, -40320, -41576, -42806, -44011, -45190,
            -46341, -47464, -48559, -49624, -50660, -51665, -52639, -53581,
            -54491, -55368, -56212, -57022, -57798, -58538, -59244, -59914,
            -60547, -61145, -61705, -62228, -62714, -63162, -63572, -63944,
            -64277, -64571, -64827, -65043, -65220, -65358, -65457, -65516,
            -65536, -65516, -65457, -65358, -65220, -65043, -64827, -64571,
            -64277, -63944, -63572, -63162, -62714, -62228, -61705, -61145,
            -60547, -59914, -59244, -58538, -57798, -57022, -56212, -55368,
            -54491, -53581, -52639, -51665, -50660, -49624, -48559, -47464,
            -46341, -45190, -44011, -42806, -41576, -40320, -39040, -37736,
            -36410, -35062, -33692, -32303, -30893, -29466, -28020, -26558,
            -25080, -23586, -22078, -20557, -19024, -17479, -15924, -14359,
            -12785, -11204, -9616, -8022, -6424, -4821, -3216, -1608,
        };

        public static Fix Sin(int angle256) => Fix.FromRaw(SinTable[angle256 & 255]);
        public static Fix Cos(int angle256) => Fix.FromRaw(SinTable[(angle256 + 64) & 255]);

        /// <summary>Vecteur unitaire pointant dans la direction donnée (0 = +X, 64 = +Y).</summary>
        public static FixVec2 Direction(int angle256) => new FixVec2(Cos(angle256), Sin(angle256));

        /// <summary>Racine carrée exacte (arrondie vers le bas) par méthode bit à bit sur entiers.</summary>
        public static Fix Sqrt(Fix value)
        {
            if (value.Raw <= 0) return Fix.Zero;
            // sqrt(raw / 2^16) * 2^16 == sqrt(raw * 2^16)
            return Fix.FromRaw((long)ISqrt((ulong)value.Raw << Fix.FractionBits));
        }

        public static ulong ISqrt(ulong n)
        {
            ulong result = 0;
            ulong bit = 1UL << 62;
            while (bit > n) bit >>= 2;
            while (bit != 0)
            {
                if (n >= result + bit)
                {
                    n -= result + bit;
                    result = (result >> 1) + bit;
                }
                else
                {
                    result >>= 1;
                }
                bit >>= 2;
            }
            return result;
        }

        /// <summary>
        /// Angle (0..255) le plus proche d'un vecteur, par recherche sur la table : pas d'atan2 flottant.
        /// </summary>
        public static int AngleOf(FixVec2 v)
        {
            if (v.X.Raw == 0 && v.Y.Raw == 0) return 0;
            int best = 0;
            Fix bestDot = Fix.FromRaw(long.MinValue);
            for (int a = 0; a < 256; a++)
            {
                Fix d = v.X * Cos(a) + v.Y * Sin(a);
                if (d > bestDot) { bestDot = d; best = a; }
            }
            return best;
        }
    }
}
