using System;

namespace ChronoTrap.Sim
{
    // Y grandit vers le bas, comme les lignes du fichier de niveau.
    public enum Dir : byte { North, East, South, West }

    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y) { X = x; Y = y; }

        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);
        public static bool operator ==(Cell a, Cell b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Cell a, Cell b) => !(a == b);

        public Cell Step(Dir d) => this + Offset(d);

        public static Cell Offset(Dir d)
        {
            switch (d)
            {
                case Dir.North: return new Cell(0, -1);
                case Dir.East: return new Cell(1, 0);
                case Dir.South: return new Cell(0, 1);
                default: return new Cell(-1, 0);
            }
        }

        public static Dir Opposite(Dir d) => (Dir)(((int)d + 2) & 3);

        public static int Manhattan(Cell a, Cell b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

        public bool Equals(Cell other) => this == other;
        public override bool Equals(object obj) => obj is Cell c && c == this;
        public override int GetHashCode() => X * 7919 + Y;
        public override string ToString() => "(" + X + "," + Y + ")";
    }
}
