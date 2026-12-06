using ChronoTrap.Sim;
using NUnit.Framework;

namespace ChronoTrap.Tests
{
    public class RuleTests
    {
        private static readonly CharAction N = CharAction.Move(Dir.North);
        private static readonly CharAction E = CharAction.Move(Dir.East);
        private static readonly CharAction W = CharAction.Move(Dir.West);
        private static readonly CharAction Wait = CharAction.Wait;

        [Test]
        public void DoorOpensAtTheEndOfTheTurnThePlateIsPressed()
        {
            var p = new Puzzle(TestLevels.FromMap(6, "walker", "#######", "#1aA.X#", "#######"));
            Assert.IsFalse(p.State.DoorOpen[0]);
            p.Act(E);
            Assert.IsTrue(p.State.DoorOpen[0]);
        }

        [Test]
        public void DoorStaysOpenWhileSomeoneStandsInIt()
        {
            var level = TestLevels.FromMap(8, "walker walker",
                "######",
                "#1a.##",
                "###A##",
                "###2##",
                "######");
            var p = new Puzzle(level);
            p.Act(E); p.Act(Wait); p.Act(W);   // tient la plaque aux tours 0 et 1
            p.EndLoop();

            p.Act(Wait);
            p.Act(N);                           // tour 1 : dans l'embrasure
            p.Act(Wait);                        // tour 2 : la plaque est libérée
            Assert.IsTrue(p.State.DoorOpen[0]);
            p.Act(N);                           // tour 3 : sort de l'embrasure
            Assert.IsFalse(p.State.DoorOpen[0]);
        }

        [Test]
        public void WalkerPushesCratesButNotHeavyBlocks()
        {
            var light = new Puzzle(TestLevels.FromMap(4, "walker", "######", "#1*..#", "######"));
            Assert.IsTrue(light.Act(E));
            Assert.AreEqual(new Cell(3, 1), light.State.Crates[0].Pos);

            var heavy = new Puzzle(TestLevels.FromMap(4, "walker", "######", "#1%..#", "######"));
            Assert.IsFalse(heavy.CanAct(E));

            var colossus = new Puzzle(TestLevels.FromMap(4, "colossus", "######", "#1%..#", "######"));
            Assert.IsTrue(colossus.Act(E));
        }

        [Test]
        public void CratePushedIntoPitFillsIt()
        {
            var p = new Puzzle(TestLevels.FromMap(5, "walker", "#######", "#1*O.X#", "#######"));
            Assert.IsTrue(p.Act(E));
            Assert.IsTrue(p.State.Crates[0].Sunk);
            Assert.IsTrue(p.State.PitFilled[0]);
            p.Act(E); p.Act(E); p.Act(E);
            Assert.IsTrue(p.Won);
        }

        [Test]
        public void ScoutJumpsOverPit_WalkerCannot()
        {
            var walker = new Puzzle(TestLevels.FromMap(4, "walker", "######", "#1O.X#", "######"));
            Assert.IsFalse(walker.CanAct(E));
            Assert.IsFalse(walker.CanAct(CharAction.Ability(Dir.East)));

            var scout = new Puzzle(TestLevels.FromMap(4, "scout", "######", "#1O.X#", "######"));
            Assert.IsTrue(scout.Act(CharAction.Ability(Dir.East)));
            Assert.AreEqual(new Cell(3, 1), scout.State.Characters[0].Pos);
        }

        [Test]
        public void FrozenDoorKeepsItsStateForThreeTurns()
        {
            var p = new Puzzle(TestLevels.FromMap(10, "walker clockmaker", "#######", "#1a.2A#", "#######"));
            p.Act(E); p.Act(W);                 // plaque tenue au tour 0 seulement
            p.EndLoop();

            p.Act(Wait);
            Assert.IsTrue(p.State.DoorOpen[0]);
            p.Act(CharAction.Ability(Dir.East)); // tour 1 : figée ouverte
            p.Act(Wait);
            p.Act(Wait);
            Assert.IsTrue(p.State.DoorOpen[0]);
            p.Act(Wait);                         // fin du gel
            Assert.IsFalse(p.State.DoorOpen[0]);
        }

        [Test]
        public void ClockmakerAbilityNeedsADoor()
        {
            var p = new Puzzle(TestLevels.FromMap(4, "clockmaker", "#####", "#1..#", "#####"));
            Assert.IsFalse(p.CanAct(CharAction.Ability(Dir.East)));
        }

        [Test]
        public void SentinelCapturesCharacterInSight()
        {
            var p = new Puzzle(TestLevels.FromMap(6, "walker", "#######", "#1...<#", "#######"));
            p.Act(Wait);
            Assert.IsTrue(p.State.Characters[0].Captured);
            Assert.IsFalse(p.CanAct(E));
        }

        [Test]
        public void CrateBlocksSentinelSight()
        {
            var p = new Puzzle(TestLevels.FromMap(6, "walker", "########", "#1.*..<#", "########"));
            p.Act(Wait);
            Assert.IsFalse(p.State.Characters[0].Captured);
        }

        [Test]
        public void SentinelTurnsAroundWhenBlocked()
        {
            var p = new Puzzle(TestLevels.FromMap(6, "walker", "######", "#..>##", "#1####", "######"));
            p.Act(Wait);
            Assert.AreEqual(Dir.West, p.State.Sentinels[0].Facing);
            Assert.AreEqual(new Cell(3, 1), p.State.Sentinels[0].Pos);
        }

        [Test]
        public void ErraticSentinelUsesTheStateRng_Deterministically()
        {
            var level = TestLevels.FromMap(12, "walker", "#######", "#.....#", "#..@..#", "#.....#", "#1....#", "#######");
            GameState a = GameState.Initial(level, 0);
            GameState b = GameState.Initial(level, 0);
            ulong rngStart = a.Rng.State;
            var actions = new CharAction[1];
            var results = new ActionResult[1];
            for (int i = 0; i < 20; i++)
            {
                TurnResolver.Step(a, actions, results);
                TurnResolver.Step(b, actions, results);
                Assert.AreEqual(a.ComputeHash(), b.ComputeHash());
            }
            Assert.AreNotEqual(rngStart, a.Rng.State);
        }

        [Test]
        public void BlockingAPastSelf_IsADivergenceNotAFailure()
        {
            var level = TestLevels.FromMap(6, "walker walker",
                "#######",
                "#1....#",
                "###2###",
                "#######");
            var p = new Puzzle(level);
            p.Act(E); p.Act(E); p.Act(E);
            p.EndLoop();

            p.Act(N);       // tour 0 : 2 se place en (3,1), sur la route de 1
            p.Act(Wait);
            Assert.AreEqual(ActionResult.Blocked, p.ResultAt(0, 1));
            Assert.AreEqual(new Cell(2, 1), p.State.Characters[0].Pos);
            Assert.IsFalse(p.Failed);
        }

        [Test]
        public void OlderLoopMovesFirst_SoATrainWorks()
        {
            var p = new Puzzle(TestLevels.FromMap(5, "walker walker", "#######", "#21...#", "#######"));
            p.Act(E); p.Act(E); p.Act(E);
            p.EndLoop();
            Assert.IsTrue(p.Act(E));
        }

        [Test]
        public void CannotStepOntoAnOccupiedCell()
        {
            var p = new Puzzle(TestLevels.FromMap(6, "walker walker", "######", "#1.2.#", "######"));
            p.Act(E);
            p.EndLoop();
            Assert.IsFalse(p.CanAct(W));
        }
    }
}
