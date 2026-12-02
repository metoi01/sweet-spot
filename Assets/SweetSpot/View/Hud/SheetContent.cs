using System;
using System.Collections.Generic;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Session;

namespace SweetSpot.View.Hud
{
    /// <summary>Düğmenin görünümü. Üçü de aynı boyda ve aynı yazı ağırlığındadır; yalnız dolgu farkı vardır.</summary>
    public enum ButtonLook
    {
        Primary = 0,
        Outlined = 1,
        Plain = 2
    }

    public sealed class SheetButton
    {
        public SheetButton(string id, string label, ButtonLook look, string caption = null, string price = null)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Label = label ?? throw new ArgumentNullException(nameof(label));
            Look = look;
            Caption = caption ?? label;
            Price = price;
        }

        public string Id { get; }

        /// <summary>Düğmenin tam metni (fiyat dahil); okuyucu ve testler için tek dize.</summary>
        public string Label { get; }

        /// <summary>Düğme yüzündeki yazı (fiyat hariç); fiyat yoksa <see cref="Label"/> ile aynı.</summary>
        public string Caption { get; }

        /// <summary>Ücretli devamın fiyatı (jeton simgesiyle yanında gösterilir); yoksa null.</summary>
        public string Price { get; }

        public ButtonLook Look { get; }
    }

    /// <summary>Alt sayfanın içeriği (saf veri): başlık, isteğe bağlı gerekçe satırı ve düğmeler.</summary>
    public sealed class SheetContent
    {
        public SheetContent(string title, string body, IReadOnlyList<SheetButton> buttons)
        {
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Body = body;
            Buttons = buttons ?? throw new ArgumentNullException(nameof(buttons));
        }

        public string Title { get; }

        /// <summary>Gerekçe ya da açıklama satırı; yoksa null.</summary>
        public string Body { get; }

        public IReadOnlyList<SheetButton> Buttons { get; }
    }

    /// <summary>
    /// Telafi / ücretli devam alt sayfasının içeriğini kurar (saf C#; tasarım belgesi §8 "teklif ekranı" kuralları burada ve testlerde sabittir).
    /// Dürüstlük kuralları: gerekçe satırı çekirdeğin <c>Reason</c> metnidir (uydurulmaz); ücretli devamın fiyatı düğmede açıktır;
    /// geri sayım, konfeti, baskı dili yoktur; ret düğmesi ("Seviyeden çık") diğerleriyle aynı boyda ve aynı yazı ağırlığındadır, kırmızı değildir;
    /// ücretli devam hiçbir zaman birincil (vurgulu) düğme yapılmaz.
    /// </summary>
    public static class RescueSheetModel
    {
        public const string FreeId = "rescue";
        public const string ContinueId = "continue";
        public const string LeaveId = "leave";

        /// <summary>
        /// Telafi bekliyorsa: gerekçe + telafi düğmesi (birincil) + ücretli devam + çıkış. Telafi yoksa ve devam sunulmuşsa:
        /// yalnız devam (çerçeveli) + çıkış (eşit ağırlık). Devam sunulmuyorsa yalnız çıkış.
        /// </summary>
        public static SheetContent Build(RescueOffer? rescue, int continueMoves, string priceLabel)
        {
            List<SheetButton> buttons = new List<SheetButton>();
            string body = null;
            bool hasRescue = rescue.HasValue && rescue.Value.Kind != RescueKind.None;
            if (hasRescue)
            {
                RescueOffer offer = rescue.Value;
                body = offer.Reason;
                string label = offer.Kind == RescueKind.RewardedAd ? Strings.AdRescue(offer.ExtraMoves) : Strings.FreeRescue(offer.ExtraMoves);
                buttons.Add(new SheetButton(FreeId, label, ButtonLook.Primary));
            }

            if (continueMoves > 0)
            {
                string caption = Strings.Continue(continueMoves);
                string label = caption + " · " + priceLabel;
                buttons.Add(new SheetButton(ContinueId, label, ButtonLook.Outlined, caption, priceLabel));
            }

            buttons.Add(new SheetButton(LeaveId, Strings.Leave, ButtonLook.Plain));
            return new SheetContent(Strings.SheetTitle, body, buttons);
        }

        /// <summary>Oturumdaki bekleyen tekliflerden içerik kurar (oturum OutOfMoves'tayken).</summary>
        public static SheetContent FromSession(GameSession session, string priceLabel)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            int continueMoves = session.ContinueTaken ? 0 : session.Level.ContinueMoves;
            return Build(session.PendingRescue, continueMoves, priceLabel);
        }
    }

    /// <summary>Seviye sonu panelinin içeriği: kazanma ve kaybetme (kıl payı vurgusu yok; anti-hedef).</summary>
    public static class EndSheetModel
    {
        public const string AgainId = "again";

        public static SheetContent Won(int movesLeft)
        {
            return new SheetContent(Strings.WonTitle, Strings.MovesLeft(movesLeft),
                new[] { new SheetButton(AgainId, Strings.PlayAgain, ButtonLook.Primary) });
        }

        public static SheetContent Lost()
        {
            return new SheetContent(Strings.LostTitle, Strings.LostBody,
                new[] { new SheetButton(AgainId, Strings.Retry, ButtonLook.Outlined) });
        }
    }
}
