using System.Collections.Generic;
using ChronoTrap.Sim;
using NUnit.Framework;

namespace ChronoTrap.Tests
{
    public class LevelTests
    {
        private static IEnumerable<string> LevelIds() => TestLevels.Ids();

        [TestCaseSource(nameof(LevelIds))]
        public void SolutionWins(string id)
        {
            LevelDef level = TestLevels.Load(id);
            Assert.IsNotEmpty(level.Solution, "Pas de solution de référence");
            Puzzle puzzle = TestLevels.PlaySolution(level);
            Assert.IsTrue(puzzle.Won, "La solution ne gagne pas");
        }

        [TestCaseSource(nameof(LevelIds))]
        public void SolutionNeedsEveryCharacter(string id)
        {
            // Si le niveau se gagne avec moins de personnages que prévu, il est mal conçu.
            LevelDef level = TestLevels.Load(id);
            Assert.AreEqual(level.Roster.Count, level.Solution.Count);
        }

        [TestCaseSource(nameof(LevelIds))]
        public void FirstCharacterCannotWinAlone(string id)
        {
            LevelDef level = TestLevels.Load(id);
            Assert.IsNull(Solver.SolveNextLoop(level, new List<List<CharAction>>()));
        }

        [TestCaseSource(nameof(LevelIds))]
        public void NoLoopOfTheSolutionIsSuperfluous(string id)
        {
            LevelDef level = TestLevels.Load(id);
            for (int k = 1; k < level.Solution.Count - 1; k++)
                Assert.IsNull(Solver.SolveNextLoop(level, level.Solution.GetRange(0, k)), (k + 1) + " boucles suffisent");
        }

        [TestCaseSource(nameof(LevelIds))]
        public void ReplayingSolutionGivesSameHashes(string id)
        {
            LevelDef level = TestLevels.Load(id);
            List<ulong> a = Hashes(TestLevels.PlaySolution(level));
            List<ulong> b = Hashes(TestLevels.PlaySolution(TestLevels.Load(id)));
            CollectionAssert.AreEqual(a, b);
        }

        [TestCaseSource(nameof(LevelIds))]
        public void UndoEverythingThenRedoEverything_RestoresTheSameStates(string id)
        {
            Puzzle puzzle = TestLevels.PlaySolution(TestLevels.Load(id));
            List<ulong> before = Hashes(puzzle);
            ulong finalHash = puzzle.State.ComputeHash();

            int undone = 0;
            while (puzzle.Undo()) undone++;
            Assert.AreEqual(0, puzzle.CurrentLoop);
            Assert.AreEqual(0, puzzle.State.Turn);

            for (int i = 0; i < undone; i++) Assert.IsTrue(puzzle.Redo());
            Assert.AreEqual(finalHash, puzzle.State.ComputeHash());
            CollectionAssert.AreEqual(before, Hashes(puzzle));
        }

        // Empreinte de toute la timeline de la solution. Les valeurs attendues ont été produites par
        // dotnet (.NET) : le même test sous Unity (Mono) prouve le déterminisme entre runtimes.
        [TestCase("01_relais", 7451573657980878330UL)]
        [TestCase("02_bond", 2291460942864763243UL)]
        [TestCase("03_contrepoids", 17279755694080133878UL)]
        [TestCase("04_pont", 3457848770805835193UL)]
        [TestCase("05_gel", 13800992256068928131UL)]
        [TestCase("06_ronde", 3240640046817338363UL)]
        [TestCase("07_rendez_vous", 15590445195366572264UL)]
        [TestCase("08_imprevisible", 1872759051508717346UL)]
        public void SolutionTimelineHashIsStable(string id, ulong expected)
        {
            Assert.AreEqual(expected, TimelineHash(TestLevels.PlaySolution(TestLevels.Load(id))), id);
        }

        public static ulong TimelineHash(Puzzle p)
        {
            ulong h = Fnv1a64.OffsetBasis;
            foreach (GameState s in p.Timeline) h = Fnv1a64.Combine(h, s.ComputeHash());
            return h;
        }

        private static List<ulong> Hashes(Puzzle p)
        {
            var list = new List<ulong>();
            foreach (GameState s in p.Timeline) list.Add(s.ComputeHash());
            return list;
        }
    }
}
