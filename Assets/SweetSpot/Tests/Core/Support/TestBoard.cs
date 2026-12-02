using System;
using System.Collections.Generic;
using System.Text;
using SweetSpot.Core.Model;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Tests.Support
{
    /// <summary>
    /// Metin ızgara fikstürleri: her karakter bir hücre ('.' boş, '#' delik, diğerleri Glyph); boşluklar yok sayılır.
    /// Satırlar '\n' ile ayrılır. Eşleşme/yerçekimi testleri bu biçimle yazılır ve okunur.
    /// </summary>
    public static class TestBoard
    {
        public static Board Parse(string text, PieceRegistry pieces)
        {
            List<string> rows = new List<string>();
            foreach (string raw in text.Split('\n'))
            {
                string row = raw.Replace(" ", string.Empty).Replace("\r", string.Empty).Replace("\t", string.Empty);
                if (row.Length > 0) rows.Add(row);
            }

            if (rows.Count == 0) throw new ArgumentException("boş ızgara");
            int width = rows[0].Length;
            Board board = new Board(width, rows.Count);
            for (int r = 0; r < rows.Count; r++)
            {
                if (rows[r].Length != width) throw new ArgumentException("satır genişlikleri eşit değil: satır " + r);
                for (int c = 0; c < width; c++)
                {
                    char ch = rows[r][c];
                    GridPos pos = new GridPos(r, c);
                    if (ch == '.') board.Set(pos, Piece.Empty);
                    else if (ch == '#') board.Set(pos, Piece.Hole);
                    else
                    {
                        int type;
                        if (!pieces.TryGetByGlyph(ch, out type)) throw new ArgumentException("bilinmeyen harf: " + ch);
                        board.Set(pos, pieces.Create(type));
                    }
                }
            }

            return board;
        }

        public static string ToText(Board board, PieceRegistry pieces)
        {
            return ToText(board.Snapshot(), pieces);
        }

        public static string ToText(BoardSnapshot snapshot, PieceRegistry pieces)
        {
            StringBuilder sb = new StringBuilder();
            for (int r = 0; r < snapshot.Height; r++)
            {
                if (r > 0) sb.Append('\n');
                for (int c = 0; c < snapshot.Width; c++)
                {
                    Piece p = snapshot.Get(r, c);
                    if (p.IsEmpty) sb.Append('.');
                    else if (p.IsHole) sb.Append('#');
                    else sb.Append(pieces.Get(p.Type).Glyph);
                }
            }

            return sb.ToString();
        }

        /// <summary>Çok satırlı beklenen metni (girinti ve boşluklar) karşılaştırma biçimine getirir.</summary>
        public static string Normalize(string text)
        {
            List<string> rows = new List<string>();
            foreach (string raw in text.Split('\n'))
            {
                string row = raw.Replace(" ", string.Empty).Replace("\r", string.Empty).Replace("\t", string.Empty);
                if (row.Length > 0) rows.Add(row);
            }

            return string.Join("\n", rows.ToArray());
        }
    }
}
