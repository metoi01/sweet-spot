using System;
using System.Collections.Generic;
using SweetSpot.Core.Pieces;
using SweetSpot.Core.Rng;
using SweetSpot.Core.Session;

namespace SweetSpot.Sim.Bots
{
    /// <summary>
    /// Botun bilgi sınırı (tasarım belgesi §5). Bot hamleyi denerken oturumu klonlar; klonun dolum kaynağı gerçek kuyruk
    /// olsaydı bot gelecekteki dolum taşlarını görüp hile yapardı. Bu sınıf klonu yalnızca oyuncunun da gördüğü bilgiyle kurar:
    /// <see cref="GameSession.GetPreview"/>'in verdiği sıradaki taşlar bilinir, onun ötesindeki her dolum taşı
    /// "bilinmeyen" taştır (eşleşmez). Maske gerçek kuyruğa erişmez; ancak IBot tüm GameSession'ı aldığı için bilgi sınırını tür sistemi değil kod incelemesi ve testler (ikiz kuyruk testi dahil) korur.
    /// Bilinmeyen taş türü, <see cref="RegisterUnknown"/> ile kayda oturum kurulmadan ÖNCE eklenmelidir
    /// (klonlar aynı <see cref="PieceRegistry"/>'yi paylaşır).
    /// </summary>
    public static class MaskedOracle
    {
        public const string UnknownId = "unknown";
        public const string UnknownBehaviorKey = "unknown";
        public const char UnknownGlyph = '?';

        /// <summary>
        /// Bilinmeyen taşı kayda ekler (ColorId -1) ve tür numarasını döner; zaten kayıtlıysa mevcut numarayı döner.
        /// Oturum kurulmadan önce çağrılmalıdır.
        /// </summary>
        public static int RegisterUnknown(PieceRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            int existing;
            if (registry.TryGetById(UnknownId, out existing)) return existing;
            registry.RegisterBehavior(UnknownBehaviorKey, new UnknownPieceBehavior());
            return registry.Register(new PieceDefinition(UnknownId, UnknownGlyph, UnknownBehaviorKey, -1, 1, true, true));
        }

        /// <summary>
        /// Oturumun maskeli klonu: tahta, hedefler ve sayaçlar aynıdır; dolum kaynağı yalnız görünen önizlemeyi bilir.
        /// </summary>
        public static GameSession CloneMasked(GameSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            return session.CloneWithRefill(CreateMask(session));
        }

        /// <summary>Aynı maskeden çok klon üretmek için: önizlemeyi bir kez okur. Dönen kaynak her kullanımda <c>Clone()</c>'lanmalıdır.</summary>
        public static IRefillSource CreateMask(GameSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            int unknown;
            if (!session.Pieces.TryGetById(UnknownId, out unknown))
                throw new InvalidOperationException("bilinmeyen taş kayıtlı değil: oturum kurulmadan önce MaskedOracle.RegisterUnknown çağrılmalı");
            int[][] visible = new int[session.Width][];
            for (int c = 0; c < visible.Length; c++)
            {
                IReadOnlyList<int> preview = session.GetPreview(c);
                visible[c] = new int[preview.Count];
                for (int k = 0; k < preview.Count; k++) visible[c][k] = preview[k];
            }

            return new MaskedRefill(visible, unknown);
        }

        /// <summary>Dolum kaynağı: ilk <c>visible[c].Length</c> taş bilinir, sonrası bilinmeyen taştır.</summary>
        private sealed class MaskedRefill : IRefillSource
        {
            private readonly int[][] visible;
            private readonly int unknown;
            private readonly int[] taken;

            public MaskedRefill(int[][] visible, int unknown)
            {
                this.visible = visible;
                this.unknown = unknown;
                taken = new int[visible.Length];
            }

            private MaskedRefill(MaskedRefill other)
            {
                visible = other.visible;
                unknown = other.unknown;
                taken = (int[])other.taken.Clone();
            }

            // Kuyruk sırası klonun kendi sayacıdır (gerçek sayaç bilinmez); yalnız olay bilgisidir.
            public int Take(int column, out int queueIndex)
            {
                queueIndex = taken[column];
                taken[column] = queueIndex + 1;
                return TypeAt(column, queueIndex);
            }

            public int Taken(int column)
            {
                return taken[column];
            }

            public int Peek(int column, int offset)
            {
                if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset));
                return TypeAt(column, taken[column] + offset);
            }

            public IRefillSource Clone()
            {
                return new MaskedRefill(this);
            }

            private int TypeAt(int column, int index)
            {
                int[] known = visible[column];
                return index < known.Length ? known[index] : unknown;
            }
        }
    }
}
