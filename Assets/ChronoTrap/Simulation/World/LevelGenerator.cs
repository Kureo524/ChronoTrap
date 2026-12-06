using System.Collections.Generic;

namespace ChronoTrap.Sim
{
    /// <summary>
    /// Génération procédurale d'un étage : salles posées sur une grille de « slots »,
    /// reliées par des couloirs droits de 3 tuiles. Le chemin principal est une marche aléatoire.
    ///
    /// Déterminisme : le générateur utilise SON PROPRE PCG32, dérivé de (seed, étage).
    /// La carte ne dépend donc pas de ce qui s'est passé en jeu (le RNG de gameplay n'est pas consommé),
    /// et peut être régénérée à l'identique lors de la restauration d'un snapshot.
    /// Les voisins sont parcourus dans un ordre fixe (tableau), jamais via une collection non ordonnée.
    /// </summary>
    public static class LevelGenerator
    {
        public const int GridSize = 5;
        public const int SlotSize = 26;
        private const int CorridorHalfWidth = 1; // couloir de 3 tuiles

        private static readonly int[] DirX = { 1, -1, 0, 0 };
        private static readonly int[] DirY = { 0, 0, 1, -1 };

        public static Level Generate(ulong seed, int floor)
        {
            var rng = new DeterministicRandom(Fnv1a64.Combine(seed, (ulong)floor), 0x5EED1E7E1UL);
            var level = new Level(seed, floor, GridSize * SlotSize, GridSize * SlotSize);

            // 1. Chemin principal par marche aléatoire sur la grille de slots.
            int pathLength = 5 + floor; // départ + combats + sortie
            var slots = new List<int>();          // slot = sy * GridSize + sx
            var parents = new List<int>();         // index (dans slots) du parent, -1 pour la racine
            var used = new bool[GridSize * GridSize];
            int start = (GridSize / 2) * GridSize + GridSize / 2;
            slots.Add(start); parents.Add(-1); used[start] = true;

            int current = 0;
            while (slots.Count < pathLength)
            {
                int next = PickFreeNeighbour(slots[current], used, rng);
                if (next < 0)
                {
                    // Impasse : on repart d'une salle déjà posée (choisie par le RNG) qui a un voisin libre.
                    current = rng.Range(0, slots.Count);
                    continue;
                }
                used[next] = true;
                slots.Add(next);
                parents.Add(current);
                current = slots.Count - 1;
            }

            // 2. Salles.
            for (int i = 0; i < slots.Count; i++)
            {
                RoomKind kind = i == 0 ? RoomKind.Start : (i == slots.Count - 1 ? RoomKind.Exit : RoomKind.Combat);
                int w = kind == RoomKind.Combat ? 13 + 2 * rng.Range(0, 3) : 11;
                int h = kind == RoomKind.Combat ? 13 + 2 * rng.Range(0, 3) : 11;
                int sx = slots[i] % GridSize, sy = slots[i] / GridSize;
                int cx = sx * SlotSize + SlotSize / 2, cy = sy * SlotSize + SlotSize / 2;
                var room = new RoomLayout
                {
                    Index = i, Kind = kind, SlotX = sx, SlotY = sy,
                    X = cx - w / 2, Y = cy - h / 2, Width = w, Height = h,
                    Waves = kind == RoomKind.Combat ? 1 + (rng.Range(0, 100) < 50 + floor * 20 ? 1 : 0) : 0,
                };
                level.Rooms.Add(room);
                CarveRoom(level, room);
                if (kind == RoomKind.Combat) AddObstacles(level, room, rng);
            }

            // 3. Couloirs entre chaque salle et son parent.
            for (int i = 1; i < slots.Count; i++)
                CarveCorridor(level, level.Rooms[parents[i]], level.Rooms[i]);

            level.StartRoom = 0;
            level.ExitRoom = slots.Count - 1;
            level.PortalPos = level.Rooms[level.ExitRoom].Center;
            return level;
        }

        private static int PickFreeNeighbour(int slot, bool[] used, DeterministicRandom rng)
        {
            int sx = slot % GridSize, sy = slot / GridSize;
            var candidates = new List<int>(4);
            for (int d = 0; d < 4; d++)
            {
                int nx = sx + DirX[d], ny = sy + DirY[d];
                if (nx < 0 || ny < 0 || nx >= GridSize || ny >= GridSize) continue;
                int n = ny * GridSize + nx;
                if (!used[n]) candidates.Add(n);
            }
            return candidates.Count == 0 ? -1 : candidates[rng.Range(0, candidates.Count)];
        }

        private static void CarveRoom(Level level, RoomLayout r)
        {
            for (int y = r.Y - 1; y <= r.Y + r.Height; y++)
                for (int x = r.X - 1; x <= r.X + r.Width; x++)
                {
                    bool border = x == r.X - 1 || y == r.Y - 1 || x == r.X + r.Width || y == r.Y + r.Height;
                    level.Set(x, y, border ? Tile.Wall : Tile.Floor);
                }
        }

        /// <summary>Quelques motifs de piliers, en gardant libres le centre et les axes des portes.</summary>
        private static void AddObstacles(Level level, RoomLayout r, DeterministicRandom rng)
        {
            int pattern = rng.Range(0, 4);
            int qx = r.Width / 4, qy = r.Height / 4;
            switch (pattern)
            {
                case 0: // rien
                    break;
                case 1: // 4 piliers 2x2 aux quarts
                    Block(level, r.X + qx - 1, r.Y + qy - 1, 2, 2);
                    Block(level, r.X + r.Width - qx - 1, r.Y + qy - 1, 2, 2);
                    Block(level, r.X + qx - 1, r.Y + r.Height - qy - 1, 2, 2);
                    Block(level, r.X + r.Width - qx - 1, r.Y + r.Height - qy - 1, 2, 2);
                    break;
                case 2: // murets horizontaux
                    Block(level, r.X + 2, r.Y + qy, r.Width / 2 - 3, 1);
                    Block(level, r.X + r.Width / 2 + 2, r.Y + r.Height - qy - 1, r.Width / 2 - 3, 1);
                    break;
                default: // piliers isolés aléatoires hors des axes centraux
                    int count = 4 + rng.Range(0, 4);
                    for (int i = 0; i < count; i++)
                    {
                        int x = r.X + 2 + rng.Range(0, r.Width - 4);
                        int y = r.Y + 2 + rng.Range(0, r.Height - 4);
                        if (System.Math.Abs(x - r.CenterX) <= 2 || System.Math.Abs(y - r.CenterY) <= 2) continue;
                        level.Set(x, y, Tile.Pillar);
                    }
                    break;
            }
        }

        private static void Block(Level level, int x0, int y0, int w, int h)
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    level.Set(x, y, Tile.Pillar);
        }

        private static void CarveCorridor(Level level, RoomLayout a, RoomLayout b)
        {
            if (a.SlotY == b.SlotY)
            {
                RoomLayout left = a.SlotX < b.SlotX ? a : b, right = left == a ? b : a;
                int cy = left.CenterY;
                int x0 = left.X + left.Width, x1 = right.X - 1; // colonnes des murs à percer
                for (int x = x0; x <= x1; x++)
                {
                    for (int dy = -CorridorHalfWidth; dy <= CorridorHalfWidth; dy++)
                        CarveCorridorTile(level, x, cy + dy, x == x0 ? left : (x == x1 ? right : null));
                    WallIfVoid(level, x, cy - CorridorHalfWidth - 1);
                    WallIfVoid(level, x, cy + CorridorHalfWidth + 1);
                }
            }
            else
            {
                RoomLayout bottom = a.SlotY < b.SlotY ? a : b, top = bottom == a ? b : a;
                int cx = bottom.CenterX;
                int y0 = bottom.Y + bottom.Height, y1 = top.Y - 1;
                for (int y = y0; y <= y1; y++)
                {
                    for (int dx = -CorridorHalfWidth; dx <= CorridorHalfWidth; dx++)
                        CarveCorridorTile(level, cx + dx, y, y == y0 ? bottom : (y == y1 ? top : null));
                    WallIfVoid(level, cx - CorridorHalfWidth - 1, y);
                    WallIfVoid(level, cx + CorridorHalfWidth + 1, y);
                }
            }
        }

        private static void CarveCorridorTile(Level level, int x, int y, RoomLayout doorOwner)
        {
            if (doorOwner != null && doorOwner.Kind == RoomKind.Combat)
            {
                level.Set(x, y, Tile.Door);
                level.DoorOwner[y * level.Width + x] = (short)doorOwner.Index;
            }
            else
            {
                level.Set(x, y, Tile.Floor);
            }
        }

        private static void WallIfVoid(Level level, int x, int y)
        {
            if (level.Get(x, y) == Tile.Void) level.Set(x, y, Tile.Wall);
        }
    }
}
