using System;
using System.Globalization;

namespace SweetSpot.Core.Tests.Support
{
    /// <summary>Geçerli kültürü (ve UI kültürünü) geçici olarak değiştirir, bitince geri yükler.</summary>
    public sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo previous;
        private readonly CultureInfo previousUi;

        public CultureScope(string name)
        {
            previous = CultureInfo.CurrentCulture;
            previousUi = CultureInfo.CurrentUICulture;
            CultureInfo culture = new CultureInfo(name);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }
}
