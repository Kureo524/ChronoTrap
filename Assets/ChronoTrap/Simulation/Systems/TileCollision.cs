namespace ChronoTrap.Sim
{
    /// <summary>
    /// Déplacement et collisions maison, en virgule fixe, contre la grille de tuiles.
    /// Remplace le moteur physique de Unity (non déterministe entre machines et dépendant du pas).
    /// Hypothèse documentée : aucune entité ne parcourt plus d'une tuile par tick
    /// (vitesse max actuelle : 0,3 tuile/tick), donc pas d'effet tunnel.
    /// </summary>
    public static class TileCollision
    {
        public static bool IsSolid(GameState s, int tx, int ty)
        {
            Level level = s.Level;
            switch (level.Get(tx, ty))
            {
                case Tile.Floor:
                    return false;
                case Tile.Door:
                    int owner = level.DoorOwner[ty * level.Width + tx];
                    return owner >= 0 && s.Rooms[owner].Status == RoomStatus.Combat;
                default:
                    return true;
            }
        }

        public static bool IsSolidAt(GameState s, FixVec2 p) => IsSolid(s, p.X.FloorToInt(), p.Y.FloorToInt());

        public static bool BoxOverlapsSolid(GameState s, FixVec2 pos, Fix half)
        {
            int x0 = (pos.X - half).FloorToInt(), x1 = (pos.X + half - Fix.Epsilon).FloorToInt();
            int y0 = (pos.Y - half).FloorToInt(), y1 = (pos.Y + half - Fix.Epsilon).FloorToInt();
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (IsSolid(s, x, y)) return true;
            return false;
        }

        /// <summary>Déplace une boîte axe par axe (X puis Y) et la plaque contre les tuiles solides.</summary>
        public static FixVec2 MoveAndCollide(GameState s, FixVec2 pos, FixVec2 delta, Fix half)
        {
            Fix x = pos.X, y = pos.Y;

            if (delta.X.Raw != 0)
            {
                Fix nx = x + delta.X;
                int y0 = (y - half).FloorToInt(), y1 = (y + half - Fix.Epsilon).FloorToInt();
                if (delta.X.Raw > 0)
                {
                    int tx = (nx + half - Fix.Epsilon).FloorToInt();
                    for (int ty = y0; ty <= y1; ty++)
                        if (IsSolid(s, tx, ty)) { nx = Fix.FromInt(tx) - half; break; }
                }
                else
                {
                    int tx = (nx - half).FloorToInt();
                    for (int ty = y0; ty <= y1; ty++)
                        if (IsSolid(s, tx, ty)) { nx = Fix.FromInt(tx + 1) + half; break; }
                }
                x = nx;
            }

            if (delta.Y.Raw != 0)
            {
                Fix ny = y + delta.Y;
                int x0 = (x - half).FloorToInt(), x1 = (x + half - Fix.Epsilon).FloorToInt();
                if (delta.Y.Raw > 0)
                {
                    int ty = (ny + half - Fix.Epsilon).FloorToInt();
                    for (int tx = x0; tx <= x1; tx++)
                        if (IsSolid(s, tx, ty)) { ny = Fix.FromInt(ty) - half; break; }
                }
                else
                {
                    int ty = (ny - half).FloorToInt();
                    for (int tx = x0; tx <= x1; tx++)
                        if (IsSolid(s, tx, ty)) { ny = Fix.FromInt(ty + 1) + half; break; }
                }
                y = ny;
            }

            return new FixVec2(x, y);
        }

        public static bool BoxesOverlap(FixVec2 a, Fix halfA, FixVec2 b, Fix halfB)
        {
            Fix r = halfA + halfB;
            return Fix.Abs(a.X - b.X) < r && Fix.Abs(a.Y - b.Y) < r;
        }

        public static bool CirclesOverlap(FixVec2 a, Fix ra, FixVec2 b, Fix rb)
        {
            Fix r = ra + rb;
            return FixVec2.DistanceSquared(a, b) < r * r;
        }
    }
}
