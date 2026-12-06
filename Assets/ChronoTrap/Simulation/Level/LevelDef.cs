using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    public enum TileType : byte { Void, Floor, Wall, Pit, Exit }

    public enum CharacterType : byte { Walker, Scout, Colossus, Clockmaker }

    public struct PlateDef
    {
        public Cell Cell;
        public char Group;
    }

    public struct DoorDef
    {
        public Cell Cell;
        public char Group;
    }

    public struct CrateDef
    {
        public Cell Cell;
        public bool Heavy;
    }

    public struct SentinelDef
    {
        public Cell Cell;
        public Dir Facing;
        public bool Erratic;
    }

    // Description immuable d'un niveau, telle que lue dans le fichier texte.
    public sealed class LevelDef
    {
        public string Id = "";
        public string Title = "";
        public string Hint = "";
        public int Width;
        public int Height;
        public int MaxTurns;
        public int ExitGoal = 1;
        public ulong Seed;
        public TileType[] Tiles;

        public readonly List<CharacterType> Roster = new List<CharacterType>();
        public readonly List<Cell> Spawns = new List<Cell>();
        public readonly List<PlateDef> Plates = new List<PlateDef>();
        public readonly List<DoorDef> Doors = new List<DoorDef>();
        public readonly List<CrateDef> Crates = new List<CrateDef>();
        public readonly List<SentinelDef> Sentinels = new List<SentinelDef>();
        public readonly List<Cell> Pits = new List<Cell>();
        public readonly List<List<CharAction>> Solution = new List<List<CharAction>>();

        public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;

        public TileType TileAt(Cell c) => InBounds(c) ? Tiles[c.Y * Width + c.X] : TileType.Void;

        public int PlateAt(Cell c)
        {
            for (int i = 0; i < Plates.Count; i++)
                if (Plates[i].Cell == c) return i;
            return -1;
        }

        public int PitIndex(Cell c)
        {
            for (int i = 0; i < Pits.Count; i++)
                if (Pits[i] == c) return i;
            return -1;
        }
    }
}
