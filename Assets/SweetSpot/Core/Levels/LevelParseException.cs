using System;
using System.Globalization;

namespace SweetSpot.Core.Levels
{
    /// <summary>Seviye metni hatası. Mesaj "satır N: ..." ile başlar; N, hatanın 1 tabanlı satır numarasıdır.</summary>
    public sealed class LevelParseException : Exception
    {
        public LevelParseException(int line, string message)
            : base("satır " + line.ToString(CultureInfo.InvariantCulture) + ": " + message)
        {
            Line = line;
        }

        /// <summary>Hatanın satır numarası (1'den başlar).</summary>
        public int Line { get; }
    }
}
