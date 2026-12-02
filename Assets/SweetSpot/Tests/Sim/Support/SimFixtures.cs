using System;
using System.Collections.Generic;
using System.Globalization;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;
using SweetSpot.Sim.Bots;

namespace SweetSpot.Sim.Tests.Support
{
    /// <summary>Test yardımcıları: bilinmeyen taşlı kayıt, sentetik seviyeler (LevelTextParser'a metin olarak), sabit dolum.</summary>
    public static class SimFixtures
    {
        // Varsayılan taş türü numaraları (DefaultPieces): renkler 0..4, kutu 5.
        public const int Red = 0;
        public const int Green = 1;
        public const int Blue = 2;
        public const int Yellow = 3;
        public const int Purple = 4;

        /// <summary>Rastgele hücreli 6x6, kutusuz, kırmızı toplama hedefi.</summary>
        public const string SyntheticOne =
            "id: s1\ntier: normal\nmoves: 10\ncontinue: 3\ncolors: 4\npreview: 2\ngoal: collect red 24\ngrid:\n" +
            ". . . . . .\n. . . . . .\n. . . . . .\n. . . . . .\n. . . . . .\n. . . . . .\n";

        /// <summary>Zor 6x6: 8 hamlede 40 kırmızı (iyi bot bile kaybeder); kayıp ve ek hamle yolunu sınamak için.</summary>
        public const string SyntheticHard =
            "id: s3\ntier: hard\nmoves: 8\ncontinue: 3\ncolors: 4\npreview: 2\ngoal: collect red 40\ngrid:\n" +
            ". . . . . .\n. . . . . .\n. . . . . .\n. . . . . .\n. . . . . .\n. . . . . .\n";

        /// <summary>Kutulu 6x6, iki hedef (yeşil topla, kutu temizle).</summary>
        public const string SyntheticTwo =
            "id: s2\ntier: hard\nmoves: 12\ncontinue: 4\ncolors: 4\npreview: 2\ngoal: collect green 14\ngoal: clear box 4\ngrid:\n" +
            ". . . . . .\n. B . . B .\n. . . . . .\n. . B . . .\n. B . . B .\n. . . . . .\n";

        public static PieceRegistry NewRegistry()
        {
            PieceRegistry registry = DefaultPieces.CreateRegistry();
            MaskedOracle.RegisterUnknown(registry);
            return registry;
        }

        public static GameSession NewSession(PieceRegistry pieces, string levelText, long seed, IRescuePolicy policy = null, IRefillSource refill = null)
        {
            LevelDefinition level = LevelTextParser.Parse(levelText, pieces);
            return new GameSession(level, seed, pieces, DefaultPieces.CreateRecipes(), policy ?? new NoRescuePolicy(), null, AttemptHistory.First, refill);
        }

        /// <summary>
        /// "Two" fikstürü (5x3): ilk hamle (0,2)-(1,2) üstte 3 kırmızı yok eder, dolum R U R gelir; ikinci hamle (0,1)-(1,1)
        /// yine 3 kırmızı yok eder, dolum P P G gelir. Zincirleme yoktur. moves 1, continue 0 (E_max = 5).
        /// </summary>
        public static string TwoLevel(int redGoal)
        {
            return "id: two\nmoves: 1\ncontinue: 0\ncolors: 5\npreview: 0\ngoal: collect red " + redGoal.ToString(CultureInfo.InvariantCulture) + "\ngrid:\n" +
                   "R R G U Y\nG R R Y U\nU Y P G P\n";
        }

        public static SequenceRefill TwoRefill()
        {
            return new SequenceRefill(
                new[] { Red, Purple },
                new[] { Blue, Purple },
                new[] { Red, Green },
                new[] { Yellow },
                new[] { Blue });
        }

        public static readonly SwapMove TwoFirstMove = new SwapMove(new GridPos(0, 2), new GridPos(1, 2));
        public static readonly SwapMove TwoSecondMove = new SwapMove(new GridPos(0, 1), new GridPos(1, 1));

        /// <summary>
        /// "Mask" fikstürü (6x3): (0,5)-(1,5) hamlesi üst sağda 3 kırmızı yok eder; GERÇEK dolum R R R olduğundan zincirleme 3 kırmızı daha
        /// yok olur (kazanç 6). Başka hamleler zincirleme vermez; (0,1)-(0,2), (0,2)-(0,3) ve (0,5)-(1,5) maskeli bakışta eşit (kazanç 3, temizlenen 3). Maskeleme dolumu gizlediğinde (preview 0) bot bunu göremez.
        /// </summary>
        public static string MaskLevel(int preview)
        {
            return "id: mask\nmoves: 10\ncontinue: 0\ncolors: 5\npreview: " + preview.ToString(CultureInfo.InvariantCulture) + "\ngoal: collect red 30\ngrid:\n" +
                   "R R G R R G\nU Y P U Y R\nY U P Y U P\n";
        }

        /// <param name="secondRow">Sağ üç sütunun ikinci dolum taşı (3, 4, 5. sütun).</param>
        public static SequenceRefill MaskRefill(int secondRow0, int secondRow1, int secondRow2)
        {
            return new SequenceRefill(
                new[] { Yellow },
                new[] { Purple },
                new[] { Blue },
                new[] { Red, secondRow0 },
                new[] { Red, secondRow1 },
                new[] { Red, secondRow2 });
        }

        public static readonly SwapMove MaskCascadeMove = new SwapMove(new GridPos(0, 5), new GridPos(1, 5));
    }

    /// <summary>Test dolum kaynağı: her sütun kendi taş türü dizisini döngüyle verir.</summary>
    public sealed class SequenceRefill : IRefillSource
    {
        private readonly int[][] script;
        private readonly int[] taken;

        public SequenceRefill(params int[][] perColumn)
        {
            if (perColumn == null || perColumn.Length == 0) throw new ArgumentException("en az bir sütun dizisi gerekir");
            script = perColumn;
            taken = new int[perColumn.Length];
        }

        private SequenceRefill(SequenceRefill other)
        {
            script = other.script;
            taken = (int[])other.taken.Clone();
        }

        public int Take(int column, out int queueIndex)
        {
            queueIndex = taken[column];
            taken[column]++;
            int[] sequence = script[column];
            return sequence[queueIndex % sequence.Length];
        }

        public int Taken(int column)
        {
            return taken[column];
        }

        public int Peek(int column, int offset)
        {
            int[] sequence = script[column];
            return sequence[(taken[column] + offset) % sequence.Length];
        }

        public IRefillSource Clone()
        {
            return new SequenceRefill(this);
        }
    }

    /// <summary>Test politikası: sorulduğunda her zaman ücretsiz +3 hamle teklif eder (telafi + devam akışını her kayıpta sınamak için).</summary>
    public sealed class AlwaysRescuePolicy : IRescuePolicy
    {
        public string Name => "AlwaysRescue";

        public RescueOffer Decide(in RescueContext context)
        {
            return RescueOffer.Free(3, "test politikası");
        }
    }

    /// <summary>Test botu: verilen hamleleri sırayla oynar; bitince ilk geçerli hamleyi seçer.</summary>
    public sealed class ScriptedBot : IBot
    {
        private readonly SwapMove[] script;
        private int next;

        public ScriptedBot(params SwapMove[] script)
        {
            this.script = script;
        }

        public string Name => "scripted";

        public SwapMove ChooseMove(GameSession session)
        {
            if (next < script.Length) return script[next++];
            return session.GetValidMoves()[0];
        }
    }

    /// <summary>Geçerli kültürü (ve UI kültürünü) geçici olarak değiştirir, bitince geri yükler.</summary>
    public sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo previous;
        private readonly CultureInfo previousUi;

        public CultureScope(string name) : this(new CultureInfo(name))
        {
        }

        public CultureScope(CultureInfo culture)
        {
            previous = CultureInfo.CurrentCulture;
            previousUi = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }

        /// <summary>
        /// Tr-TR tabanlı ama eksi işareti "~", ondalık ayırıcı "," ve binlik ayırıcı "." olan kültür: kültüre duyarlı bir
        /// sayı yazımı hangi platformda olursa olsun farkı gösterir (gerçek tr-TR'de tamsayı eksi işareti aynıdır).
        /// </summary>
        public static CultureInfo Hostile()
        {
            CultureInfo culture = (CultureInfo)new CultureInfo("tr-TR").Clone();
            culture.NumberFormat.NegativeSign = "~";
            culture.NumberFormat.NumberDecimalSeparator = ",";
            culture.NumberFormat.NumberGroupSeparator = ".";
            return culture;
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }
}
