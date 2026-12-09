using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class BloomAndFadePower : ModPowerTemplate
{
    private const int PetalsRequired = 6;
    private int _remaining = PetalsRequired;
    private int _rewardedTurn = -1;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public override int DisplayAmount => _remaining;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("RemainingPetals", PetalsRequired)];
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S009_Bloom and Fade.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S009_Bloom and Fade.png";

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (ReferenceEquals(player.Creature, Owner) && Owner.CombatState is { } combat)
            UpdateRemaining(CountConsumed(player, combat));
        return Task.CompletedTask;
    }

    public override Task AfterCardExhausted(
        PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal) =>
        PetalIdentity.IsPetal(card) && ReferenceEquals(card.Owner?.Creature, Owner)
            ? UpdateProgress(choiceContext)
            : Task.CompletedTask;

    internal async Task UpdateProgress(PlayerChoiceContext choiceContext)
    {
        if (Amount <= 0 || !Owner.IsAlive ||
            Owner.Player is not { PlayerCombatState: { } playerCombat } player ||
            Owner.CombatState is not { } combat || CombatManager.Instance.IsOverOrEnding)
            return;

        // The native history records exhausts before this hook, including Ethereal exhausts.
        var consumed = CountConsumed(player, combat);
        UpdateRemaining(consumed);
        if (!TryRecordReward(playerCombat.TurnNumber, consumed)) return;

        Flash();
        await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner, 1, Owner, null);
    }

    private static int CountConsumed(Player player, ICombatState combat) =>
        CombatManager.Instance.History.Entries.OfType<CardExhaustedEntry>().Count(entry =>
            entry.HappenedThisTurn(combat) && ReferenceEquals(entry.Card.Owner, player) && PetalIdentity.IsPetal(entry.Card));

    private void UpdateRemaining(int consumed)
    {
        var remaining = Math.Max(0, PetalsRequired - consumed);
        if (remaining == _remaining) return;

        _remaining = remaining;
        DynamicVars["RemainingPetals"].BaseValue = remaining;
        InvokeDisplayAmountChanged();
    }

    private bool TryRecordReward(int turn, int consumed)
    {
        if (consumed < PetalsRequired || _rewardedTurn == turn) return false;
        _rewardedTurn = turn;
        return true;
    }
}
