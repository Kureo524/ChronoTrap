using ChronoTrap.Sim;
using NUnit.Framework;

namespace ChronoTrap.Tests
{
    public class GameplayTests
    {
        private static readonly InputFrame Idle = InputFrame.Empty;
        private static readonly InputFrame Rewind = new InputFrame(0, 0, 0, InputButtons.RewindPressed);

        private static void Run(GameState s, InputFrame input, int ticks)
        {
            for (int i = 0; i < ticks; i++) Simulation.Step(s, input);
        }

        [TestCase(1UL)]
        [TestCase(2UL)]
        [TestCase(3UL)]
        [TestCase(77UL)]
        public void GeneratedFloors_AreFullyConnected(ulong seed)
        {
            for (int floor = 0; floor < GameConfig.FloorCount; floor++)
            {
                Level level = LevelGenerator.Generate(seed, floor);
                // Flood-fill depuis le départ, portes ouvertes : toutes les salles doivent être atteintes.
                var seen = new bool[level.Width * level.Height];
                var stack = new System.Collections.Generic.Stack<int>();
                RoomLayout start = level.Rooms[level.StartRoom];
                stack.Push(start.CenterY * level.Width + start.CenterX);
                while (stack.Count > 0)
                {
                    int t = stack.Pop();
                    if (seen[t]) continue;
                    seen[t] = true;
                    int x = t % level.Width, y = t / level.Width;
                    int[] nx = { x + 1, x - 1, x, x };
                    int[] ny = { y, y, y + 1, y - 1 };
                    for (int k = 0; k < 4; k++)
                    {
                        Tile tile = level.Get(nx[k], ny[k]);
                        if (tile == Tile.Floor || tile == Tile.Door) stack.Push(ny[k] * level.Width + nx[k]);
                    }
                }
                foreach (RoomLayout room in level.Rooms)
                    Assert.IsTrue(seen[room.CenterY * level.Width + room.CenterX], "Salle " + room.Index + " inaccessible (étage " + floor + ")");
            }
        }

        [Test]
        public void LevelGeneration_DoesNotConsumeGameplayRng()
        {
            var s = Simulation.NewRun(10);
            ulong before = s.Rng.State;
            LevelGenerator.Generate(10, 1);
            Assert.AreEqual(before, s.Rng.State);
        }

        [Test]
        public void Rewind_WithEmptyHistory_IsRefusedAndKeepsCooldown()
        {
            var s = Simulation.NewRun(1);
            Simulation.Step(s, Rewind); // historique vide au premier tick
            Assert.AreEqual(0, s.Player.RewindCooldown);
        }

        [Test]
        public void Rewind_ReturnsToPositionTwoSecondsAgo_AndRestoresHp()
        {
            var s = Simulation.NewRun(1);
            FixVec2 origin = s.Player.Pos;
            Run(s, Idle, GameConfig.RewindWindowTicks); // remplit l'historique sur place

            // On s'éloigne pendant 1 s, puis on encaisse des dégâts.
            Run(s, new InputFrame(1, 0, 0, InputButtons.None), 30);
            Assert.AreNotEqual(origin, s.Player.Pos);
            s.Player.Hp = 2;

            Simulation.Step(s, Rewind);
            Assert.AreEqual(origin, s.Player.Pos, "Le joueur doit revenir à sa position passée");
            Assert.AreEqual(GameConfig.PlayerMaxHp, s.Player.Hp, "Les PV perdus dans la fenêtre sont rendus");
            Assert.AreEqual(GameConfig.RewindCooldownTicks, s.Player.RewindCooldown);
            Assert.AreEqual(1, s.Player.History.Count, "Historique vidé puis tick courant enregistré");
        }

        [Test]
        public void Rewind_NeverLowersHp()
        {
            var s = Simulation.NewRun(1);
            s.Player.Hp = 3;
            Run(s, Idle, 10);
            s.Player.Hp = 5; // ex : soin ramassé après coup
            Simulation.Step(s, Rewind);
            Assert.AreEqual(5, s.Player.Hp);
        }

        [Test]
        public void Rewind_IsBlockedDuringCooldown()
        {
            var s = Simulation.NewRun(1);
            Run(s, Idle, 10);
            Simulation.Step(s, Rewind);
            Run(s, new InputFrame(1, 0, 0, InputButtons.None), 20);
            FixVec2 pos = s.Player.Pos;
            Simulation.Step(s, Rewind);
            Assert.AreEqual(pos, s.Player.Pos);
        }

        [Test]
        public void Rewind_CannotEscapeLockedRoom()
        {
            // On joue jusqu'à ce que le bot entre dans une salle de combat, puis on vérifie que la
            // cible du rewind reste dans la salle verrouillée.
            var s = Simulation.NewRun(3);
            var bot = new AutoPilot(3);
            int locked = -1;
            for (int t = 0; t < 4000 && locked < 0; t++)
            {
                Simulation.Step(s, bot.Next(s));
                for (int r = 0; r < s.Rooms.Length; r++)
                    if (s.Rooms[r].Status == RoomStatus.Combat) locked = r;
            }
            Assert.GreaterOrEqual(locked, 0, "Aucune salle verrouillée atteinte");
            Assert.Greater(s.Player.History.Count, 0);

            // Au moment du verrouillage, l'historique contient des positions dans le couloir.
            bool hasOutside = false;
            for (int i = 0; i < s.Player.History.Count; i++)
                if (!s.Level.Rooms[locked].ContainsBox(s.Player.History.PosAt(i), GameConfig.PlayerHalfSize)) hasOutside = true;
            Assert.IsTrue(hasOutside, "Le scénario doit inclure des positions hors de la salle");

            Assert.IsTrue(RewindSystem.TryFindTarget(s, out FixVec2 target, out _));
            Assert.IsTrue(s.Level.Rooms[locked].ContainsBox(target, GameConfig.PlayerHalfSize));
        }

        [Test]
        public void EnteringCombatRoom_LocksDoors_AndClearingUnlocks()
        {
            var s = Simulation.NewRun(8);
            var bot = new AutoPilot(8);
            bool sawLock = false, sawClear = false;
            for (int t = 0; t < 12000 && s.Phase == RunPhase.Playing && !sawClear; t++)
            {
                Simulation.Step(s, bot.Next(s));
                for (int r = 0; r < s.Rooms.Length; r++)
                {
                    if (s.Rooms[r].Status == RoomStatus.Combat) sawLock = true;
                    if (sawLock && s.Rooms[r].Status == RoomStatus.Cleared && s.Level.Rooms[r].Kind == RoomKind.Combat) sawClear = true;
                }
            }
            Assert.IsTrue(sawLock);
            Assert.IsTrue(sawClear);
        }

        [Test]
        public void SimulationStopsAfterDeath()
        {
            var s = Simulation.NewRun(1);
            s.Player.Hp = 1;
            PlayerSystem.Damage(s, 1, SimEvents.Discard);
            Assert.AreEqual(RunPhase.Dead, s.Phase);
            ulong h = s.ComputeHash();
            Run(s, new InputFrame(1, 1, 3, InputButtons.Fire), 10);
            Assert.AreEqual(h, s.ComputeHash());
        }
    }
}
