using System;
using System.Globalization;

namespace SweetSpot.Cohort.Tests
{
    /// <summary>Geçerli kültürü (ve UI kültürünü) geçici olarak değiştirir, bitince geri yükler.</summary>
    internal sealed class CultureScope : IDisposable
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
