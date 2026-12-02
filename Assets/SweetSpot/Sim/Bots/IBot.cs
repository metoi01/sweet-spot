using SweetSpot.Core.Rules;
using SweetSpot.Core.Session;

namespace SweetSpot.Sim.Bots
{
    /// <summary>
    /// Simülasyon botu. Sözleşme: yalnızca <see cref="GameSession.GetValidMoves"/> içinden bir hamle seçer;
    /// <see cref="GameSession.MovesLeft"/>'i okumaz (bölünmezlik kuralı, tasarım belgesi §5); oyuncunun görmediğini göremez.
    /// </summary>
    public interface IBot
    {
        /// <summary>CSV'deki <c>bot</c> sütununun değeri (küçük harf, ASCII).</summary>
        string Name { get; }

        /// <summary>Oturum <see cref="SessionState.Playing"/> iken en az bir geçerli hamle vardır; biri seçilir.</summary>
        SwapMove ChooseMove(GameSession session);
    }
}
