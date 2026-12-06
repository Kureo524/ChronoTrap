using System;

namespace ChronoTrap.Sim
{
    /// <summary>
    /// Nombre en virgule fixe Q47.16 stocké dans un long.
    /// Toute l'arithmétique de la simulation passe par ce type : les résultats sont
    /// identiques bit à bit sur toutes les plateformes, contrairement aux float/double
    /// (ordre des opérations, FMA, précision étendue x87, optimisations JIT...).
    /// </summary>
    [Serializable]
    public readonly struct Fix : IEquatable<Fix>, IComparable<Fix>
    {
        public const int FractionBits = 16;
        public const long OneRaw = 1L << FractionBits;

        public readonly long Raw;

        private Fix(long raw) { Raw = raw; }

        public static readonly Fix Zero = new Fix(0);
        public static readonly Fix One = new Fix(OneRaw);
        public static readonly Fix Half = new Fix(OneRaw / 2);
        /// <summary>Plus petite valeur représentable (2^-16).</summary>
        public static readonly Fix Epsilon = new Fix(1);

        public static Fix FromRaw(long raw) => new Fix(raw);
        public static Fix FromInt(int value) => new Fix((long)value << FractionBits);

        /// <summary>num / den calculé exactement en entier (ex : Ratio(3, 10) == 0.3).</summary>
        public static Fix Ratio(int num, int den) => new Fix(((long)num << FractionBits) / den);

        public static Fix operator +(Fix a, Fix b) => new Fix(a.Raw + b.Raw);
        public static Fix operator -(Fix a, Fix b) => new Fix(a.Raw - b.Raw);
        public static Fix operator -(Fix a) => new Fix(-a.Raw);
        public static Fix operator *(Fix a, Fix b) => new Fix((a.Raw * b.Raw) >> FractionBits);
        public static Fix operator *(Fix a, int b) => new Fix(a.Raw * b);
        public static Fix operator /(Fix a, Fix b) => new Fix((a.Raw << FractionBits) / b.Raw);
        public static Fix operator /(Fix a, int b) => new Fix(a.Raw / b);

        public static bool operator ==(Fix a, Fix b) => a.Raw == b.Raw;
        public static bool operator !=(Fix a, Fix b) => a.Raw != b.Raw;
        public static bool operator <(Fix a, Fix b) => a.Raw < b.Raw;
        public static bool operator >(Fix a, Fix b) => a.Raw > b.Raw;
        public static bool operator <=(Fix a, Fix b) => a.Raw <= b.Raw;
        public static bool operator >=(Fix a, Fix b) => a.Raw >= b.Raw;

        /// <summary>Partie entière arrondie vers -infini (décalage arithmétique).</summary>
        public int FloorToInt() => (int)(Raw >> FractionBits);

        public static Fix Abs(Fix a) => a.Raw < 0 ? new Fix(-a.Raw) : a;
        public static Fix Min(Fix a, Fix b) => a.Raw < b.Raw ? a : b;
        public static Fix Max(Fix a, Fix b) => a.Raw > b.Raw ? a : b;
        public static Fix Clamp(Fix v, Fix min, Fix max) => v.Raw < min.Raw ? min : (v.Raw > max.Raw ? max : v);

        /// <summary>
        /// Conversion vers float : RÉSERVÉE à la présentation (rendu, UI).
        /// La simulation ne doit jamais relire une valeur convertie.
        /// </summary>
        public float ToFloat() => Raw / (float)OneRaw;

        public bool Equals(Fix other) => Raw == other.Raw;
        public override bool Equals(object obj) => obj is Fix f && f.Raw == Raw;
        public override int GetHashCode() => Raw.GetHashCode();
        public int CompareTo(Fix other) => Raw.CompareTo(other.Raw);
        public override string ToString() => (Raw / (double)OneRaw).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
    }
}
