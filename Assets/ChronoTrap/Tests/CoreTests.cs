using ChronoTrap.Sim;
using NUnit.Framework;

namespace ChronoTrap.Tests
{
    public class CoreTests
    {
        [Test]
        public void Pcg32_MatchesReferenceImplementation()
        {
            // Sorties de pcg32-demo avec pcg32_srandom_r(&rng, 42, 54).
            var rng = new DeterministicRandom(42, 54);
            uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
            foreach (uint e in expected) Assert.AreEqual(e, rng.NextUInt());
        }

        [Test]
        public void Rng_StateRoundTripsThroughSerialization()
        {
            var a = new DeterministicRandom(123);
            for (int i = 0; i < 10; i++) a.NextUInt();
            var w = new StateWriter();
            a.Write(w);
            var b = DeterministicRandom.Read(new StateReader(w.ToArray()));
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.NextUInt(), b.NextUInt());
        }

        [Test]
        public void Rng_RangeStaysInBounds()
        {
            var rng = new DeterministicRandom(9);
            for (int i = 0; i < 10000; i++)
            {
                int v = rng.Range(-3, 4);
                Assert.That(v >= -3 && v < 4);
            }
        }

        [Test]
        public void ActionTokensRoundTrip()
        {
            foreach (string t in new[] { ".", "n", "e", "s", "w", "N", "E", "S", "W" })
                Assert.AreEqual(t, CharAction.Parse(t).ToToken());
            for (byte b = 0; b < 12; b++)
            {
                CharAction a = CharAction.Decode(b);
                Assert.AreEqual(a, CharAction.Decode(a.Encode()));
            }
        }

        [Test]
        public void CloneIsDeepAndHashesEqual()
        {
            var level = TestLevels.FromMap(4, "walker", "######", "#1*..#", "######");
            GameState s = GameState.Initial(level, 1);
            GameState c = s.Clone();
            Assert.AreEqual(s.ComputeHash(), c.ComputeHash());
            c.Crates[0].Pos = new Cell(3, 1);
            Assert.AreNotEqual(s.ComputeHash(), c.ComputeHash());
            Assert.AreEqual(new Cell(2, 1), s.Crates[0].Pos);
        }

        [Test]
        public void StateSerializationRoundTrips()
        {
            LevelDef level = TestLevels.Load("07_rendez_vous");
            Puzzle p = TestLevels.PlaySolution(level);
            foreach (GameState s in p.Timeline)
            {
                GameState copy = GameState.Read(new StateReader(s.Serialize()), level);
                Assert.AreEqual(s.ComputeHash(), copy.ComputeHash());
            }
        }
    }
}
