namespace SweetSpot.View
{
    /// <summary>
    /// Son girdi klavye miydi: odak halkası yalnız klavye ile gezilirken görünür (fareyle tıklayınca halka çıkmaz).
    /// Tek bir örnek tüm denetimler arasında paylaşılır; statik değildir.
    /// </summary>
    public sealed class InputModality
    {
        public bool Keyboard { get; set; }
    }
}
