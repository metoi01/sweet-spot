using System;
using System.Collections.Generic;
using SweetSpot.Core.Levels;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Rules;

namespace SweetSpot.Core.Session
{
    /// <summary>
    /// Başlangıç tahtası: seviyenin sabit hücreleri korunur, rastgele hücreler <see cref="RngStream.Initial"/> akışından
    /// renkle doldurulur; sonuç hazır eşleşmesizdir ve en az bir geçerli hamle içerir. Saf işlev (tohum + seviye).
    /// </summary>
    internal static class InitialBoardBuilder
    {
        private const int MaxInitialAttempts = 1000;

        public static Board Build(LevelDefinition level, long seed, PieceRegistry pieces)
        {
            int w = level.Width;
            int h = level.Height;
            bool hasRandom = false;
            for (int r = 0; r < h && !hasRandom; r++)
            {
                for (int c = 0; c < w; c++)
                {
                    if (level.GetCell(r, c) == LevelDefinition.RandomCell)
                    {
                        hasRandom = true;
                        break;
                    }
                }
            }

            int attempts = hasRandom ? MaxInitialAttempts : 1;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                Board candidate = new Board(w, h);
                for (int r = 0; r < h; r++)
                {
                    for (int c = 0; c < w; c++)
                    {
                        int cell = level.GetCell(r, c);
                        GridPos pos = new GridPos(r, c);
                        if (cell == LevelDefinition.HoleCell) candidate.Set(pos, Piece.Hole);
                        else if (cell == LevelDefinition.RandomCell) candidate.Set(pos, pieces.Create(RandomColorType(level, seed, pieces, candidate, pos, attempt)));
                        else candidate.Set(pos, pieces.Create(cell));
                    }
                }

                if (MatchFinder.Find(candidate, pieces).Count == 0 && MoveValidator.HasValidMove(candidate, pieces)) return candidate;
            }

            throw new InvalidOperationException("başlangıç tahtası kurulamadı: hazır eşleşmesiz ve geçerli hamleli bir yerleşim bulunamadı (seviye " + level.Id + ")");
        }

        // Başlangıç akışından renk seçer; soldaki ve üstteki iki taşla üçlü oluşturacak rengi dışlar.
        private static int RandomColorType(LevelDefinition level, long seed, PieceRegistry pieces, Board candidate, GridPos pos, int attempt)
        {
            int forbiddenA = RunColor(pieces, candidate, pos, 0, -1);
            int forbiddenB = RunColor(pieces, candidate, pos, -1, 0);
            List<int> allowed = new List<int>(level.Colors);
            for (int color = 0; color < level.Colors; color++)
            {
                if (color != forbiddenA && color != forbiddenB) allowed.Add(color);
            }

            ulong hash = CounterRng.Hash(seed, RngStream.Initial, (ulong)attempt, (ulong)candidate.IndexOf(pos));
            return pieces.TypeOfColor(allowed[CounterRng.Range(hash, allowed.Count)]);
        }

        // (dRow, dCol) yönündeki iki hücre aynı renkteyse o rengi, değilse -1 döner.
        private static int RunColor(PieceRegistry pieces, Board candidate, GridPos pos, int dRow, int dCol)
        {
            int first = MatchFinder.MatchColorAt(candidate, pieces, pos.Offset(dRow, dCol));
            if (first < 0) return -1;
            int second = MatchFinder.MatchColorAt(candidate, pieces, pos.Offset(2 * dRow, 2 * dCol));
            return second == first ? first : -1;
        }
    }
}
