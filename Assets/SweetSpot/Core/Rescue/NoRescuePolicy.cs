namespace SweetSpot.Core.Rescue
{
    /// <summary>Kontrol grubu: her zaman <see cref="RescueOffer.Decline"/>; yalnız ücretli devam kalır.</summary>
    public sealed class NoRescuePolicy : IRescuePolicy
    {
        public string Name => "None";

        public RescueOffer Decide(in RescueContext context)
        {
            return RescueOffer.Decline("telafi politikası kapalı");
        }
    }
}
