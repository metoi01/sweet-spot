using NUnit.Framework;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.Sim.Bots;
using SweetSpot.Sim.Tests.Support;

namespace SweetSpot.Sim.Tests.Bots
{
    /// <summary>
    /// Bilgi sınırı: tahtası ve görünen önizlemesi aynı, önizleme ötesi gelecek farklı iki oturumda (ikiz kuyruk)
    /// maskeli bot AYNI kararı vermeli; maskesiz bot en az bir kez ayrışmalı (testin sızıntıyı yakalayabildiğinin kanıtı).
    /// </summary>
    [TestFixture]
    public sealed class TwinQueueTests
    {
        [TestCase(SimFixtures.SyntheticOne, 0, 6)]
        [TestCase(SimFixtures.SyntheticOne, 2, 6)]
        [TestCase(SimFixtures.SyntheticOne, 3, 6)]
        [TestCase(SimFixtures.SyntheticTwo, 2, 6)]
        public void MaskedBotDecidesTheSameOnTwinQueuesWhileTheUnmaskedBotDoesNot(string levelText, int preview, int seeds)
        {
            PieceRegistry pieces = SimFixtures.NewRegistry();
            string text = levelText.Replace("preview: 2", "preview: " + preview);
            GreedyBot masked = new GreedyBot();
            GreedyBot oracle = new GreedyBot(false);
            int decisions = 0;
            int oracleDiffers = 0;
            for (int seed = 0; seed < seeds; seed++)
            {
                GameSession session = SimFixtures.NewSession(pieces, text, seed);
                while (session.State == SessionState.Playing)
                {
                    GameSession twin = session.CloneWithRefill(TwinRefill.For(session, 1000 + seed));
                    for (int c = 0; c < session.Width; c++)
                        CollectionAssert.AreEqual(session.GetPreview(c), twin.GetPreview(c), "ikiz kuruldu: görünen önizleme aynı");

                    SwapMove real = masked.ChooseMove(session);
                    SwapMove other = masked.ChooseMove(twin);
                    Assert.IsTrue(real.A == other.A && real.B == other.B,
                        "maskeli bot gizli geleceğe göre karar verdi: önizleme " + preview + ", tohum " + seed + ", hamle " + session.MovesUsed);

                    SwapMove o1 = oracle.ChooseMove(session);
                    SwapMove o2 = oracle.ChooseMove(twin);
                    if (!(o1.A == o2.A && o1.B == o2.B)) oracleDiffers++;
                    decisions++;
                    session.TrySwap(real.A, real.B);
                }
            }

            Assert.Greater(decisions, seeds * 3);
            Assert.Greater(oracleDiffers, 0, "kontrol: maskesiz bot ikiz kuyruklarda ayrışır; yoksa test sızıntıyı yakalayamaz");
        }
    }
}
