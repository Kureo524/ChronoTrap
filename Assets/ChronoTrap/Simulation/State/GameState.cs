namespace ChronoTrap.Sim
{
    public sealed class CharacterState
    {
        public CharacterType Type;
        public Cell Pos;
        public bool Present;   // false tant que sa boucle n'a pas commencé
        public bool Captured;

        public bool Active => Present && !Captured;
    }

    public sealed class CrateState
    {
        public Cell Pos;
        public bool Heavy;
        public bool Sunk;      // tombé dans un trou, qu'il comble
    }

    public sealed class SentinelState
    {
        public Cell Pos;
        public Dir Facing;
        public bool Erratic;
    }

    // État complet d'un tour. Tout ce qui influence la suite est ici et est sérialisé
    // dans Write, donc dans le hash. Le LevelDef est immuable et partagé.
    public sealed class GameState
    {
        public const int FreezeTurns = 3;

        public LevelDef Level;
        public int Turn;
        public bool Won;
        public DeterministicRandom Rng;
        public CharacterState[] Characters;
        public CrateState[] Crates;
        public SentinelState[] Sentinels;
        public bool[] DoorOpen;
        public int[] DoorFrozen;
        public bool[] PitFilled;

        public static GameState Initial(LevelDef level, int presentCharacters)
        {
            var s = new GameState
            {
                Level = level,
                Rng = new DeterministicRandom(level.Seed),
                Characters = new CharacterState[level.Roster.Count],
                Crates = new CrateState[level.Crates.Count],
                Sentinels = new SentinelState[level.Sentinels.Count],
                DoorOpen = new bool[level.Doors.Count],
                DoorFrozen = new int[level.Doors.Count],
                PitFilled = new bool[level.Pits.Count],
            };
            for (int i = 0; i < s.Characters.Length; i++)
                s.Characters[i] = new CharacterState { Type = level.Roster[i], Pos = level.Spawns[i], Present = i < presentCharacters };
            for (int i = 0; i < s.Crates.Length; i++)
                s.Crates[i] = new CrateState { Pos = level.Crates[i].Cell, Heavy = level.Crates[i].Heavy };
            for (int i = 0; i < s.Sentinels.Length; i++)
                s.Sentinels[i] = new SentinelState { Pos = level.Sentinels[i].Cell, Facing = level.Sentinels[i].Facing, Erratic = level.Sentinels[i].Erratic };
            return s;
        }

        public GameState Clone()
        {
            var c = new GameState
            {
                Level = Level,
                Turn = Turn,
                Won = Won,
                Rng = DeterministicRandom.FromRawState(Rng.State, Rng.Increment),
                Characters = new CharacterState[Characters.Length],
                Crates = new CrateState[Crates.Length],
                Sentinels = new SentinelState[Sentinels.Length],
                DoorOpen = (bool[])DoorOpen.Clone(),
                DoorFrozen = (int[])DoorFrozen.Clone(),
                PitFilled = (bool[])PitFilled.Clone(),
            };
            for (int i = 0; i < Characters.Length; i++)
            {
                CharacterState o = Characters[i];
                c.Characters[i] = new CharacterState { Type = o.Type, Pos = o.Pos, Present = o.Present, Captured = o.Captured };
            }
            for (int i = 0; i < Crates.Length; i++)
                c.Crates[i] = new CrateState { Pos = Crates[i].Pos, Heavy = Crates[i].Heavy, Sunk = Crates[i].Sunk };
            for (int i = 0; i < Sentinels.Length; i++)
                c.Sentinels[i] = new SentinelState { Pos = Sentinels[i].Pos, Facing = Sentinels[i].Facing, Erratic = Sentinels[i].Erratic };
            return c;
        }

        public void Write(StateWriter w)
        {
            w.WriteInt(Turn);
            w.WriteBool(Won);
            Rng.Write(w);
            foreach (CharacterState ch in Characters)
            {
                w.WriteByte((byte)ch.Type);
                WriteCell(w, ch.Pos);
                w.WriteBool(ch.Present);
                w.WriteBool(ch.Captured);
            }
            foreach (CrateState cr in Crates)
            {
                WriteCell(w, cr.Pos);
                w.WriteBool(cr.Heavy);
                w.WriteBool(cr.Sunk);
            }
            foreach (SentinelState se in Sentinels)
            {
                WriteCell(w, se.Pos);
                w.WriteByte((byte)se.Facing);
                w.WriteBool(se.Erratic);
            }
            for (int i = 0; i < DoorOpen.Length; i++)
            {
                w.WriteBool(DoorOpen[i]);
                w.WriteInt(DoorFrozen[i]);
            }
            foreach (bool filled in PitFilled) w.WriteBool(filled);
        }

        // Inverse de Write. Le niveau n'est pas sérialisé : il est fourni par l'appelant.
        public static GameState Read(StateReader r, LevelDef level)
        {
            var s = Initial(level, 0);
            s.Turn = r.ReadInt();
            s.Won = r.ReadBool();
            s.Rng = DeterministicRandom.Read(r);
            foreach (CharacterState ch in s.Characters)
            {
                ch.Type = (CharacterType)r.ReadByte();
                ch.Pos = ReadCell(r);
                ch.Present = r.ReadBool();
                ch.Captured = r.ReadBool();
            }
            foreach (CrateState cr in s.Crates)
            {
                cr.Pos = ReadCell(r);
                cr.Heavy = r.ReadBool();
                cr.Sunk = r.ReadBool();
            }
            foreach (SentinelState se in s.Sentinels)
            {
                se.Pos = ReadCell(r);
                se.Facing = (Dir)r.ReadByte();
                se.Erratic = r.ReadBool();
            }
            for (int i = 0; i < s.DoorOpen.Length; i++)
            {
                s.DoorOpen[i] = r.ReadBool();
                s.DoorFrozen[i] = r.ReadInt();
            }
            for (int i = 0; i < s.PitFilled.Length; i++) s.PitFilled[i] = r.ReadBool();
            return s;
        }

        public byte[] Serialize()
        {
            var w = new StateWriter(256);
            Write(w);
            return w.ToArray();
        }

        private static Cell ReadCell(StateReader r) => new Cell(r.ReadInt(), r.ReadInt());

        private static void WriteCell(StateWriter w, Cell c)
        {
            w.WriteInt(c.X);
            w.WriteInt(c.Y);
        }

        public int SizeInBytes()
        {
            var w = new StateWriter(256);
            Write(w);
            return w.Length;
        }

        public ulong ComputeHash()
        {
            var w = new StateWriter(256);
            Write(w);
            return w.ComputeHash();
        }

        // --- Requêtes sur l'occupation des cases

        public int CharacterAt(Cell c)
        {
            for (int i = 0; i < Characters.Length; i++)
                if (Characters[i].Active && Characters[i].Pos == c) return i;
            return -1;
        }

        public int CrateAt(Cell c)
        {
            for (int i = 0; i < Crates.Length; i++)
                if (!Crates[i].Sunk && Crates[i].Pos == c) return i;
            return -1;
        }

        public int SentinelAt(Cell c)
        {
            for (int i = 0; i < Sentinels.Length; i++)
                if (Sentinels[i].Pos == c) return i;
            return -1;
        }

        public int DoorAt(Cell c)
        {
            for (int i = 0; i < Level.Doors.Count; i++)
                if (Level.Doors[i].Cell == c) return i;
            return -1;
        }

        public bool IsOpenPit(Cell c)
        {
            int p = Level.PitIndex(c);
            return p >= 0 && !PitFilled[p];
        }

        // Case sur laquelle on peut marcher, en ignorant ce qui l'occupe.
        public bool IsGround(Cell c)
        {
            TileType t = Level.TileAt(c);
            if (t == TileType.Void || t == TileType.Wall) return false;
            if (t == TileType.Pit && IsOpenPit(c)) return false;
            int door = DoorAt(c);
            return door < 0 || DoorOpen[door];
        }

        public bool IsFree(Cell c) => IsGround(c) && CharacterAt(c) < 0 && CrateAt(c) < 0 && SentinelAt(c) < 0;

        public bool IsPlatePressed(int plate)
        {
            Cell c = Level.Plates[plate].Cell;
            return CharacterAt(c) >= 0 || CrateAt(c) >= 0;
        }

        // La vue s'arrête sur les murs, les portes fermées, les caisses et le premier personnage.
        public bool BlocksSight(Cell c)
        {
            if (!IsGround(c) && !IsOpenPit(c)) return true;
            return CrateAt(c) >= 0;
        }
    }
}
