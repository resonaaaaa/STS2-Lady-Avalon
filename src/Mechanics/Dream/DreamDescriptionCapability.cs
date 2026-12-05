using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models.Capabilities;

namespace LadyAvalon.Mechanics.Dream;

[RegisterModelCapability]
[RegisterDefaultModelCapability(typeof(CardModel))]
public sealed class DreamDescriptionCapability : ModelCapability, ICardDescriptionContributor
{
    public IEnumerable<CardDescriptionFragment> GetDescriptionFragments(CardDescriptionContext context)
    {
        var card = context.Card;
        if (!DreamService.TryGetState(card, out var state) || state is null)
            yield break;

        var status = new LocString("cards", state.RemainingLayers > 0
            ? "LADY_AVALON_DREAM_STATUS_ASLEEP"
            : "LADY_AVALON_DREAM_STATUS_AWAKENED");
        if (state.RemainingLayers > 0)
            status.Add("Layers", state.RemainingLayers);
        yield return new CardDescriptionFragment(status, CardDescriptionFragmentPlacement.BeforeBase, 0);

        var amount = card.Type == CardType.Attack
            ? state.PendingDamageBonus
            : state.PendingBlockBonus;
        var key = card.Type == CardType.Attack
            ? "LADY_AVALON_DREAM_BONUS_DAMAGE"
            : "LADY_AVALON_DREAM_BONUS_BLOCK";
        var bonus = new LocString("cards", key);
        bonus.Add("Amount", (decimal)amount);
        yield return new CardDescriptionFragment(bonus, CardDescriptionFragmentPlacement.AfterBase, 0);
    }
}
