namespace ChronoTrap.Sim
{
    /// <summary>
    /// Boucle « à la Soul Knight » : entrer dans une salle de combat ferme ses portes et lance
    /// une vague ; quand tous les ennemis de la salle sont morts, vague suivante ou ouverture.
    /// </summary>
    public static class RoomSystem
    {
        public static void Update(GameState s, SimEvents ev)
        {
            Level level = s.Level;
            int current = level.RoomContaining(s.Player.Pos, GameConfig.PlayerHalfSize);
            if (current >= 0 && s.Rooms[current].Status == RoomStatus.Idle && level.Rooms[current].Kind == RoomKind.Combat)
            {
                s.Rooms[current].Status = RoomStatus.Combat;
                ev.Emit(SimEventType.RoomLocked, level.Rooms[current].Center, current);
                SpawnWave(s, current, ev);
            }

            for (int r = 0; r < s.Rooms.Length; r++)
            {
                RoomState room = s.Rooms[r];
                if (room.Status != RoomStatus.Combat || HasLivingEnemies(s, r)) continue;
                if (room.WavesLeft > 0)
                {
                    SpawnWave(s, r, ev);
                }
                else
                {
                    room.Status = RoomStatus.Cleared;
                    ev.Emit(SimEventType.RoomCleared, level.Rooms[r].Center, r);
                }
            }
        }

        private static bool HasLivingEnemies(GameState s, int room)
        {
            for (int i = 0; i < s.Enemies.Count; i++)
                if (s.Enemies[i].Room == room && !s.Enemies[i].Dead) return true;
            return false;
        }

        private static void SpawnWave(GameState s, int roomIndex, SimEvents ev)
        {
            RoomLayout layout = s.Level.Rooms[roomIndex];
            s.Rooms[roomIndex].WavesLeft--;
            int count = 3 + s.Floor + s.Rng.Range(0, 2);
            Fix minDistSq = Fix.FromInt(16); // 4 tuiles du joueur au minimum

            for (int n = 0; n < count; n++)
            {
                EnemyType type = PickType(s);
                Fix half = EnemySystem.HalfSize(type);
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    int tx = layout.X + 1 + s.Rng.Range(0, layout.Width - 2);
                    int ty = layout.Y + 1 + s.Rng.Range(0, layout.Height - 2);
                    var pos = new FixVec2(Fix.FromInt(tx) + Fix.Half, Fix.FromInt(ty) + Fix.Half);
                    if (TileCollision.BoxOverlapsSolid(s, pos, half)) continue;
                    if (FixVec2.DistanceSquared(pos, s.Player.Pos) < minDistSq) continue;
                    EnemySystem.Spawn(s, type, pos, roomIndex);
                    ev.Emit(SimEventType.EnemySpawned, pos, (int)type);
                    break;
                }
            }
        }

        private static EnemyType PickType(GameState s)
        {
            int roll = s.Rng.Range(0, 100);
            int tankChance = s.Floor == 0 ? 0 : (s.Floor == 1 ? 15 : 25);
            if (roll < tankChance) return EnemyType.Tank;
            return roll < tankChance + 45 ? EnemyType.Shooter : EnemyType.Chaser;
        }
    }
}
