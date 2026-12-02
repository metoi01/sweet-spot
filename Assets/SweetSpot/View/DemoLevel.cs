namespace SweetSpot.View
{
    /// <summary>
    /// Görünümün kendi deneme seviyesi (sentetik metin; Levels/ klasörü başka paketindir). Seviye ayrıştırıcıdan geçer:
    /// 9x9, 5 renk, beş kutu, Açık Dolum önizlemesi 2. Sayılar (hamle, hedef) oynanabilirlik denemesi içindir, zorluk ölçümü değildir.
    /// </summary>
    public static class DemoLevel
    {
        public const string Id = "view-demo";

        public const string Text =
            "id: view-demo\n" +
            "tier: normal\n" +
            "moves: 18\n" +
            "continue: 5\n" +
            "colors: 5\n" +
            "preview: 2\n" +
            "goal: collect red 14\n" +
            "goal: clear box 3\n" +
            "grid:\n" +
            ". . . . . . . . .\n" +
            ". . . . . . . . .\n" +
            ". . B . . . B . .\n" +
            ". . . . . . . . .\n" +
            ". . . . B . . . .\n" +
            ". . . . . . . . .\n" +
            ". . B . . . B . .\n" +
            ". . . . . . . . .\n" +
            ". . . . . . . . .\n";
    }
}
