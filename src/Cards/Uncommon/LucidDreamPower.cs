using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class LucidDreamPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S008_stream of consciousness.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S008_stream of consciousness.png";

    private readonly HashSet<CardModel> _sleepingDraws = new(ReferenceEqualityComparer.Instance);

    internal void RecordSleepingDraw(CardModel card) => _sleepingDraws.Add(card);

    public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        var player = Owner.Player;
        if (player is null || !ReferenceEquals(card.Owner, player) || Amount <= 0 ||
            CombatManager.Instance.IsOverOrEnding) return;
        if (!_sleepingDraws.Remove(card) && !DreamService.IsAsleep(card)) return;

        // Bonus draws run through the same native draw hook and can trigger this again.
        await CardPileCmd.Draw(choiceContext, Amount, player);
    }
}
