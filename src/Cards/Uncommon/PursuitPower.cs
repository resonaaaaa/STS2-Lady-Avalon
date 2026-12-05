using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class PursuitPower : ModPowerTemplate
{
    private int _queuedTurn = -1;
    private int _queuedAmount;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S027_Pursuit.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S027_Pursuit.png";

    internal void RecordApplication(int turn, int amount)
    {
        if (amount <= 0) return;
        if (_queuedTurn != turn)
        {
            _queuedTurn = turn;
            _queuedAmount = 0;
        }
        _queuedAmount += amount;
    }

    internal int GetDueAmount(int turn) =>
        turn == _queuedTurn ? Math.Max(0, Amount - _queuedAmount) : Amount;

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player) return;
        var applier = Applier;
        if (applier is not { IsAlive: true } || applier.Player?.PlayerCombatState is not { } playerCombat)
        {
            await PowerCmd.Remove(this);
            return;
        }
        if (!participants.Contains(applier)) return;

        var nightmare = GetDueAmount(playerCombat.TurnNumber);
        if (nightmare <= 0) return;
        var target = Owner;
        var choice = new ThrowingPlayerChoiceContext();
        if (nightmare == Amount)
            await PowerCmd.Remove(this);
        else
            await PowerCmd.ModifyAmount(choice, this, -nightmare, applier, null!, silent: true);
        if (applier.IsAlive && target.IsAlive && !CombatManager.Instance.IsOverOrEnding)
            await NightmareService.ApplyNightmare(choice, target, nightmare, applier);
    }
}
