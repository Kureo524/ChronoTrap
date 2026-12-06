using ChronoTrap.Sim;
using NUnit.Framework;

namespace ChronoTrap.Tests
{
    public class CoreTests
    {
        [Test]
        public void Pcg32_MatchesReferenceImplementation()
        {
            // Valeurs de référence de pcg32-demo (pcg32_srandom_r(&rng, 42, 54)).
            var rng = new DeterministicRandom(42, 54);
            uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], rng.NextUInt(), "Sortie " + i);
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

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(4, 2)]
        [TestCase(2, 1.4142)]
        [TestCase(10000, 100)]
        public void Sqrt_IsAccurate(int value, double expected)
        {
            double actual = FixMath.Sqrt(Fix.FromInt(value)).Raw / 65536.0;
            Assert.AreEqual(expected, actual, 0.001);
        }

        [Test]
        public void SinTable_HasExpectedSymmetries()
        {
            Assert.AreEqual(0, FixMath.Sin(0).Raw);
            Assert.AreEqual(Fix.OneRaw, FixMath.Sin(64).Raw);
            Assert.AreEqual(-Fix.OneRaw, FixMath.Sin(192).Raw);
            for (int a = 0; a < 256; a++)
                Assert.AreEqual(FixMath.Sin(a).Raw, -FixMath.Sin(256 - a).Raw, "angle " + a);
        }

        [Test]
        public void AngleOf_InvertsDirection()
        {
            for (int a = 0; a < 256; a++)
                Assert.AreEqual(a, FixMath.AngleOf(FixMath.Direction(a)));
        }

        [Test]
        public void InputFrame_PackRoundTrip()
        {
            for (int mx = -1; mx <= 1; mx++)
                for (int my = -1; my <= 1; my++)
                    for (int aim = 0; aim < 256; aim += 17)
                        for (int b = 0; b < 4; b++)
                        {
                            var f = new InputFrame(mx, my, aim, (InputButtons)b);
                            Assert.AreEqual(f, InputFrame.Unpack(f.Pack()));
                        }
        }

        [Test]
        public void FixArithmetic_IsExact()
        {
            Assert.AreEqual(Fix.FromInt(6), Fix.FromInt(2) * Fix.FromInt(3));
            Assert.AreEqual(Fix.Half, Fix.One / Fix.FromInt(2));
            Assert.AreEqual(-1, (-Fix.Half).FloorToInt());
            Assert.AreEqual(Fix.Ratio(3, 10), Fix.Ratio(3, 10));
        }
    }
}
