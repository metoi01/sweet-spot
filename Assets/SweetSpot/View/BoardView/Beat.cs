using System;
using System.Collections.Generic;
using SweetSpot.Core.Events;

namespace SweetSpot.View.BoardView
{
    /// <summary>Oynatma adımı türü: olay listesi bu türde "vuruşlara" bölünür.</summary>
    public enum BeatKind
    {
        /// <summary>Geçerli takas: iki taş yer değiştirir.</summary>
        Swap = 0,

        /// <summary>Geçersiz takas: taşlar birbirine doğru itilir, yay geri getirir; hamle harcanmaz.</summary>
        Reject = 1,

        /// <summary>Eşleşme, hasar, doğan booster, etkinleşme, hedef ilerlemesi (bir kaskad adımının "yok olma" evresi).</summary>
        Clear = 2,

        /// <summary>Yerçekimi düşüşü ve sütun dolumu (aynı kaskad adımının "düşme" evresi).</summary>
        Drop = 3,

        /// <summary>Hamle kalmadığı için tahta karıştırıldı.</summary>
        Shuffle = 4,

        /// <summary>Kabul edilen telafi/devamla eklenen hamleler.</summary>
        Granted = 5,

        /// <summary>Telafi ya da ücretli devam teklifi sunuldu.</summary>
        Offer = 6,

        /// <summary>Oturum bitti (kazanıldı ya da kaybedildi).</summary>
        Ended = 7,

        /// <summary>Seviye girişi: sütunlar sırayla dolar (olay değil; denetleyici ekler, planlayıcı üretmez).</summary>
        Entrance = 8
    }

    /// <summary>
    /// Bir hamlenin olay listesinden çıkan, bir arada oynatılan olay grubu. Saf veri.
    /// </summary>
    public sealed class Beat
    {
        public Beat(BeatKind kind, int cascadeStep, IReadOnlyList<BoardEvent> events)
        {
            Kind = kind;
            CascadeStep = cascadeStep;
            Events = events ?? throw new ArgumentNullException(nameof(events));
        }

        public BeatKind Kind { get; }

        public int CascadeStep { get; }

        public IReadOnlyList<BoardEvent> Events { get; }

        /// <summary>Takas ve ek hamle vuruşlarında sayaçta gösterilecek kalan hamle (yoksa -1). Oturumdan denetleyici yazar.</summary>
        public int MovesLeft { get; set; } = -1;

        /// <summary>Sonuç vuruşları (teklif, ek hamle, bitiş) tahta tamamen yerleşmeden başlamaz.</summary>
        public bool WaitsForSettle => Kind == BeatKind.Granted || Kind == BeatKind.Offer || Kind == BeatKind.Ended;

        /// <summary>Tahtayı oynatan vuruş mu (sonuç vuruşu değil).</summary>
        public bool IsBoardBeat => !WaitsForSettle;

        /// <summary>
        /// Sonraki vuruşun başlaması için bu vuruşun hareketinin varması gereken oran (0..1). Süre DEĞİL, durum kapısıdır:
        /// yaylar hedeflerine yolun bu kadarını gelince bir sonraki vuruş başlar.
        /// Swap 0,9: takas oturmadan eşleşme vurgulanmaz. Clear 0,6: boşluk açılırken taşlar düşmeye başlar (küçülen taşın altına).
        /// Drop 0,95: kaskadın yeni eşleşmesi taşlar yerine inmeden açılmaz. Reject/Shuffle 0,9.
        /// </summary>
        public float ReleaseFraction
        {
            get
            {
                switch (Kind)
                {
                    case BeatKind.Clear: return 0.6f;
                    case BeatKind.Drop:
                    case BeatKind.Entrance:
                        return 0.95f;
                    default: return 0.9f;
                }
            }
        }
    }
}
