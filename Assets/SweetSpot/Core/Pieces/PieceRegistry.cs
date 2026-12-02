using System;
using System.Collections.Generic;
using SweetSpot.Core.Model;

namespace SweetSpot.Core.Pieces
{
    /// <summary>
    /// Taş tanımları ve davranışları kaydı. Statik değildir: <c>GameSession</c>'a kurucuyla verilir,
    /// böylece her test ya da deney kendi taşlarını kaydedebilir. Tür numarası = kayıt sırası (0'dan).
    /// Sözlükler yalnız aramada kullanılır; sıra bağımlı mantık listelerdedir.
    /// </summary>
    public sealed class PieceRegistry
    {
        public const char RandomGlyph = '.';
        public const char HoleGlyph = '#';

        private readonly Dictionary<string, IPieceBehavior> behaviorsByKey = new Dictionary<string, IPieceBehavior>(StringComparer.Ordinal);
        private readonly List<PieceDefinition> definitions = new List<PieceDefinition>();
        private readonly List<IPieceBehavior> behaviorsByType = new List<IPieceBehavior>();
        private readonly Dictionary<char, int> typeByGlyph = new Dictionary<char, int>();
        private readonly Dictionary<string, int> typeById = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<int> colorTypes = new List<int>();

        /// <summary>Davranış anahtarını kaydeder. Aynı anahtar ikinci kez kaydedilemez.</summary>
        public void RegisterBehavior(string key, IPieceBehavior behavior)
        {
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("davranış anahtarı boş olamaz", nameof(key));
            if (behavior == null) throw new ArgumentNullException(nameof(behavior));
            if (behaviorsByKey.ContainsKey(key)) throw new ArgumentException("davranış anahtarı zaten kayıtlı: " + key, nameof(key));
            behaviorsByKey.Add(key, behavior);
        }

        /// <summary>
        /// Tanımı kaydeder ve tür numarasını döner. Davranış anahtarı önceden kayıtlı olmalı; Id ve Glyph tekil olmalı;
        /// '.' ve '#' ile boşluk karakteri Glyph olamaz; renkler 0'dan başlayarak bitişik sırayla verilmelidir.
        /// Her ihlal kayıt anında <see cref="ArgumentException"/> verir.
        /// </summary>
        public int Register(PieceDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (definition.Glyph == RandomGlyph || definition.Glyph == HoleGlyph || char.IsWhiteSpace(definition.Glyph))
                throw new ArgumentException("Glyph ayrılmış bir karakter: '" + definition.Glyph + "'", nameof(definition));
            if (!behaviorsByKey.ContainsKey(definition.BehaviorKey))
                throw new ArgumentException("davranış kayıtlı değil: " + definition.BehaviorKey, nameof(definition));
            if (typeById.ContainsKey(definition.Id))
                throw new ArgumentException("Id zaten kayıtlı: " + definition.Id, nameof(definition));
            if (typeByGlyph.ContainsKey(definition.Glyph))
                throw new ArgumentException("Glyph zaten kayıtlı: '" + definition.Glyph + "'", nameof(definition));
            if (definition.IsColor && definition.ColorId != colorTypes.Count)
                throw new ArgumentException("renk kimlikleri 0'dan başlayarak bitişik sırayla verilmeli; beklenen " + colorTypes.Count, nameof(definition));

            int type = definitions.Count;
            definitions.Add(definition);
            behaviorsByType.Add(behaviorsByKey[definition.BehaviorKey]);
            typeByGlyph.Add(definition.Glyph, type);
            typeById.Add(definition.Id, type);
            if (definition.IsColor) colorTypes.Add(type);
            return type;
        }

        public int Count => definitions.Count;

        /// <summary>Kayıtlı renk sayısı.</summary>
        public int ColorCount => colorTypes.Count;

        public PieceDefinition Get(int type)
        {
            if (type < 0 || type >= definitions.Count) throw new ArgumentOutOfRangeException(nameof(type));
            return definitions[type];
        }

        public IPieceBehavior BehaviorOf(int type)
        {
            if (type < 0 || type >= definitions.Count) throw new ArgumentOutOfRangeException(nameof(type));
            return behaviorsByType[type];
        }

        /// <summary>Renk kimliğine karşılık gelen taş türü.</summary>
        public int TypeOfColor(int colorId)
        {
            if (colorId < 0 || colorId >= colorTypes.Count) throw new ArgumentOutOfRangeException(nameof(colorId));
            return colorTypes[colorId];
        }

        public bool TryGetByGlyph(char glyph, out int type)
        {
            return typeByGlyph.TryGetValue(glyph, out type);
        }

        public bool TryGetById(string id, out int type)
        {
            if (id == null)
            {
                type = -1;
                return false;
            }

            return typeById.TryGetValue(id, out type);
        }

        /// <summary>Yeni taş örneği: tür, başlangıç canıyla.</summary>
        public Piece Create(int type)
        {
            return new Piece(type, Get(type).MaxHp);
        }
    }
}
