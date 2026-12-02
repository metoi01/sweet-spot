using System;
using SweetSpot.Core.Model;

namespace SweetSpot.Core.Boosters
{
    /// <summary>Doğacak booster: yeri ve <c>PieceDefinition.Id</c>'si. Hücre eşleşme grubunun içinde olmalıdır.</summary>
    public readonly struct BoosterSpawn
    {
        public readonly GridPos Cell;
        public readonly string PieceId;

        public BoosterSpawn(GridPos cell, string pieceId)
        {
            if (string.IsNullOrEmpty(pieceId)) throw new ArgumentException("PieceId boş olamaz", nameof(pieceId));
            Cell = cell;
            PieceId = pieceId;
        }
    }

    /// <summary>
    /// Hangi eşleşmenin hangi booster'ı doğurduğunu söyleyen tarif. Yeni booster = yeni tarif + davranış + kayıt;
    /// <c>MatchFinder</c> ve <c>GameSession</c> değişmez.
    /// </summary>
    public interface IBoosterRecipe
    {
        /// <summary>Yüksek önce denenir; eşitlikte kayıt sırası.</summary>
        int Priority { get; }

        /// <summary>
        /// Grup bir booster doğuruyorsa true ve <paramref name="spawn"/>'ı doldurur. Sözleşme: <c>spawn.Cell</c> grubun içinde olmalı
        /// (değilse oturum <see cref="System.InvalidOperationException"/> atar ve faulted olur); <c>spawn.PieceId</c> kayıtlı olmalı.
        /// Doğum hücresinde eşleşmeye katılan bir booster varsa (yok edilmez, etkinleşir) yeni booster doğmaz ve olay üretilmez:
        /// tarif bunu bilmez, oturum doğumu atlar. Yalnız hücre eşleşme sonrası boşsa booster doğar.
        /// </summary>
        bool TryCreate(in MatchGroup group, out BoosterSpawn spawn);
    }
}
