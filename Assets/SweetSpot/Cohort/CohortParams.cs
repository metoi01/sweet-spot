using System;
using System.Globalization;

namespace SweetSpot.Cohort
{
    /// <summary>Taranabilen davranış parametreleri (tasarım belgesi §10.2 tablosu).</summary>
    public enum CohortParam
    {
        QZero = 0,
        Delta = 1,
        BNear = 2,
        BFar = 3,
        PAd = 4,
        RAd = 5,
        G = 6,
        Lambda = 7,
        A = 8
    }

    /// <summary>Bir parametrenin tarama aralığı. VARSAYIM: aralık tahmin değil, tarama sınırıdır.</summary>
    public readonly struct ParamRange
    {
        public ParamRange(CohortParam param, string symbol, string meaning, double low, double high)
        {
            Param = param;
            Symbol = symbol;
            Meaning = meaning;
            Low = low;
            High = high;
        }

        public readonly CohortParam Param;
        public readonly string Symbol;
        public readonly string Meaning;
        public readonly double Low, High;

        /// <summary>Aralık ortası: "diğer parametreler aralık ortasındayken tarama" kuralının değeri.</summary>
        public double Mid => (Low + High) / 2.0;

        /// <summary>Aralığı <paramref name="count"/> eşit aralıklı noktaya böler (uçlar dahil). count >= 2.</summary>
        public double[] Points(int count)
        {
            if (count < 2) throw new ArgumentOutOfRangeException(nameof(count));
            double[] values = new double[count];
            for (int i = 0; i < count; i++) values[i] = Low + (High - Low) * i / (count - 1);
            return values;
        }
    }

    /// <summary>
    /// Beceri profili: oyuncunun denemeleri hangi botun kayıtlarından çekilir. VARSAYIM: bot karışımı,
    /// gerçek oyuncu beceri dağılımı değildir (bot gerçek oyuncu değildir).
    /// </summary>
    public sealed class SkillProfile
    {
        public SkillProfile(string name, string[] bots, double[] weights)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("ad boş", nameof(name));
            if (bots == null || weights == null || bots.Length == 0 || bots.Length != weights.Length)
                throw new ArgumentException("bot ve ağırlık listeleri aynı uzunlukta ve dolu olmalı");
            double sum = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] < 0 || double.IsNaN(weights[i]) || double.IsInfinity(weights[i])) throw new ArgumentOutOfRangeException(nameof(weights));
                sum += weights[i];
            }

            if (sum <= 0) throw new ArgumentException("ağırlıklar toplamı > 0 olmalı", nameof(weights));
            Name = name;
            Bots = (string[])bots.Clone();
            Weights = (double[])weights.Clone();
            double running = 0;
            Cumulative = new double[weights.Length];
            for (int i = 0; i < weights.Length; i++)
            {
                running += weights[i] / sum;
                Cumulative[i] = running;
            }

            // Yuvarlama payı ağırlığı 0 olan bota düşmesin: son pozitif ağırlıklı bottan itibaren birikimli = 1.
            int lastPositive = weights.Length - 1;
            while (weights[lastPositive] <= 0) lastPositive--;
            for (int i = lastPositive; i < weights.Length; i++) Cumulative[i] = 1.0;
        }

        public string Name { get; }
        public string[] Bots { get; }
        public double[] Weights { get; }

        /// <summary>Normalleştirilmiş birikimli ağırlık; son eleman 1.</summary>
        public double[] Cumulative { get; }

        /// <summary>[0,1) bir sayıdan bot sırası (Bots dizisindeki indeks).</summary>
        public int PickBot(double unit)
        {
            for (int i = 0; i < Cumulative.Length; i++)
            {
                if (unit < Cumulative[i]) return i;
            }

            return Cumulative.Length - 1;
        }
    }

    /// <summary>Üç senaryo: yalnız b_near ve g değişir (diğerleri aralık ortası). VARSAYIM.</summary>
    public readonly struct ScenarioDef
    {
        public ScenarioDef(string name, double bNear, double g)
        {
            Name = name;
            BNear = bNear;
            G = g;
        }

        public readonly string Name;
        public readonly double BNear, G;
    }

    /// <summary>Yük ölçeği. MVP değerleri §10.2'deki hesap; testler küçük ölçek verir.</summary>
    public readonly struct CohortScale
    {
        public CohortScale(int players, int days, int repeats, int gridPoints, ulong baseSeed, int preview)
        {
            if (players < 1) throw new ArgumentOutOfRangeException(nameof(players));
            if (days < 1) throw new ArgumentOutOfRangeException(nameof(days));
            if (repeats < 1) throw new ArgumentOutOfRangeException(nameof(repeats));
            if (gridPoints < 2) throw new ArgumentOutOfRangeException(nameof(gridPoints));
            Players = players;
            Days = days;
            Repeats = repeats;
            GridPoints = gridPoints;
            BaseSeed = baseSeed;
            Preview = preview;
        }

        public readonly int Players, Days, Repeats, GridPoints;

        /// <summary>Tekrar r'nin tohumu BaseSeed + r; tüm politikalar ve nokta çiftleri aynı tohumları kullanır (eşli tasarım).</summary>
        public readonly ulong BaseSeed;

        /// <summary>Kayıtlardan hangi önizleme ayarının çekileceği (2 = Açık Dolum açık).</summary>
        public readonly int Preview;

        /// <summary>
        /// MVP: 1000 oyuncu x 30 gün, 7 noktalı ızgara, 5 tekrar (§10.2). VARSAYIM: yük değerleri tarama tasarımıdır;
        /// tohum 20261129 keyfidir, sonuca anlam taşımaz.
        /// </summary>
        public static CohortScale Mvp => new CohortScale(1000, 30, 5, 7, 20261129UL, 2);
    }

    /// <summary>
    /// TÜM kohort parametreleri tek bu dosyada. Her sayı VARSAYIM: kaynaksızdır, tahmin değil tarama aralığıdır;
    /// gerçek oyuncu verisi değildir. Gelir göreli birimdir: ücretli devam = 1 birim (<see cref="PaidContinueValue"/>).
    /// Değişmez; <see cref="With"/> değiştirilmiş kopya verir.
    /// </summary>
    public sealed class CohortParams
    {
        /// <summary>
        /// Yalnız modelleme notu: q0 ve δ KAYIP BAŞINA uygulanır (model tanımı: her kayıptan sonra ayrılma kararı). Oturum başına
        /// uygulama başka bir modeldir; seçim bir modelleme varsayımıdır, oturum başına varyant koşulmadı. KURAL (testle sınanır):
        /// not hiçbir sayısal sonuç iddiası içermez; bir koşuda tutmanın bilgi taşıyıp taşımadığını rapor kendi verisinden
        /// "Bilgi taşımayan eksenler" kutusunda yazar. Rapor bu notu aynen yazar.
        /// </summary>
        public const string PerLossNote = "q0 ve δ kayıp başına uygulanır (model tanımı: her kayıptan sonra ayrılma kararı); kayıp sıklığı yüksek kayıtlarda tutma hızla düşebilir; "
            + "bu koşuda D7'nin bilgi taşıyıp taşımadığı raporun \"Bilgi taşımayan eksenler\" kutusunda yazılıdır. "
            + "Kayıp başına mı oturum başına mı: bir modelleme varsayımıdır; oturum başına varyant koşulmadı.";

        // ---- Taranan davranış parametreleri: sembol, anlam, aralık (§10.2 tablosu). VARSAYIM ----
        public static readonly ParamRange[] Ranges =
        {
            // q0: kayıp sonrası taban ayrılma olasılığı. VARSAYIM: 0,01-0,15.
            new ParamRange(CohortParam.QZero, "q0", "kayıp sonrası taban ayrılma", 0.01, 0.15),
            // δ: ardışık kayıp başına ayrılma artışı. VARSAYIM: 0-0,10.
            new ParamRange(CohortParam.Delta, "δ", "ardışık kayıp başına ayrılma artışı", 0.0, 0.10),
            // b_near: kıl payı kayıpta ücretli devam alma olasılığı. VARSAYIM: 0-0,20.
            new ParamRange(CohortParam.BNear, "b_near", "kıl payı kayıpta ücretli devam alma", 0.0, 0.20),
            // b_far: uzak kayıpta ücretli devam alma olasılığı. VARSAYIM: 0-0,05.
            new ParamRange(CohortParam.BFar, "b_far", "uzak kayıpta ücretli devam alma", 0.0, 0.05),
            // p_ad: reklam telafisini kabul olasılığı. VARSAYIM: 0-0,60.
            new ParamRange(CohortParam.PAd, "p_ad", "reklam telafisini kabul", 0.0, 0.60),
            // r_ad: bir reklam izlenmesinin göreli değeri (ücretli devam = 1). VARSAYIM: 0-0,20.
            new ParamRange(CohortParam.RAd, "r_ad", "reklam değeri (devam = 1)", 0.0, 0.20),
            // g: telafi sonrası ayrılmadaki göreli azalma. VARSAYIM: 0-0,50.
            new ParamRange(CohortParam.G, "g", "telafi sonrası ayrılmada göreli azalma", 0.0, 0.50),
            // λ: günlük doğal ayrılma olasılığı. VARSAYIM: 0,02-0,20.
            new ParamRange(CohortParam.Lambda, "λ", "günlük doğal ayrılma", 0.02, 0.20),
            // A: günlük deneme sayısı (en yakın tamsayıya yuvarlanır). VARSAYIM: 3-15.
            new ParamRange(CohortParam.A, "A", "günlük deneme", 3.0, 15.0)
        };

        // ---- Eşikler ve tanımlar. VARSAYIM ----

        /// <summary>Ücretli devamın göreli geliri: tanım gereği 1 birim (§10.1).</summary>
        public const double PaidContinueValue = 1.0;

        /// <summary>Hayal kırıklığı olayı: ardışık kayıp bu sayıya ulaşınca bir olay. VARSAYIM: 3 (§11.1).</summary>
        public const int FrustrationStreak = 3;

        /// <summary>Hayal kırıklığı sıklığı "100 denemede" olay sayısıdır (§11.1).</summary>
        public const int FrustrationPerAttempts = 100;

        /// <summary>Kutlama anı: bu ya da daha derin kaskad. VARSAYIM: 3 (§11.1).</summary>
        public const int CelebrationCascadeDepth = 3;

        /// <summary>Akış seviyesi: kazanılıp kalan hamle bu aralıkta. VARSAYIM: 1-3 (§11.1).</summary>
        public const int FlowMinMovesLeft = 1, FlowMaxMovesLeft = 3;

        /// <summary>Seviye ritmi cezası: ardışık iki seviyenin Greedy kazanma oranı bunun altında. VARSAYIM: 0,4 (§11.1).</summary>
        public const double RhythmWinRate = 0.4;

        /// <summary>Ritim raporunda kullanılan bot adı (kayıttaki 'bot' sütunu; büyük-küçük harf duyarsız).</summary>
        public const string RhythmBot = "Greedy";

        // ---- Beceri profilleri. VARSAYIM: bot karışımı, gerçek oyuncu beceri dağılımı değildir ----

        /// <summary>MVP: tek "orta" profil, Random/Greedy karışımı (§10.2). VARSAYIM: 0,5 / 0,5.</summary>
        public static SkillProfile MidProfile => new SkillProfile("Orta", new[] { "Random", "Greedy" }, new[] { 0.5, 0.5 });

        /// <summary>Genişletme: üç beceri profili. VARSAYIM: 0,8/0,2 - 0,5/0,5 - 0,2/0,8.</summary>
        public static SkillProfile[] ExpansionProfiles => new[]
        {
            new SkillProfile("Düşük", new[] { "Random", "Greedy" }, new[] { 0.8, 0.2 }),
            MidProfile,
            new SkillProfile("Yüksek", new[] { "Random", "Greedy" }, new[] { 0.2, 0.8 })
        };

        // ---- Senaryolar (§10.3): yalnız b_near ve g değişir. VARSAYIM ----

        /// <summary>Telafiye kötümser: yüksek b_near, düşük g. VARSAYIM: 0,16 / 0,05.</summary>
        public static ScenarioDef PessimisticScenario => new ScenarioDef("telafiye kötümser", 0.16, 0.05);

        /// <summary>Orta: iki parametre de aralık ortası.</summary>
        public static ScenarioDef MidScenario => new ScenarioDef("orta", Range(CohortParam.BNear).Mid, Range(CohortParam.G).Mid);

        /// <summary>Telafiye iyimser: düşük b_near, yüksek g. VARSAYIM: 0,04 / 0,45.</summary>
        public static ScenarioDef OptimisticScenario => new ScenarioDef("telafiye iyimser", 0.04, 0.45);

        public static ScenarioDef[] Scenarios => new[] { PessimisticScenario, MidScenario, OptimisticScenario };

        private readonly double[] values;

        private CohortParams(double[] values)
        {
            this.values = values;
        }

        /// <summary>Tüm parametreler aralık ortasında.</summary>
        public static CohortParams Default()
        {
            double[] v = new double[Ranges.Length];
            for (int i = 0; i < Ranges.Length; i++) v[i] = Ranges[i].Mid;
            return new CohortParams(v);
        }

        public static ParamRange Range(CohortParam param)
        {
            return Ranges[(int)param];
        }

        public double QZero => values[(int)CohortParam.QZero];
        public double Delta => values[(int)CohortParam.Delta];
        public double BNear => values[(int)CohortParam.BNear];
        public double BFar => values[(int)CohortParam.BFar];
        public double PAd => values[(int)CohortParam.PAd];
        public double RAd => values[(int)CohortParam.RAd];
        public double G => values[(int)CohortParam.G];
        public double Lambda => values[(int)CohortParam.Lambda];
        public double A => values[(int)CohortParam.A];

        /// <summary>Günlük deneme sayısı: A en yakın tamsayıya (yarım yukarı) yuvarlanır.</summary>
        public int AttemptsPerDay => (int)(A + 0.5);

        public double Get(CohortParam param)
        {
            return values[(int)param];
        }

        /// <summary>
        /// Bir parametresi değiştirilmiş kopya. Tarama aralığı dışı değer serbesttir (uç durum testleri için: ör. q0 = 0);
        /// yalnız sonlu olmayı, eksi olmamayı ve olasılıkların 1'i aşmamasını denetler.
        /// </summary>
        public CohortParams With(CohortParam param, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "parametre sonlu ve >= 0 olmalı: " + param);
            bool probability = param != CohortParam.RAd && param != CohortParam.A;
            if (probability && value > 1.0) throw new ArgumentOutOfRangeException(nameof(value), "olasılık <= 1 olmalı: " + param);
            double[] copy = (double[])values.Clone();
            copy[(int)param] = value;
            return new CohortParams(copy);
        }

        /// <summary>Senaryonun b_near ve g değerlerini uygulayan kopya.</summary>
        public CohortParams WithScenario(ScenarioDef scenario)
        {
            return With(CohortParam.BNear, scenario.BNear).With(CohortParam.G, scenario.G);
        }

        public static string Symbol(CohortParam param)
        {
            return Ranges[(int)param].Symbol;
        }

        public override string ToString()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < Ranges.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(Ranges[i].Symbol).Append('=').Append(values[i].ToString("0.######", CultureInfo.InvariantCulture));
            }

            return sb.ToString();
        }
    }
}
