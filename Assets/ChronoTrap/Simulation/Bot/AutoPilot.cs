namespace ChronoTrap.Sim
{
    /// <summary>
    /// « Joueur » automatique qui produit des InputFrame à partir de l'état. Sert aux tests de
    /// déterminisme, aux benchmarks et au mode démo. Il est volontairement EXTÉRIEUR à la simulation :
    /// comme un humain, il ne fait que fournir des entrées, qui sont ensuite enregistrées.
    /// Sa décision dépend uniquement de l'état et de son propre PCG32 seedé.
    /// </summary>
    public sealed class AutoPilot
    {
        private readonly DeterministicRandom _rng;
        private int[] _dist;
        private int[] _queue;
        private int _targetTile = -1;
        private int _recompute;
        private int _strafeTimer;
        private int _strafeAngle;

        public AutoPilot(ulong seed)
        {
            _rng = new DeterministicRandom(seed, 0xB07B07UL);
        }

        public InputFrame Next(GameState s)
        {
            Player p = s.Player;
            Enemy target = NearestActiveEnemy(s);
            int aim = p.Aim;
            int moveX = 0, moveY = 0;
            var buttons = InputButtons.None;

            if (target != null)
            {
                FixVec2 to = target.Pos - p.Pos;
                aim = FixMath.AngleOf(to);
                buttons |= InputButtons.Fire;

                if (--_strafeTimer <= 0)
                {
                    _strafeTimer = 20 + _rng.Range(0, 40);
                    _strafeAngle = _rng.Range(0, 256);
                }
                FixVec2 dir = to.LengthSquared() > Fix.FromInt(25)
                    ? to.Normalized()
                    : FixMath.Direction(_strafeAngle);
                moveX = Sign(dir.X, Fix.Ratio(3, 10));
                moveY = Sign(dir.Y, Fix.Ratio(3, 10));

                if (p.Hp <= 2 && p.RewindCooldown == 0 && _rng.Chance(20))
                    buttons |= InputButtons.RewindPressed;
            }
            else
            {
                Navigate(s, out moveX, out moveY);
            }

            return new InputFrame(moveX, moveY, aim, buttons);
        }

        private static int Sign(Fix v, Fix deadZone)
        {
            if (v > deadZone) return 1;
            if (v < -deadZone) return -1;
            return 0;
        }

        private static Enemy NearestActiveEnemy(GameState s)
        {
            Enemy best = null;
            Fix bestD = Fix.Zero;
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                Enemy e = s.Enemies[i];
                if (!e.Active || e.Dead) continue;
                Fix d = FixVec2.DistanceSquared(e.Pos, s.Player.Pos);
                if (best == null || d < bestD) { best = e; bestD = d; }
            }
            return best;
        }

        /// <summary>Se dirige vers la première salle de combat non nettoyée, sinon vers le portail.</summary>
        private void Navigate(GameState s, out int moveX, out int moveY)
        {
            Level level = s.Level;
            FixVec2 goal = level.PortalPos;
            for (int i = 0; i < level.Rooms.Count; i++)
            {
                if (s.Rooms[i].Status != RoomStatus.Cleared) { goal = level.Rooms[i].Center; break; }
            }

            int goalTile = goal.Y.FloorToInt() * level.Width + goal.X.FloorToInt();
            if (goalTile != _targetTile || --_recompute <= 0)
            {
                ComputeDistanceField(s, goalTile);
                _targetTile = goalTile;
                _recompute = 30;
            }

            int px = s.Player.Pos.X.FloorToInt(), py = s.Player.Pos.Y.FloorToInt();
            int bestTile = py * level.Width + px;
            int bestDist = _dist[bestTile];
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx == 0) == (dy == 0)) continue; // 4-voisinage
                    int nx = px + dx, ny = py + dy;
                    if (!level.InBounds(nx, ny)) continue;
                    int t = ny * level.Width + nx;
                    if (_dist[t] >= 0 && (bestDist < 0 || _dist[t] < bestDist)) { bestDist = _dist[t]; bestTile = t; }
                }

            var next = new FixVec2(Fix.FromInt(bestTile % level.Width) + Fix.Half, Fix.FromInt(bestTile / level.Width) + Fix.Half);
            FixVec2 d = next - s.Player.Pos;
            moveX = Sign(d.X, Fix.Ratio(1, 10));
            moveY = Sign(d.Y, Fix.Ratio(1, 10));
        }

        private void ComputeDistanceField(GameState s, int goalTile)
        {
            Level level = s.Level;
            int n = level.Width * level.Height;
            if (_dist == null || _dist.Length != n) { _dist = new int[n]; _queue = new int[n]; }
            for (int i = 0; i < n; i++) _dist[i] = -1;

            int head = 0, tail = 0;
            _dist[goalTile] = 0;
            _queue[tail++] = goalTile;
            while (head < tail)
            {
                int t = _queue[head++];
                int x = t % level.Width, y = t / level.Width;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0);
                    int ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (!level.InBounds(nx, ny)) continue;
                    int nt = ny * level.Width + nx;
                    if (_dist[nt] >= 0 || TileCollision.IsSolid(s, nx, ny)) continue;
                    _dist[nt] = _dist[t] + 1;
                    _queue[tail++] = nt;
                }
            }
        }
    }
}
