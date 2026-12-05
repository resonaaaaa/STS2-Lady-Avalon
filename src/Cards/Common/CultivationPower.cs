using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterPower]
public sealed class CultivationPower : ModPowerTemplate
{
    internal const int PetalsPerRequest = 2;
    internal int QueuedTurn { get; set; } = -1;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S026_Cultivation.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S026_Cultivation.png";

    public override async Task AfterSideTurnStart(CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Amount <= 0 ||
            Owner.Player is not { } player || player.PlayerCombatState is not { } combat ||
            combat.TurnNumber <= QueuedTurn) return;

        await PowerCmd.TickDownDuration(this);
        if (!CombatManager.Instance.IsOverOrEnding)
            await PetalService.AddPetalsToHand(player, PetalsPerRequest, this);
    }
}
