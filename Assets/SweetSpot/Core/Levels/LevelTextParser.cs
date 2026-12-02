using System;
using System.Collections.Generic;
using System.Globalization;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Pieces;

namespace SweetSpot.Core.Levels
{
    /// <summary>
    /// Düz metin seviye biçimini (<c>.level.txt</c>) okur. Alanlar: id, tier, moves, continue, colors, preview, goal (tekrarlanabilir), grid.
    /// <c>grid:</c> satırından sonraki her boş olmayan satır bir ızgara satırıdır; hücreler boşlukla ayrılmış tek karakterdir:
    /// '.' rastgele renk, '#' delik, diğer her harf <see cref="PieceRegistry"/>'deki tanımın <c>Glyph</c> alanından çözülür.
    /// Sabit renk harfinin rengi seviyenin <c>colors</c> sayısı içinde olmalıdır (ör. <c>colors: 4</c> ile 'P' hata verir).
    /// <c>grid:</c> son alandır: ondan sonra anahtar satırı (ör. <c>goal:</c>) yazılamaz.
    /// <c>grid:</c>'den önce '#' satır sonuna kadar yorumdur. Anahtarlar büyük-küçük harf duyarsızdır (invariant küçültme),
    /// harf eşleştirmesi ve taş adları ordinaldir; sonuç kültüre (örn. tr-TR) bağlı değildir.
    /// Her hata satır numaralı <see cref="LevelParseException"/> verir.
    /// </summary>
    public static class LevelTextParser
    {
        public const int DefaultContinueMoves = 5;

        private sealed class GoalDraft
        {
            public int Line;
            public bool Collect;
            public int Key;
            public int Target;
        }

        public static LevelDefinition Parse(string text, PieceRegistry pieces)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (pieces == null) throw new ArgumentNullException(nameof(pieces));

            string[] lines = text.Split('\n');
            string id = null;
            LevelTier tier = LevelTier.Normal;
            int moves = 0;
            int continueMoves = DefaultContinueMoves;
            int colors = 0;
            int preview = LevelDefinition.DefaultPreview;
            int idLine = 0, tierLine = 0, movesLine = 0, continueLine = 0, colorsLine = 0, previewLine = 0, gridLine = 0;
            List<GoalDraft> goals = new List<GoalDraft>();
            List<int> cells = new List<int>();
            int width = 0;
            int height = 0;
            bool inGrid = false;

            for (int i = 0; i < lines.Length; i++)
            {
                int lineNo = i + 1;
                string raw = lines[i].TrimEnd('\r');
                if (i == 0 && raw.Length > 0 && raw[0] == '﻿') raw = raw.Substring(1);

                if (inGrid)
                {
                    string row = raw.Trim();
                    if (row.Length == 0) continue;
                    ParseGridRow(row, lineNo, pieces, cells, ref width, colorsLine != 0 ? colors : int.MaxValue);
                    height++;
                    continue;
                }

                int comment = raw.IndexOf('#');
                string line = (comment >= 0 ? raw.Substring(0, comment) : raw).Trim();
                if (line.Length == 0) continue;

                int colon = line.IndexOf(':');
                if (colon < 0) throw new LevelParseException(lineNo, "'anahtar: değer' biçimi bekleniyordu");
                string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                string value = line.Substring(colon + 1).Trim();

                switch (key)
                {
                    case "id":
                        RejectDuplicate(idLine, key, lineNo);
                        if (value.Length == 0) throw new LevelParseException(lineNo, "'id' boş olamaz");
                        id = value;
                        idLine = lineNo;
                        break;
                    case "tier":
                        RejectDuplicate(tierLine, key, lineNo);
                        tier = ParseTier(value, lineNo);
                        tierLine = lineNo;
                        break;
                    case "moves":
                        RejectDuplicate(movesLine, key, lineNo);
                        moves = ParseInt(value, lineNo, key, 1);
                        movesLine = lineNo;
                        break;
                    case "continue":
                        RejectDuplicate(continueLine, key, lineNo);
                        continueMoves = ParseInt(value, lineNo, key, 0);
                        continueLine = lineNo;
                        break;
                    case "colors":
                        RejectDuplicate(colorsLine, key, lineNo);
                        colors = ParseInt(value, lineNo, key, LevelDefinition.MinColors);
                        if (colors > pieces.ColorCount)
                            throw new LevelParseException(lineNo, "'colors' en çok " + pieces.ColorCount.ToString(CultureInfo.InvariantCulture) + " olabilir (kayıtlı renk sayısı)");
                        colorsLine = lineNo;
                        break;
                    case "preview":
                        RejectDuplicate(previewLine, key, lineNo);
                        preview = ParseInt(value, lineNo, key, 0);
                        if (preview > LevelDefinition.MaxPreview)
                            throw new LevelParseException(lineNo, "'preview' en çok " + LevelDefinition.MaxPreview.ToString(CultureInfo.InvariantCulture) + " olabilir");
                        previewLine = lineNo;
                        break;
                    case "goal":
                        goals.Add(ParseGoal(value, lineNo, pieces));
                        break;
                    case "grid":
                        if (value.Length != 0) throw new LevelParseException(lineNo, "'grid:' satırında değer olmamalı");
                        gridLine = lineNo;
                        inGrid = true;
                        break;
                    default:
                        throw new LevelParseException(lineNo, "bilinmeyen alan: '" + key + "'");
                }
            }

            int endLine = lines.Length;
            if (idLine == 0) throw new LevelParseException(endLine, "zorunlu alan eksik: id");
            if (movesLine == 0) throw new LevelParseException(endLine, "zorunlu alan eksik: moves");
            if (colorsLine == 0) throw new LevelParseException(endLine, "zorunlu alan eksik: colors");
            if (goals.Count == 0) throw new LevelParseException(endLine, "zorunlu alan eksik: goal");
            if (gridLine == 0) throw new LevelParseException(endLine, "zorunlu alan eksik: grid");
            if (height == 0) throw new LevelParseException(gridLine, "ızgara satırı yok");

            List<IGoal> built = new List<IGoal>();
            for (int g = 0; g < goals.Count; g++)
            {
                GoalDraft draft = goals[g];
                if (draft.Collect)
                {
                    if (draft.Key >= colors)
                        throw new LevelParseException(draft.Line, "hedef, oyunda olmayan bir rengi topluyor (colors: " + colors.ToString(CultureInfo.InvariantCulture) + ")");
                    built.Add(new CollectColorGoal(draft.Key, draft.Target));
                }
                else
                {
                    built.Add(new ClearBlockerGoal(draft.Key, draft.Target));
                }
            }

            return new LevelDefinition(id, tier, moves, continueMoves, colors, preview, width, height, cells, built);
        }

        private static void RejectDuplicate(int firstLine, string key, int lineNo)
        {
            if (firstLine != 0)
                throw new LevelParseException(lineNo, "'" + key + "' ikinci kez verildi (ilk: satır " + firstLine.ToString(CultureInfo.InvariantCulture) + ")");
        }

        private static int ParseInt(string value, int lineNo, string field, int min)
        {
            int parsed;
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out parsed))
                throw new LevelParseException(lineNo, "'" + field + "' işaretsiz tamsayı olmalı: '" + value + "'");
            if (parsed < min)
                throw new LevelParseException(lineNo, "'" + field + "' en az " + min.ToString(CultureInfo.InvariantCulture) + " olmalı");
            return parsed;
        }

        private static LevelTier ParseTier(string value, int lineNo)
        {
            string v = value.ToLowerInvariant();
            if (string.Equals(v, "easy", StringComparison.Ordinal)) return LevelTier.Easy;
            if (string.Equals(v, "normal", StringComparison.Ordinal)) return LevelTier.Normal;
            if (string.Equals(v, "hard", StringComparison.Ordinal)) return LevelTier.Hard;
            throw new LevelParseException(lineNo, "'tier' easy, normal ya da hard olmalı: '" + value + "'");
        }

        private static GoalDraft ParseGoal(string value, int lineNo, PieceRegistry pieces)
        {
            string[] tokens = value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length != 3)
                throw new LevelParseException(lineNo, "hedef biçimi 'collect <renk> <sayı>' ya da 'clear <engel> <sayı>'");
            string verb = tokens[0].ToLowerInvariant();
            bool collect;
            if (string.Equals(verb, "collect", StringComparison.Ordinal)) collect = true;
            else if (string.Equals(verb, "clear", StringComparison.Ordinal)) collect = false;
            else throw new LevelParseException(lineNo, "bilinmeyen hedef türü: '" + tokens[0] + "' (collect ya da clear)");

            int type;
            if (!pieces.TryGetById(tokens[1], out type))
                throw new LevelParseException(lineNo, "bilinmeyen taş adı: '" + tokens[1] + "'");
            PieceDefinition def = pieces.Get(type);
            if (collect && !def.IsColor)
                throw new LevelParseException(lineNo, "'collect' renkli taş ister: '" + tokens[1] + "'");
            if (!collect && def.IsColor)
                throw new LevelParseException(lineNo, "'clear' engel ister, renkli taş değil: '" + tokens[1] + "'");

            int target = ParseInt(tokens[2], lineNo, "hedef miktarı", 1);
            return new GoalDraft { Line = lineNo, Collect = collect, Key = collect ? def.ColorId : type, Target = target };
        }

        // colorLimit: seviyenin colors sayısı; colors alanı hiç verilmediyse int.MaxValue (eksik alan hatası sonda bildirilir).
        private static void ParseGridRow(string row, int lineNo, PieceRegistry pieces, List<int> cells, ref int width, int colorLimit)
        {
            string[] tokens = row.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens[0].Length > 1 && tokens[0].IndexOf(':') >= 0)
                throw new LevelParseException(lineNo, "'grid:' bloğu son alan olmalı; '" + tokens[0] + "' gibi alan satırları grid'den önce yazılmalı");
            if (width == 0) width = tokens.Length;
            else if (tokens.Length != width)
                throw new LevelParseException(lineNo, "satır genişliği " + tokens.Length.ToString(CultureInfo.InvariantCulture)
                    + ", beklenen " + width.ToString(CultureInfo.InvariantCulture));

            for (int i = 0; i < tokens.Length; i++)
            {
                if (tokens[i].Length != 1)
                    throw new LevelParseException(lineNo, "hücre tek karakter olmalı: '" + tokens[i] + "'");
                char ch = tokens[i][0];
                if (ch == PieceRegistry.RandomGlyph)
                {
                    cells.Add(LevelDefinition.RandomCell);
                }
                else if (ch == PieceRegistry.HoleGlyph)
                {
                    cells.Add(LevelDefinition.HoleCell);
                }
                else
                {
                    int type;
                    if (!pieces.TryGetByGlyph(ch, out type))
                        throw new LevelParseException(lineNo, "bilinmeyen harf '" + ch + "'");
                    PieceDefinition def = pieces.Get(type);
                    if (def.IsColor && def.ColorId >= colorLimit)
                        throw new LevelParseException(lineNo, "'" + ch + "' rengi oyunda yok: sabit renk harfi 'colors' sayısı içinde olmalı (colors: "
                            + colorLimit.ToString(CultureInfo.InvariantCulture) + ")");
                    cells.Add(type);
                }
            }
        }
    }
}
