namespace ChronoTrap.Sim
{
    /// <summary>
    /// Point d'entrée unique de la simulation : état(t+1) = Step(état(t), entrées(t)).
    /// Aucune dépendance à Unity, à l'horloge système, ni au framerate : un appel = un tick de 1/60 s.
    /// </summary>
    public static class Simulation
    {
        public static GameState NewRun(ulong seed)
        {
            var s = new GameState
            {
                Seed = seed,
                Rng = new DeterministicRandom(seed),
                Phase = RunPhase.Playing,
            };
            s.Player.MaxHp = GameConfig.PlayerMaxHp;
            s.Player.Hp = GameConfig.PlayerMaxHp;
            EnterFloor(s, 0, SimEvents.Discard);
            return s;
        }

        public static void Step(GameState s, InputFrame input, SimEvents events = null)
        {
            SimEvents ev = events ?? SimEvents.Discard;
            if (s.Phase != RunPhase.Playing) return;

            PlayerSystem.Update(s, input, ev);
            RoomSystem.Update(s, ev);
            EnemySystem.Update(s, ev);
            BulletSystem.Update(s, ev);
            EnemySystem.ApplyContactDamage(s, ev);

            // Suppression stable : l'ordre relatif des survivants est conservé.
            s.Enemies.RemoveAll(e => e.Dead);
            s.Bullets.RemoveAll(b => b.Dead);

            s.Player.History.Push(s.Player.Pos, s.Player.Hp);
            CheckPortal(s, ev);
            s.Tick++;
        }

        private static void CheckPortal(GameState s, SimEvents ev)
        {
            if (s.Phase != RunPhase.Playing) return;
            Fix reach = Fix.Ratio(8, 10);
            if (FixVec2.DistanceSquared(s.Player.Pos, s.Level.PortalPos) >= reach * reach) return;

            if (s.Floor + 1 >= GameConfig.FloorCount)
            {
                s.Phase = RunPhase.Victory;
                ev.Emit(SimEventType.Victory, s.Player.Pos);
            }
            else
            {
                EnterFloor(s, s.Floor + 1, ev);
            }
        }

        private static void EnterFloor(GameState s, int floor, SimEvents ev)
        {
            s.Floor = floor;
            s.Level = LevelGenerator.Generate(s.Seed, floor);
            s.Rooms = new RoomState[s.Level.Rooms.Count];
            for (int i = 0; i < s.Rooms.Length; i++)
            {
                RoomLayout layout = s.Level.Rooms[i];
                s.Rooms[i] = new RoomState
                {
                    Status = layout.Kind == RoomKind.Combat ? RoomStatus.Idle : RoomStatus.Cleared,
                    WavesLeft = layout.Waves,
                };
            }
            s.Enemies.Clear();
            s.Bullets.Clear();
            s.Player.Pos = s.Level.Rooms[s.Level.StartRoom].Center;
            s.Player.History.Clear();
            ev.Emit(SimEventType.FloorEntered, s.Player.Pos, floor);
        }
    }
}
