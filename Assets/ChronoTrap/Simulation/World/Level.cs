using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    public enum Tile : byte
    {
        Void = 0,
        Floor = 1,
        Wall = 2,
        /// <summary>Porte : solide uniquement quand la salle propriétaire est en combat.</summary>
        Door = 3,
        Pillar = 4,
    }

    public enum RoomKind : byte { Start, Combat, Exit }

    /// <summary>Rectangle de sol intérieur d'une salle (murs exclus), en tuiles.</summary>
    public sealed class RoomLayout
    {
        public int Index;
        public RoomKind Kind;
        public int SlotX, SlotY;
        public int X, Y, Width, Height;
        /// <summary>Nombre de vagues d'ennemis (0 pour départ / sortie).</summary>
        public int Waves;

        public int CenterX => X + Width / 2;
        public int CenterY => Y + Height / 2;
        public FixVec2 Center => new FixVec2(Fix.FromInt(CenterX) + Fix.Half, Fix.FromInt(CenterY) + Fix.Half);

        /// <summary>Vrai si la boîte [pos - half, pos + half] est entièrement dans la salle.</summary>
        public bool ContainsBox(FixVec2 pos, Fix half)
        {
            return pos.X - half >= Fix.FromInt(X) && pos.X + half <= Fix.FromInt(X + Width)
                && pos.Y - half >= Fix.FromInt(Y) && pos.Y + half <= Fix.FromInt(Y + Height);
        }
    }

    /// <summary>
    /// Géométrie d'un étage. IMMUABLE et entièrement dérivée de (seed, étage) :
    /// elle n'est donc pas copiée dans les snapshots, seulement régénérée (voir GameState.Read).
    /// L'état mutable des salles (portes fermées, vagues restantes) vit dans GameState.Rooms.
    /// </summary>
    public sealed class Level
    {
        public readonly ulong Seed;
        public readonly int Floor;
        public readonly int Width;
        public readonly int Height;
        public readonly Tile[] Tiles;
        /// <summary>Pour une tuile Door : index de la salle propriétaire, sinon -1.</summary>
        public readonly short[] DoorOwner;
        public readonly List<RoomLayout> Rooms = new List<RoomLayout>();
        public FixVec2 PortalPos;
        public int StartRoom;
        public int ExitRoom;

        public Level(ulong seed, int floor, int width, int height)
        {
            Seed = seed;
            Floor = floor;
            Width = width;
            Height = height;
            Tiles = new Tile[width * height];
            DoorOwner = new short[width * height];
            for (int i = 0; i < DoorOwner.Length; i++) DoorOwner[i] = -1;
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public Tile Get(int x, int y) => InBounds(x, y) ? Tiles[y * Width + x] : Tile.Void;

        public void Set(int x, int y, Tile t)
        {
            if (InBounds(x, y)) Tiles[y * Width + x] = t;
        }

        /// <summary>Indice de la salle contenant entièrement la boîte, ou -1 (couloir).</summary>
        public int RoomContaining(FixVec2 pos, Fix half)
        {
            for (int i = 0; i < Rooms.Count; i++)
                if (Rooms[i].ContainsBox(pos, half)) return i;
            return -1;
        }
    }
}
