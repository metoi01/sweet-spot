using System;
using System.Collections.Generic;
using NUnit.Framework;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Tests.Support;

namespace SweetSpot.Core.Tests.Rng
{
    public sealed class CounterRngTests
    {
        [Test]
        public void At_MatchesPublishedSplitMix64Vectors_ForSeedZero()
        {
            // SplitMix64'ün tohum 0 için bilinen ilk üç çıktısı (Vigna).
            Assert.AreEqual(0xE220A8397B1DCDAFUL, CounterRng.At(0UL, 0UL));
            Assert.AreEqual(0x6E789E6AA1B965F4UL, CounterRng.At(0UL, 1UL));
            Assert.AreEqual(0x06C45D188009454FUL, CounterRng.At(0UL, 2UL));
        }

        [Test]
        public void At_MatchesKnownVectors_ForSeed1234567()
        {
            ulong[] expected =
            {
                6457827717110365317UL, 3203168211198807973UL, 9817491932198370423UL,
                4593380528125082431UL, 16408922859458223821UL
            };
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], CounterRng.At(1234567UL, (ulong)i), "n=" + i);
        }

        [Test]
        public void Hash_GoldenValues()
        {
            // Bağımsız Python gerçeklemesinden (zincirleme At: akış, a, b).
            Assert.AreEqual(0xBDC7D5E024E5780FUL, CounterRng.Hash(42, RngStream.Refill, 0, 0));
            Assert.AreEqual(0xEA801258CCE8EAE1UL, CounterRng.Hash(42, RngStream.Refill, 3, 7));
            Assert.AreEqual(0xB012F54DF2B0C281UL, CounterRng.Hash(42, RngStream.Initial, 0, 0));
            Assert.AreEqual(0xC5BA775D5DD0EEC0UL, CounterRng.Hash(-1, RngStream.Bot, 5, 6));
        }

        [Test]
        public void Hash_IsDeterministic_AndStreamsAreIndependent()
        {
            Assert.AreEqual(CounterRng.Hash(9, RngStream.Refill, 1, 2), CounterRng.Hash(9, RngStream.Refill, 1, 2));
            HashSet<ulong> seen = new HashSet<ulong>();
            foreach (RngStream stream in new[] { RngStream.Refill, RngStream.Initial, RngStream.Shuffle, RngStream.Bot })
            {
                Assert.IsTrue(seen.Add(CounterRng.Hash(9, stream, 1, 2)), "akış " + stream + " başka bir akışla çakıştı");
            }
        }

        [Test]
        public void Hash_DependsOnEveryInput()
        {
            ulong baseline = CounterRng.Hash(9, RngStream.Refill, 1, 2);
            Assert.AreNotEqual(baseline, CounterRng.Hash(10, RngStream.Refill, 1, 2));
            Assert.AreNotEqual(baseline, CounterRng.Hash(9, RngStream.Refill, 2, 2));
            Assert.AreNotEqual(baseline, CounterRng.Hash(9, RngStream.Refill, 1, 3));
            Assert.AreNotEqual(CounterRng.Hash(9, RngStream.Refill, 1, 2), CounterRng.Hash(9, RngStream.Refill, 2, 1));
        }

        [Test]
        public void Range_StaysInBound_AndCoversAllValues()
        {
            int[] counts = new int[5];
            for (ulong i = 0; i < 5000; i++)
            {
                int v = CounterRng.Range(CounterRng.Hash(1, RngStream.Refill, 0, i), 5);
                Assert.That(v, Is.InRange(0, 4));
                counts[v]++;
            }

            for (int v = 0; v < 5; v++) Assert.That(counts[v], Is.InRange(800, 1200), "değer " + v + " dengesiz dağılıyor");
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void Range_InvalidBound_Throws(int bound)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CounterRng.Range(5UL, bound));
        }
    }

    public sealed class RefillQueueTests
    {
        private static readonly int[] Colors = { 0, 1, 2, 3, 4 };

        [Test]
        public void Sequence_MatchesGoldenValues()
        {
            // Bağımsız Python gerçeklemesi: renk = Hash(tohum, Refill, sütun, sıra) mod 5.
            int[][] expected =
            {
                new[] { 4, 1, 0, 2, 3, 4 },
                new[] { 0, 1, 3, 4, 2, 0 },
                new[] { 3, 3, 0, 1, 0, 4 }
            };
            RefillQueue queue = new RefillQueue(12345, Colors, 3);
            for (int col = 0; col < 3; col++)
            {
                for (int k = 0; k < 6; k++)
                {
                    int queueIndex;
                    Assert.AreEqual(expected[col][k], queue.Take(col, out queueIndex), "sütun " + col + " sıra " + k);
                    Assert.AreEqual(k, queueIndex);
                }
            }
        }

        [Test]
        public void ColorTypes_AreMappedThroughTheList()
        {
            // Üç renkli oyunda tür numaraları 10, 20, 30 olsun: dizi altın değerlerle aynı, yalnız eşlenmiş.
            RefillQueue queue = new RefillQueue(7, new[] { 10, 20, 30 }, 5);
            int[] expectedColors = { 1, 2, 0, 1, 2, 2 };
            int[] types = { 10, 20, 30 };
            for (int k = 0; k < expectedColors.Length; k++)
            {
                int queueIndex;
                Assert.AreEqual(types[expectedColors[k]], queue.Take(4, out queueIndex));
            }
        }

        [Test]
        public void Taken_CountsPerColumn()
        {
            RefillQueue queue = new RefillQueue(1, Colors, 3);
            int ignored;
            queue.Take(1, out ignored);
            queue.Take(1, out ignored);
            queue.Take(2, out ignored);
            Assert.AreEqual(0, queue.Taken(0));
            Assert.AreEqual(2, queue.Taken(1));
            Assert.AreEqual(1, queue.Taken(2));
        }

        [Test]
        public void KthPieceOfColumn_DoesNotDependOnConsumptionOrder()
        {
            // Bağımsızlık: iki farklı tüketim sırası, sütun c'nin k'ıncı taşını değiştirmez.
            RefillQueue a = new RefillQueue(99, Colors, 4);
            RefillQueue b = new RefillQueue(99, Colors, 4);
            Dictionary<string, int> fromA = new Dictionary<string, int>();
            int[] orderA = { 0, 0, 1, 2, 3, 3, 3, 1, 0, 2 };
            int[] orderB = { 3, 2, 2, 2, 1, 0, 3, 3, 0, 1 };
            foreach (int col in orderA)
            {
                int k;
                int type = a.Take(col, out k);
                fromA[col + ":" + k] = type;
            }

            int matched = 0;
            foreach (int col in orderB)
            {
                int k;
                int type = b.Take(col, out k);
                int other;
                if (fromA.TryGetValue(col + ":" + k, out other))
                {
                    Assert.AreEqual(other, type, "sütun " + col + " sıra " + k);
                    matched++;
                }
            }

            Assert.Greater(matched, 4, "karşılaştırılan ortak taş sayısı çok az; test bir şey ölçmüyor");
        }

        [Test]
        public void TypeAt_IsPure_AndEqualsTake()
        {
            RefillQueue queue = new RefillQueue(5, Colors, 2);
            int peeked = queue.TypeAt(1, 3);
            int queueIndex = -1;
            int taken = -1;
            for (int k = 0; k <= 3; k++) taken = queue.Take(1, out queueIndex);
            Assert.AreEqual(3, queueIndex);
            Assert.AreEqual(peeked, taken);
            Assert.AreEqual(peeked, queue.TypeAt(1, 3), "TypeAt tüketimden etkilenmemeli");
        }

        [Test]
        public void Clone_IsIndependent()
        {
            RefillQueue queue = new RefillQueue(3, Colors, 2);
            int k;
            queue.Take(0, out k);
            IRefillSource copy = queue.Clone();
            int copyType = copy.Take(0, out k);
            Assert.AreEqual(1, k, "kopya, kaynağın sayacından devam eder");
            Assert.AreEqual(1, queue.Taken(0), "kopyadan alınan taş kaynağı ilerletmemeli");
            int sourceType = queue.Take(0, out k);
            Assert.AreEqual(copyType, sourceType);
        }

        [Test]
        public void DifferentSeeds_GiveDifferentSequences()
        {
            RefillQueue a = new RefillQueue(1, Colors, 1);
            RefillQueue b = new RefillQueue(2, Colors, 1);
            bool differs = false;
            for (int k = 0; k < 20; k++) differs |= a.TypeAt(0, k) != b.TypeAt(0, k);
            Assert.IsTrue(differs);
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new RefillQueue(1, null, 3));
            Assert.Throws<ArgumentException>(() => new RefillQueue(1, new int[0], 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RefillQueue(1, Colors, 0));
            RefillQueue queue = new RefillQueue(1, Colors, 2);
            int ignored;
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.Take(2, out ignored));
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.Taken(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.TypeAt(0, -1));
        }

        [Test]
        public void Sequence_IsCultureIndependent()
        {
            RefillQueue reference = new RefillQueue(12345, Colors, 3);
            int[] baseline = new int[6];
            for (int k = 0; k < 6; k++) baseline[k] = reference.TypeAt(0, k);
            using (new CultureScope("tr-TR"))
            {
                RefillQueue turkish = new RefillQueue(12345, Colors, 3);
                for (int k = 0; k < 6; k++) Assert.AreEqual(baseline[k], turkish.TypeAt(0, k));
            }
        }
    }
}
