using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class DreamCocoonPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S012_Dream Cocoon.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S012_Dream Cocoon.png";

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) ||
            Owner.Player is not { } player || Amount <= 0 || CombatManager.Instance.IsOverOrEnding)
            return;

        foreach (var card in PileType.Hand.GetPile(player).Cards.Where(DreamService.IsAsleep).ToArray())
            await DreamService.ApplyDream(card, Amount);
    }
}
