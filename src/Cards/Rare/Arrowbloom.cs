using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Arrowbloom : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "R021";
    public Arrowbloom() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R021_Arrowbloom.png";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var petals = await FallingFlowerService.ResolveForCard(Owner, choiceContext, this, cardPlay);
        var amount = Math.Min(petals, 3);
        if (amount == 0 || CombatManager.Instance.IsOverOrEnding) return;

        ArrowbloomPowerBase? pending = IsUpgraded
            ? await PowerCmd.Apply<ArrowbloomPlusPower>(choiceContext, Owner.Creature, amount, Owner.Creature, this)
            : await PowerCmd.Apply<ArrowbloomPower>(choiceContext, Owner.Creature, amount, Owner.Creature, this);
        if (pending is not null && Owner.PlayerCombatState is { } combat)
            pending.QueuedTurn = combat.TurnNumber;
    }

}

public abstract class ArrowbloomPowerBase : ModPowerTemplate
{
    protected abstract bool UpgradedArrows { get; }
    internal int QueuedTurn { get; set; } = -1;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S030_Arrowbloom.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S030_Arrowbloom.png";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Owner.Player is not { } player ||
            player.PlayerCombatState is not { } combat || combat.TurnNumber <= QueuedTurn) return;

        var count = Amount;
        await PowerCmd.Remove(this);
        if (!CombatManager.Instance.IsOverOrEnding)
            await PetalService.AddPetalArrowsToHand(player, count, this, UpgradedArrows);
    }
}

[RegisterPower]
public sealed class ArrowbloomPower : ArrowbloomPowerBase
{
    protected override bool UpgradedArrows => false;
}

[RegisterPower]
public sealed class ArrowbloomPlusPower : ArrowbloomPowerBase
{
    protected override bool UpgradedArrows => true;
}
