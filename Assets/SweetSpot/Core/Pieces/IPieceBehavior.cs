using SweetSpot.Core.Model;

namespace SweetSpot.Core.Pieces
{
    /// <summary>Bir isabetin taşa etkisi.</summary>
    public enum HitResult
    {
        /// <summary>Taş etkilenmedi.</summary>
        None = 0,

        /// <summary>Taş hasar aldı ama tahtada kaldı (ref ile güncellenen can).</summary>
        Damaged = 1,

        /// <summary>Taş yok oldu.</summary>
        Destroyed = 2
    }

    /// <summary>
    /// Taş davranışı (strateji). Durum tutmaz; paylaşılır. Taslağa göre değişiklik:
    /// <see cref="IsBooster"/> eklendi (takasta/vurulunca etkinleşen taşları ayırt etmek için).
    /// </summary>
    public interface IPieceBehavior
    {
        /// <summary>Eşleşmeye katılabilir mi (renk eşleşmesinde sayılır mı).</summary>
        bool CanMatch(in Piece piece);

        /// <summary>
        /// Booster mı: takaslanınca ya da başka bir booster ona vurunca <see cref="OnActivated"/> çağrılır
        /// ve taş etkinleşirken tüketilir. Booster'a vuran isabet <see cref="OnDirectHit"/> yerine zincirleme etkinleşme olur.
        /// </summary>
        bool IsBooster { get; }

        /// <summary>Yanındaki bir eşleşme sonucu (engel hasarı).</summary>
        HitResult OnAdjacentMatch(ref Piece piece);

        /// <summary>Booster etkisiyle doğrudan vuruldu.</summary>
        HitResult OnDirectHit(ref Piece piece);

        /// <summary>Booster etkinleşti; etki alanındaki hücreleri <see cref="IBoardOps.MarkHit"/> ile işaretler.</summary>
        void OnActivated(IBoardOps ops, GridPos at);
    }

    /// <summary>Booster etkisinin tahtayı okuma ve hücre işaretleme yüzeyi.</summary>
    public interface IBoardOps
    {
        Piece Get(GridPos p);

        bool InBounds(GridPos p);

        void MarkHit(GridPos p);

        int Width { get; }

        int Height { get; }
    }
}
