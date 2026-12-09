using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class DreamCocoonPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S012_Dream Cocoon.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S012_Dream Cocoon.png";

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) ||
            Owner.Player is not { } player || !Owner.IsAlive || Amount <= 0 ||
            CombatManager.Instance.IsOverOrEnding) return;

        var cards = PileType.Hand.GetPile(player).Cards.Count(DreamService.IsAsleep);
        if (cards == 0) return;

        Flash();
        await CreatureCmd.GainBlock(Owner, (decimal)Amount * cards, ValueProp.Unpowered, null, false);
    }
}
