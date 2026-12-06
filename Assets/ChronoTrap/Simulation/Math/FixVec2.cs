using System;

namespace ChronoTrap.Sim
{
    [Serializable]
    public readonly struct FixVec2 : IEquatable<FixVec2>
    {
        public readonly Fix X;
        public readonly Fix Y;

        public FixVec2(Fix x, Fix y) { X = x; Y = y; }

        public static readonly FixVec2 Zero = new FixVec2(Fix.Zero, Fix.Zero);

        public static FixVec2 FromInt(int x, int y) => new FixVec2(Fix.FromInt(x), Fix.FromInt(y));

        public static FixVec2 operator +(FixVec2 a, FixVec2 b) => new FixVec2(a.X + b.X, a.Y + b.Y);
        public static FixVec2 operator -(FixVec2 a, FixVec2 b) => new FixVec2(a.X - b.X, a.Y - b.Y);
        public static FixVec2 operator -(FixVec2 a) => new FixVec2(-a.X, -a.Y);
        public static FixVec2 operator *(FixVec2 a, Fix s) => new FixVec2(a.X * s, a.Y * s);
        public static FixVec2 operator /(FixVec2 a, Fix s) => new FixVec2(a.X / s, a.Y / s);
        public static bool operator ==(FixVec2 a, FixVec2 b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(FixVec2 a, FixVec2 b) => !(a == b);

        public Fix LengthSquared() => X * X + Y * Y;
        public Fix Length() => FixMath.Sqrt(LengthSquared());

        /// <summary>Vecteur unitaire, ou Zero si la longueur est nulle.</summary>
        public FixVec2 Normalized()
        {
            Fix len = Length();
            return len.Raw == 0 ? Zero : new FixVec2(X / len, Y / len);
        }

        public static Fix Dot(FixVec2 a, FixVec2 b) => a.X * b.X + a.Y * b.Y;
        public static Fix DistanceSquared(FixVec2 a, FixVec2 b) => (a - b).LengthSquared();

        /// <summary>Rotation par un angle exprimé en 1/256e de tour (table de sinus fixe).</summary>
        public FixVec2 Rotate(int angle256)
        {
            Fix c = FixMath.Cos(angle256);
            Fix s = FixMath.Sin(angle256);
            return new FixVec2(X * c - Y * s, X * s + Y * c);
        }

        public bool Equals(FixVec2 other) => this == other;
        public override bool Equals(object obj) => obj is FixVec2 v && v == this;
        public override int GetHashCode() => X.GetHashCode() * 397 ^ Y.GetHashCode();
        public override string ToString() => "(" + X + ", " + Y + ")";
    }
}
