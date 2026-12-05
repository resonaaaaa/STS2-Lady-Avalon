using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using LadyAvalon.Mechanics.Petals;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterPower]
public sealed class WindsOfAvalonPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S020_Winds of Avalon.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S020_Winds of Avalon.png";

    public override async Task AfterSideTurnStart(CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Amount <= 0)
            return;
        var player = Owner.Player;
        if (player is null) return;
        var generated = await PetalService.AddPetalShieldsToHand(player, Amount, this);
        ModEntry.Logger.Info($"Winds of Avalon turn start: requested={Amount}, generated={generated}.");
    }
}
