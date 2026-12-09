using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Ancient;

[RegisterCard(typeof(LadyAvalonRelicCardPool))]
[RegisterDustyTomeCard(typeof(LadyAvalonCharacter))]
public sealed class Daydreamer : ModCardTemplate
{
    public const string DesignId = "ANCIENT-02";
    public Daydreamer() : base(1, CardType.Power, CardRarity.Ancient, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/ANCIENT-02_Daydreamer.tres";
    public override bool CanBeGeneratedInCombat => false;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DaydreamerPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        if (Owner.PlayerCombatState is not { } combat) return;
        foreach (var card in combat.AllCards.Where(DreamService.IsAsleep))
            card.InvokeEnergyCostChanged();
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

[RegisterPower]
public sealed class DaydreamerPower : ModPowerTemplate
{
    internal const int AwakeningCost = 1;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/nightmare.svg";
    public override string? CustomBigIconPath => CustomIconPath;

    internal static bool EnablesManualPlay(CardModel card) =>
        card.Owner?.Creature.Powers.Any(power => power is DaydreamerPower) == true;

    private bool HasSleepingCard(CardModel card) =>
        ReferenceEquals(card.Owner, Owner.Player) && DreamService.IsAsleep(card);

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        !HasSleepingCard(card) || (autoPlayType == AutoPlayType.None &&
            Owner.Player?.PlayerCombatState is { Energy: >= AwakeningCost });

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        var needsFee = HasSleepingCard(card) && !card.EnergyCost.CostsX;
        modifiedCost = needsFee ? Math.Max(0, originalCost) + AwakeningCost : originalCost;
        return needsFee;
    }

    internal async Task AwakenBeforePlay(CardPlay cardPlay, PlayerChoiceContext choiceContext)
    {
        var card = cardPlay.Card;
        if (cardPlay.IsAutoPlay || cardPlay.PlayIndex != 0 || !HasSleepingCard(card)) return;

        // Native X-cost payment spends all available Energy. Its first point is the wake fee.
        if (card.EnergyCost.CostsX)
            card.EnergyCost.CapturedXValue = Math.Max(0, card.EnergyCost.CapturedXValue - AwakeningCost);
        await DreamService.AwakenDream(card, choiceContext);
    }
}
