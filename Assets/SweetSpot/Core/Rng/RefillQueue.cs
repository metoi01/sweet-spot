using System;
using System.Collections.Generic;

namespace SweetSpot.Core.Rng
{
    /// <summary>
    /// Dolum taşı kaynağı. Değerler taş türü (PieceRegistry sırası) olarak döner.
    /// Sözleşme: sütun c'nin k'ıncı taşı yalnız (tohum, c, k)'ya bağlıdır.
    /// </summary>
    public interface IRefillSource
    {
        /// <summary>Sütunun sıradaki taşını verir ve sayacı ilerletir. queueIndex = taşın sütundaki sırası (0'dan).</summary>
        int Take(int column, out int queueIndex);

        /// <summary>Sütundan şimdiye dek alınan taş sayısı.</summary>
        int Taken(int column);

        /// <summary>
        /// Açık Dolum: sütunun sıradaki taşlarından offset'incisi (0 = hemen sıradaki); sayacı ilerletmez.
        /// Dönen değer, o taş alındığında <see cref="Take"/>'in vereceği değerle aynıdır.
        /// </summary>
        int Peek(int column, int offset);

        IRefillSource Clone();
    }

    /// <summary>
    /// Sütun başına sayaçlı dolum kuyruğu: k'ıncı taş = renk[Hash(tohum, Refill, sütun, k) mod renkSayısı].
    /// Oyuncunun hamlesi sırayı belirlemez; yalnız kaç taşın tüketildiğini belirler.
    /// </summary>
    public sealed class RefillQueue : IRefillSource
    {
        private readonly long seed;
        private readonly int[] colorTypes;
        private readonly int[] taken;

        /// <param name="seed">Oturum tohumu.</param>
        /// <param name="colorTypes">Oyundaki renklerin taş türleri; renk i = colorTypes[i].</param>
        /// <param name="columns">Sütun sayısı.</param>
        public RefillQueue(long seed, IReadOnlyList<int> colorTypes, int columns)
        {
            if (colorTypes == null) throw new ArgumentNullException(nameof(colorTypes));
            if (colorTypes.Count < 1) throw new ArgumentException("en az bir renk gerekir", nameof(colorTypes));
            if (columns < 1) throw new ArgumentOutOfRangeException(nameof(columns));
            this.seed = seed;
            this.colorTypes = new int[colorTypes.Count];
            for (int i = 0; i < colorTypes.Count; i++) this.colorTypes[i] = colorTypes[i];
            taken = new int[columns];
        }

        private RefillQueue(RefillQueue other)
        {
            seed = other.seed;
            colorTypes = other.colorTypes;
            taken = (int[])other.taken.Clone();
        }

        public int Columns => taken.Length;

        public int Take(int column, out int queueIndex)
        {
            CheckColumn(column);
            queueIndex = taken[column];
            taken[column] = queueIndex + 1;
            return TypeAt(column, queueIndex);
        }

        public int Taken(int column)
        {
            CheckColumn(column);
            return taken[column];
        }

        public int Peek(int column, int offset)
        {
            CheckColumn(column);
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset));
            return TypeAt(column, taken[column] + offset);
        }

        /// <summary>Sütunun k'ıncı dolum taşı; tüketim durumundan bağımsız saf işlev.</summary>
        public int TypeAt(int column, int index)
        {
            CheckColumn(column);
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            ulong h = CounterRng.Hash(seed, RngStream.Refill, (ulong)column, (ulong)index);
            return colorTypes[CounterRng.Range(h, colorTypes.Length)];
        }

        public IRefillSource Clone()
        {
            return new RefillQueue(this);
        }

        private void CheckColumn(int column)
        {
            if (column < 0 || column >= taken.Length) throw new ArgumentOutOfRangeException(nameof(column));
        }
    }
}
