using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class ADayInBloom : ModCardTemplate
{
    public const string DesignId = "R022";
    public ADayInBloom() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R022_A Day in Bloom.png";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ADayInBloomPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        FallingFlowerPlayHistory.Refresh(Owner);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

[RegisterPower]
public sealed class ADayInBloomPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S024_A Day in Bloom.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S024_A Day in Bloom.png";

    protected override string SmartDescriptionLocKey =>
        $"{Id.Entry}.{(Amount > 1 ? "descriptionPlural" : "description")}";

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        var free = IsFree(card);
        modifiedCost = free ? 0 : originalCost;
        return free && originalCost != 0;
    }

    public override bool TryModifyStarCost(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        var free = IsFree(card);
        modifiedCost = free ? 0 : originalCost;
        return free && originalCost != 0;
    }

    private bool IsFree(CardModel card) =>
        card is IFallingFlowerCard && card.Owner is { } player && ReferenceEquals(player, Owner.Player) &&
        Owner.CombatState?.CurrentSide == CombatSide.Player &&
        FallingFlowerPlayHistory.GetCount(player) < Amount;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (ReferenceEquals(player, Owner.Player)) FallingFlowerPlayHistory.Refresh(player);
        return Task.CompletedTask;
    }
}
