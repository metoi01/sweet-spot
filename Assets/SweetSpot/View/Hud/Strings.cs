using System.Globalization;

namespace SweetSpot.View.Hud
{
    /// <summary>
    /// Arayüz metinleri (Türkçe). Biçimlemede kültür sabittir (InvariantCulture). Metinler iki kaynaktan gelir:
    /// docs/image-prompts.md'deki ekran metinlerinin Türkçesi ve tasarım belgesi §8 ("Seviyeden çık"); ana ekran, ayarlar ve öğretici metinleri
    /// yalnız düğme adları ve oyunun gerçek kuralının (takas, hedef, Açık Dolum şeridi, hamle) düz anlatımıdır. Slogan ve dolgu cümle yoktur;
    /// fiyat (<see cref="PricePlaceholder"/>) yer tutucudur.
    /// </summary>
    public static class Strings
    {
        public const string MovesLabel = "Hamle";
        public const string StripCaption = "Sıradaki taşlar";
        public const string ReducedMotion = "Hareketi azalt";
        public const string DarkTheme = "Koyu tema";

        /// <summary>Hedef çipinde kalan 0 olunca sayının yerine yazılır (hedef gerçekten tamamlandı).</summary>
        public const string GoalDone = "Tamam";

        // Ana ekran, ayarlar ve öğretici: yalnız düğme adları ve oyunun kuralını anlatan kısa cümleler (slogan yok).
        public const string Play = "Oyna";
        public const string HowToPlay = "Nasıl oynanır";
        public const string SettingsTitle = "Ayarlar";
        public const string Back = "Geri";
        public const string Home = "Ana ekran";
        public const string Next = "İleri";
        public const string Skip = "Geç";
        public const string Begin = "Başla";

        /// <summary>Ana ekranda, oyun sürüyorken (en az bir hamle yapılmışsa) "Oyna"nın yerine: kaldığı yerden sürer.</summary>
        public const string Resume = "Devam et";

        // Öğretici: oyuncu ilk adımda halkalı iki taşı kendisi değiştirir; sonraki adımlar o hamlenin gerçek sonucunu anlatır.
        public const string TutorialSwap = "Halkalı iki taşın yerini değiştir: birini ötekinin üstüne sürükle ya da ikisine sırayla dokun.";
        public const string TutorialSwapHint = "Bu adımda yalnız halkalı iki taş. Onların yerini değiştir.";
        public const string TutorialGoals = "Hedeflerin bu çiplerde: sayı, o taştan kaç tane daha toplaman gerektiğini gösterir.";
        public const string TutorialMoves = "Her yer değiştirme bir hamle harcar. Hamlelerin bitmeden hedefleri tamamla.";
        public const string TutorialFresh = "Seviye baştan başlar.";
        public const string TutorialResume = "Oyun kaldığı yerden sürer.";

        public const string SheetTitle = "Hamlen bitti";
        public const string Leave = "Seviyeden çık";

        public const string WonTitle = "Seviye tamam";
        public const string LostTitle = "Seviye bitti";
        public const string LostBody = "Hedefler tamamlanmadı.";
        public const string PlayAgain = "Tekrar oyna";
        public const string Retry = "Yeniden dene";

        /// <summary>
        /// YER TUTUCU: ücretli devam fiyatı. Çekirdekte fiyat yoktur ve gerçek ödeme bu çalışmanın hedefi değildir (tasarım belgesi §1);
        /// "900" docs/image-prompts.md'deki örnek metindendir. Düğme yalnız simüle eder, hiçbir ödeme yapılmaz.
        /// </summary>
        public const string PricePlaceholder = "900 jeton";

        public static string FreeRescue(int moves)
        {
            return "+" + moves.ToString(CultureInfo.InvariantCulture) + " ücretsiz hamle al";
        }

        public static string AdRescue(int moves)
        {
            return "Reklam izle, +" + moves.ToString(CultureInfo.InvariantCulture) + " hamle";
        }

        public static string Continue(int moves)
        {
            return "+" + moves.ToString(CultureInfo.InvariantCulture) + " hamle ile devam et";
        }

        public static string Chain(int depth)
        {
            return "Zincir ×" + depth.ToString(CultureInfo.InvariantCulture);
        }

        public static string Bonus(int moves)
        {
            return "+" + moves.ToString(CultureInfo.InvariantCulture);
        }

        public static string GoalCount(int remaining)
        {
            return "× " + remaining.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Öğretici, Açık Dolum şeridi: derinlik oturumdan gelir (sayı uydurulmaz).</summary>
        public static string TutorialStrip(int depth)
        {
            return "Sıradaki taşlar: her sütuna düşecek sonraki " + depth.ToString(CultureInfo.InvariantCulture)
                + " taş burada önceden görünür. Hamlen onları değiştirmez.";
        }

        /// <summary>
        /// Şerit, hamleden sonra: düşen taşlardan kaçı şeritte önceden görünüyordu (TutorialLesson hamle öncesi kaydıyla tek tek doğrular).
        /// </summary>
        public static string TutorialStripAfter(int depth, int shownAndFell)
        {
            return "Sıradaki taşlar: her sütuna düşecek sonraki " + depth.ToString(CultureInfo.InvariantCulture)
                + " taş burada önceden görünür. Az önce düşen " + shownAndFell.ToString(CultureInfo.InvariantCulture)
                + " taş da burada görünüyordu.";
        }

        /// <summary>Hedef, hamleden sonra: hamlenin gerçekten topladığı miktar ve kalan.</summary>
        public static string TutorialGoalsAfter(string pieceId, bool blocker, int collected, int remaining)
        {
            string count = collected.ToString(CultureInfo.InvariantCulture);
            string left = remaining.ToString(CultureInfo.InvariantCulture);
            string did = blocker ? count + " " + PieceName(pieceId) + " açtı" : count + " " + PieceName(pieceId) + " topladı";
            return "Hedefin bu çipte. Hamlen " + did + "; kalan " + left + ". Sayı sıfıra inince hedef tamam.";
        }

        /// <summary>Hamle sayacı, hamleden sonra: kalan hamle gerçek sayıdır.</summary>
        public static string TutorialMovesAfter(int movesLeft, bool resumes)
        {
            return "Her yer değiştirme bir hamle harcar: şimdi " + movesLeft.ToString(CultureInfo.InvariantCulture)
                + " kaldı. Hamlen bitmeden hedefleri tamamla. " + (resumes ? TutorialResume : TutorialFresh);
        }

        /// <summary>Taşın Türkçe adı (sanattaki nesne: kiraz, nane, kristal, limon, jöle, hediye kutusu).</summary>
        public static string PieceName(string pieceId)
        {
            switch (pieceId)
            {
                case "red": return "kiraz";
                case "green": return "nane";
                case "blue": return "kristal";
                case "yellow": return "limon";
                case "purple": return "jöle";
                case "box": return "kutu";
                default: return "taş";
            }
        }

        public static string MovesLeft(int moves)
        {
            return "Kalan hamle: " + moves.ToString(CultureInfo.InvariantCulture);
        }
    }
}
