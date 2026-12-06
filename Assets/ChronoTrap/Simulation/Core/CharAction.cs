using System;

namespace ChronoTrap.Sim
{
    public enum ActionKind : byte { Wait, Move, Ability }

    // Une intention de personnage pour un tour. C'est ce qui est enregistré dans les boucles.
    public readonly struct CharAction : IEquatable<CharAction>
    {
        public readonly ActionKind Kind;
        public readonly Dir Dir;

        private CharAction(ActionKind kind, Dir dir) { Kind = kind; Dir = dir; }

        public static readonly CharAction Wait = new CharAction(ActionKind.Wait, Dir.North);
        public static CharAction Move(Dir d) => new CharAction(ActionKind.Move, d);
        public static CharAction Ability(Dir d) => new CharAction(ActionKind.Ability, d);

        // Notation des solutions : "." attendre, "n e s w" déplacement, "N E S W" capacité.
        public string ToToken()
        {
            if (Kind == ActionKind.Wait) return ".";
            string t = "nesw".Substring((int)Dir, 1);
            return Kind == ActionKind.Ability ? t.ToUpperInvariant() : t;
        }

        public static CharAction Parse(string token)
        {
            if (token == ".") return Wait;
            if (token.Length != 1) throw new FormatException("Action inconnue : " + token);
            int i = "nesw".IndexOf(char.ToLowerInvariant(token[0]));
            if (i < 0) throw new FormatException("Action inconnue : " + token);
            return char.IsUpper(token[0]) ? Ability((Dir)i) : Move((Dir)i);
        }

        public byte Encode() => (byte)(((int)Kind << 2) | (int)Dir);
        public static CharAction Decode(byte b) => new CharAction((ActionKind)(b >> 2), (Dir)(b & 3));

        public bool Equals(CharAction other) => Kind == other.Kind && (Kind == ActionKind.Wait || Dir == other.Dir);
        public override bool Equals(object obj) => obj is CharAction a && Equals(a);
        public override int GetHashCode() => Kind == ActionKind.Wait ? 0 : Encode();
        public override string ToString() => ToToken();
    }
}
