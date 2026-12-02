using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;
using SweetSpot.Core.Model;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.Support
{
    /// <summary>Testler için: Main.uxml'den kopyalanmış, panele bağlı olmayan bir arayüz ağacı ve denetleyici kurar.</summary>
    public static class ViewFixtures
    {
        public static VisualElement NewRoot()
        {
            VisualTreeAsset layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(SceneBuilder.LayoutPath);
            StyleSheet theme = AssetDatabase.LoadAssetAtPath<StyleSheet>(SceneBuilder.ThemePath);
            VisualElement root = new VisualElement();
            layout.CloneTree(root);
            root.styleSheets.Add(theme);
            return root;
        }

        public static GameController NewController(GameConfig config = null)
        {
            GameController controller = new GameController(NewRoot(), config ?? new GameConfig());
            controller.Board.SetAvailableSize(360f, 520f);
            return controller;
        }

        /// <summary>Oturumdaki ilk geçerli hamleyi döner.</summary>
        public static SwapMove FirstMove(GameSession session)
        {
            IReadOnlyList<SwapMove> moves = session.GetValidMoves();
            return moves[0];
        }

        /// <summary>Çekirdek tahtası ile görünür tahta ve önizleme şeridi aynı mı; değilse açıklama döner, aynıysa null.</summary>
        public static string Diff(GameController c)
        {
            BoardSnapshot core = c.Session.Snapshot();
            BoardSnapshot visual = c.Board.VisualSnapshot();
            if (!core.Equals(visual)) return "görünür tahta çekirdekle farklı:\nçekirdek:\n" + core + "görünür:\n" + visual;
            if (c.Session.PreviewDepth > 0)
            {
                for (int col = 0; col < core.Width; col++)
                {
                    IReadOnlyList<int> want = c.Session.GetPreview(col);
                    List<int> have = c.Board.StripTypes(col);
                    if (want.Count != have.Count) return "şerit " + col + " uzunluğu " + have.Count + " beklenen " + want.Count;
                    for (int i = 0; i < want.Count; i++)
                    {
                        if (want[i] != have[i]) return "şerit " + col + " yuva " + i + ": " + have[i] + " beklenen " + want[i];
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Sabit teklif veren politika (yalnız test): oturumdan gelen bağlamdan gerekçeyi kurar. Gerekçe biçimi gerçek
        /// FrustrationGatedPolicy ile aynıdır; ekran görüntüleri bu fikstürü değil gerçek politikayı kullanır.
        /// </summary>
        public sealed class AlwaysOfferPolicy : IRescuePolicy
        {
            private readonly RescueKind kind;

            public AlwaysOfferPolicy(RescueKind kind)
            {
                this.kind = kind;
            }

            public string Name => "AlwaysOffer";

            public RescueOffer Decide(in RescueContext context)
            {
                string head = context.ConsecutiveLossesOverall + " kayıp üst üste; hedefe " + context.RemainingGoalUnits + " kaldı: ";
                return kind == RescueKind.RewardedAd ? RescueOffer.RewardedAd(3, head + "reklam izle, +3 hamle") : RescueOffer.Free(3, head + "ücretsiz +3 hamle");
            }
        }
    }
}
