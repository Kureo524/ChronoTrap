using System;
using ChronoTrap.Sim;

namespace ChronoTrap.Bench
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : "stats";
            if (mode == "stats") return Stats();
            Console.Error.WriteLine("Modes : stats");
            return 1;
        }

        /// <summary>Fait jouer l'AutoPilot sur plusieurs seeds et affiche le déroulé des runs.</summary>
        private static int Stats()
        {
            const int maxTicks = 10 * 60 * GameConfig.TickRate;
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var s = Simulation.NewRun(seed);
                var bot = new AutoPilot(seed);
                int rewinds = 0, maxEnemies = 0, maxBullets = 0;
                var ev = new SimEvents();
                while (s.Phase == RunPhase.Playing && s.Tick < maxTicks)
                {
                    ev.Clear();
                    Simulation.Step(s, bot.Next(s), ev);
                    for (int i = 0; i < ev.Count; i++) if (ev[i].Type == SimEventType.Rewind) rewinds++;
                    maxEnemies = Math.Max(maxEnemies, s.Enemies.Count);
                    maxBullets = Math.Max(maxBullets, s.Bullets.Count);
                }
                int cleared = 0;
                foreach (var r in s.Rooms) if (r.Status == RoomStatus.Cleared) cleared++;
                Console.WriteLine($"seed {seed,2} : {s.Phase,-8} étage {s.Floor + 1}/{GameConfig.FloorCount}  salles {cleared}/{s.Rooms.Length}  " +
                                  $"t={s.Tick / GameConfig.TickRate,4}s  kills {s.Kills,3}  PV {s.Player.Hp}  rewinds {rewinds}  " +
                                  $"max ennemis {maxEnemies,2}  max balles {maxBullets,3}  snapshot {s.Snapshot().Length} o");
            }
            return 0;
        }
    }
}
