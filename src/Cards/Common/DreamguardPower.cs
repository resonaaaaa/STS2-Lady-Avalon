using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterPower]
public sealed class DreamguardPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S025_Dreamguard.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S025_Dreamguard.png";

    internal int LastAppliedTurn { get; set; } = -1;

    internal static void RetainDreamingHand(Player player)
    {
        foreach (var card in PileType.Hand.GetPile(player).Cards.Where(DreamService.IsAsleep).ToArray())
            CardCmd.ApplySingleTurnRetain(card);
    }

    public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner) && Owner.Player is { } player &&
            player.PlayerCombatState is { } combat && combat.TurnNumber != LastAppliedTurn)
            RetainDreamingHand(player);
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
            await PowerCmd.TickDownDuration(this);
    }
}
