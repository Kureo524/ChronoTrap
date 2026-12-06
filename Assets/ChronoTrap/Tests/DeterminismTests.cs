using System.Collections.Generic;
using ChronoTrap.Sim;
using NUnit.Framework;

namespace ChronoTrap.Tests
{
    /// <summary>
    /// Preuves de déterminisme. Ces tests tournent à la fois dans le Test Runner de Unity (EditMode)
    /// et hors Unity via `dotnet test Tools/SimTests` (mêmes fichiers sources).
    /// </summary>
    public class DeterminismTests
    {
        private const int Ticks = 6000; // 100 s de jeu

        /// <summary>Joue une run avec l'AutoPilot et renvoie le hash de l'état à chaque tick + le journal d'entrées.</summary>
        private static List<ulong> PlayWithBot(ulong seed, int ticks, out InputLog log)
        {
            var s = Simulation.NewRun(seed);
            var bot = new AutoPilot(seed ^ 0xABCDEF);
            var scratch = new StateWriter();
            var hashes = new List<ulong>(ticks);
            log = new InputLog(seed);
            for (int t = 0; t < ticks; t++)
            {
                InputFrame input = bot.Next(s);
                log.Add(input);
                Simulation.Step(s, input);
                hashes.Add(s.ComputeHash(scratch));
            }
            return hashes;
        }

        private static List<ulong> Replay(InputLog log)
        {
            var s = Simulation.NewRun(log.Seed);
            var scratch = new StateWriter();
            var hashes = new List<ulong>(log.Count);
            for (int t = 0; t < log.Count; t++)
            {
                Simulation.Step(s, log[t]);
                hashes.Add(s.ComputeHash(scratch));
            }
            return hashes;
        }

        private static void AssertSameHashes(List<ulong> a, List<ulong> b)
        {
            Assert.AreEqual(a.Count, b.Count);
            for (int t = 0; t < a.Count; t++)
                if (a[t] != b[t])
                    Assert.Fail("Divergence au tick " + t + " : " + a[t].ToString("X16") + " != " + b[t].ToString("X16"));
        }

        [TestCase(1UL)]
        [TestCase(42UL)]
        [TestCase(0xC0FFEEUL)]
        public void SameSeedAndInputs_GiveSameHashAtEveryTick(ulong seed)
        {
            List<ulong> a = PlayWithBot(seed, Ticks, out _);
            List<ulong> b = PlayWithBot(seed, Ticks, out _);
            AssertSameHashes(a, b);
        }

        [TestCase(7UL)]
        [TestCase(1234UL)]
        public void ReplayingRecordedInputs_ReproducesTheRun(ulong seed)
        {
            List<ulong> live = PlayWithBot(seed, Ticks, out InputLog log);
            List<ulong> replay = Replay(log);
            AssertSameHashes(live, replay);
        }

        [Test]
        public void SerializedInputLog_ReplaysIdentically()
        {
            List<ulong> live = PlayWithBot(99, Ticks, out InputLog log);
            InputLog loaded = InputLog.Deserialize(log.Serialize());
            AssertSameHashes(live, Replay(loaded));
        }

        [Test]
        public void SnapshotRestore_ThenContinue_MatchesUninterruptedRun()
        {
            List<ulong> live = PlayWithBot(5, Ticks, out InputLog log);

            var s = Simulation.NewRun(5);
            int cut = Ticks / 3;
            for (int t = 0; t < cut; t++) Simulation.Step(s, log[t]);

            // Restauration SANS Level en cache : la carte est régénérée depuis (seed, étage).
            GameState restored = GameState.Restore(s.Snapshot());
            Assert.AreEqual(s.ComputeHash(), restored.ComputeHash());

            for (int t = cut; t < Ticks; t++)
            {
                Simulation.Step(restored, log[t]);
                Assert.AreEqual(live[t], restored.ComputeHash(), "Divergence après restauration au tick " + t);
            }
        }

        [Test]
        public void DifferentSeeds_ProduceDifferentRuns()
        {
            List<ulong> a = PlayWithBot(1, 600, out _);
            List<ulong> b = PlayWithBot(2, 600, out _);
            Assert.AreNotEqual(a[a.Count - 1], b[b.Count - 1]);
        }

        [Test]
        public void BotActuallyExercisesTheGame()
        {
            // Garde-fou : un test de déterminisme sur une partie où il ne se passe rien ne prouverait rien.
            var s = Simulation.NewRun(42);
            var bot = new AutoPilot(42);
            int maxEnemies = 0, maxBullets = 0;
            for (int t = 0; t < Ticks && s.Phase == RunPhase.Playing; t++)
            {
                Simulation.Step(s, bot.Next(s));
                if (s.Enemies.Count > maxEnemies) maxEnemies = s.Enemies.Count;
                if (s.Bullets.Count > maxBullets) maxBullets = s.Bullets.Count;
            }
            Assert.Greater(maxEnemies, 0, "Le bot n'a jamais déclenché de combat");
            Assert.Greater(maxBullets, 0);
            Assert.Greater(s.Kills, 0, "Le bot n'a tué aucun ennemi");
        }
    }
}
