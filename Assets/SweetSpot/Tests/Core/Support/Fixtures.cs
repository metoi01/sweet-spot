using System;
using System.Collections.Generic;
using SweetSpot.Core.Boosters;
using SweetSpot.Core.Events;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rescue;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;

namespace SweetSpot.Core.Tests.Support
{
    /// <summary>Test yardımcıları: varsayılan taşlar, seviye metninden oturum, rastgele ama tohumlu oyuncu.</summary>
    public static class Fixtures
    {
        public static int TypeOf(PieceRegistry pieces, char glyph)
        {
            int type;
            if (!pieces.TryGetByGlyph(glyph, out type)) throw new ArgumentException("bilinmeyen harf: " + glyph);
            return type;
        }

        /// <summary>Örnek seviye metni: başlık satırları + ızgara (satırlar boşluksuz yazılabilir, hücreler arasına boşluk konur).</summary>
        public static string LevelText(string id, int moves, int continueMoves, int colors, string goals, string grid, int? preview = null)
        {
            string text = "id: " + id + "\nmoves: " + moves + "\ncontinue: " + continueMoves + "\ncolors: " + colors + "\n";
            if (preview.HasValue) text += "preview: " + preview.Value + "\n";
            foreach (string goal in goals.Split(';')) text += "goal: " + goal.Trim() + "\n";
            text += "grid:\n";
            foreach (string raw in grid.Split('\n'))
            {
                string row = raw.Trim();
                if (row.Length == 0) continue;
                text += SpaceOut(row) + "\n";
            }

            return text;
        }

        private static string SpaceOut(string row)
        {
            string noSpaces = row.Replace(" ", string.Empty);
            string[] cells = new string[noSpaces.Length];
            for (int i = 0; i < noSpaces.Length; i++) cells[i] = noSpaces[i].ToString();
            return string.Join(" ", cells);
        }

        /// <summary>
        /// Eşleşme çıkarmayan dolum: çift sütunlar [mor, sarı], tek sütunlar [sarı, mor] döngüsü verir.
        /// Fikstür tahtalarında yalnız R/G/U kullanılırsa dolum hiçbir zaman renk hedefine katkı vermez.
        /// </summary>
        public static ScriptedRefill InertRefill(PieceRegistry pieces, int width)
        {
            int purple = TypeOf(pieces, 'P');
            int yellow = TypeOf(pieces, 'Y');
            int[][] columns = new int[width][];
            for (int c = 0; c < width; c++) columns[c] = c % 2 == 0 ? new[] { purple, yellow } : new[] { yellow, purple };
            return new ScriptedRefill(columns);
        }

        /// <summary>
        /// Sütun başına sabit tür: çift sütunlar hep mor, tek sütunlar hep sarı. Yan yana iki sütun asla aynı olmadığından satırda
        /// eşleşme çıkmaz; bir adımda bir sütundan en çok iki taş gelen fikstürlerde dikeyde de çıkmaz.
        /// </summary>
        public static ScriptedRefill ColumnRefill(PieceRegistry pieces, int width)
        {
            int purple = TypeOf(pieces, 'P');
            int yellow = TypeOf(pieces, 'Y');
            int[][] columns = new int[width][];
            for (int c = 0; c < width; c++) columns[c] = new[] { c % 2 == 0 ? purple : yellow };
            return new ScriptedRefill(columns);
        }

        public static LevelDefinition Level(PieceRegistry pieces, string text)
        {
            return LevelTextParser.Parse(text, pieces);
        }

        public static GameSession NewSession(PieceRegistry pieces, LevelDefinition level, long seed, IRescuePolicy policy = null,
            IRefillSource refill = null, AttemptHistory? history = null, IPlayerSignals signals = null, BoosterRecipeRegistry recipes = null)
        {
            return new GameSession(level, seed, pieces, recipes ?? DefaultPieces.CreateRecipes(), policy ?? new NoRescuePolicy(),
                signals ?? new LossStreakSignals(), history ?? AttemptHistory.First, refill);
        }

        /// <summary>
        /// Tohumlu rastgele oyuncu: her adımda geçerli hamleler arasından seçer (Bot akışı), teklifleri verilen kurala göre yanıtlar.
        /// Oturum Playing değilse ve bekleyen teklif yoksa durur. Tüm olayları sırayla döner.
        /// </summary>
        public static List<BoardEvent> Play(GameSession session, long playerSeed, int maxMoves, bool acceptRescue, bool acceptContinue)
        {
            List<BoardEvent> all = new List<BoardEvent>();
            int moves = 0;
            ulong counter = 0;
            while (moves < maxMoves)
            {
                if (session.State == SessionState.Won || session.State == SessionState.Lost) break;
                if (session.State == SessionState.OutOfMoves)
                {
                    MoveResult response = session.PendingRescue.HasValue
                        ? session.RespondToRescue(acceptRescue)
                        : session.RespondToContinue(acceptContinue);
                    all.AddRange(response.Events);
                    continue;
                }

                IReadOnlyList<SwapMove> valid = session.GetValidMoves();
                if (valid.Count == 0) break;
                int pick = CounterRng.Range(CounterRng.Hash(playerSeed, RngStream.Bot, counter++, 0), valid.Count);
                MoveResult result = session.TrySwap(valid[pick].A, valid[pick].B);
                all.AddRange(result.Events);
                moves++;
            }

            return all;
        }
    }
}
