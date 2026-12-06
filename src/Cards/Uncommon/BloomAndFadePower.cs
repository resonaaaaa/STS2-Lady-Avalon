using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class BloomAndFadePower : ModPowerTemplate
{
    private const int PetalsRequired = 6;
    private int _rewardedTurn = -1;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S009_Bloom and Fade.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S009_Bloom and Fade.png";

    public override async Task AfterCardExhausted(
        PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (Amount <= 0 || !Owner.IsAlive || !PetalIdentity.IsPetal(card) ||
            Owner.Player is not { PlayerCombatState: { } playerCombat } player ||
            !ReferenceEquals(card.Owner, player) || Owner.CombatState is not { } combat ||
            CombatManager.Instance.IsOverOrEnding || _rewardedTurn == playerCombat.TurnNumber)
            return;

        // CardCmd records the exhaust before invoking this hook, including natural Ethereal exhausts.
        var consumed = CombatManager.Instance.History.Entries.OfType<CardExhaustedEntry>().Count(entry =>
            entry.HappenedThisTurn(combat) && ReferenceEquals(entry.Card.Owner, player) && PetalIdentity.IsPetal(entry.Card));
        if (!TryRecordReward(playerCombat.TurnNumber, consumed)) return;

        Flash();
        await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner, Amount, Owner, null);
    }

    private bool TryRecordReward(int turn, int consumed)
    {
        if (consumed < PetalsRequired || _rewardedTurn == turn) return false;
        _rewardedTurn = turn;
        return true;
    }
}
