using ChronoTrap.Sim;
using NUnit.Framework;

namespace ChronoTrap.Tests
{
    public class PuzzleTests
    {
        private static readonly CharAction E = CharAction.Move(Dir.East);
        private static readonly CharAction W = CharAction.Move(Dir.West);

        private static Puzzle Corridor(int turns = 4) =>
            new Puzzle(TestLevels.FromMap(turns, "walker walker", "########", "#1.....#", "#2.....#", "########"));

        [Test]
        public void RefusedActionDoesNotConsumeATurn()
        {
            Puzzle p = Corridor();
            Assert.IsFalse(p.Act(W));
            Assert.AreEqual(0, p.State.Turn);
            Assert.IsFalse(p.CanUndo);
        }

        [Test]
        public void LoopEndsAutomaticallyAtTheTurnLimit()
        {
            Puzzle p = Corridor(2);
            p.Act(E); p.Act(E);
            Assert.AreEqual(1, p.CurrentLoop);
            Assert.AreEqual(0, p.State.Turn);
        }

        [Test]
        public void UndoGoesBackThroughLoops()
        {
            Puzzle p = Corridor(2);
            p.Act(E); p.Act(E);   // fin de boucle automatique
            p.Act(E);
            p.Undo();
            Assert.AreEqual(1, p.CurrentLoop);
            p.Undo();
            Assert.AreEqual(0, p.CurrentLoop);
            Assert.AreEqual(1, p.State.Turn);
            Assert.AreEqual(new Cell(2, 1), p.State.Characters[0].Pos);
        }

        [Test]
        public void NewActionClearsRedo()
        {
            Puzzle p = Corridor();
            p.Act(E);
            p.Undo();
            Assert.IsTrue(p.CanRedo);
            p.Act(CharAction.Wait);
            Assert.IsFalse(p.CanRedo);
        }

        [Test]
        public void RestartLoopIsUndoable()
        {
            Puzzle p = Corridor();
            p.Act(E); p.Act(E);
            p.RestartLoop();
            Assert.AreEqual(0, p.State.Turn);
            p.Undo();
            Assert.AreEqual(2, p.State.Turn);
        }

        [Test]
        public void PreviousLoopsReplayWhileTheNextOneIsPlayed()
        {
            Puzzle p = Corridor();
            p.Act(E); p.Act(E);
            p.EndLoop();
            Assert.AreEqual(new Cell(1, 1), p.State.Characters[0].Pos);
            p.Act(CharAction.Wait);
            Assert.AreEqual(new Cell(2, 1), p.State.Characters[0].Pos);
            p.Act(CharAction.Wait);
            p.Act(CharAction.Wait);
            Assert.AreEqual(new Cell(3, 1), p.State.Characters[0].Pos, "Reste sur place après la fin de son enregistrement");
        }

        [Test]
        public void FailsWhenTheLastLoopRunsOutOfTurns()
        {
            Puzzle p = Corridor(1);
            p.Act(CharAction.Wait);
            p.Act(CharAction.Wait);
            Assert.IsTrue(p.Failed);
        }

        [Test]
        public void PredictionShowsPastLoopsFuture()
        {
            Puzzle p = Corridor();
            p.Act(E); p.Act(E); p.Act(E);
            p.EndLoop();
            var future = p.PredictFuture();
            Assert.AreEqual(5, future.Count);
            Assert.AreEqual(new Cell(4, 1), future[future.Count - 1].Characters[0].Pos);
        }
    }
}
