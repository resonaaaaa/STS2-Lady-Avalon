using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace LadyAvalon.Mechanics.Petals;

public readonly record struct FallingFlowerResult(
    Player Player, AbstractModel? Source, int ConsumedCount);

public static class FallingFlowerService
{
    private sealed class TurnRecord
    {
        internal int LastCompletedTurn = -1;
        internal int LastConsumptionTurn = -1;
        internal int Consumed;

        internal bool RecordCompletion(int turn)
        {
            if (LastCompletedTurn == turn) return false;
            LastCompletedTurn = turn;
            return true;
        }

        internal bool RecordConsumption(int turn, int amount)
        {
            if (LastConsumptionTurn != turn)
            {
                LastConsumptionTurn = turn;
                Consumed = 0;
            }
            var before = Consumed;
            Consumed = checked(before + amount);
            return before < NourishPower.PetalsRequired && Consumed >= NourishPower.PetalsRequired;
        }
    }

    private static readonly ConditionalWeakTable<PlayerCombatState, TurnRecord> CompletedTurns = new();
    public static event Action<FallingFlowerResult>? FallingFlowerResolved;

    internal static int GetConsumedThisTurn(PlayerCombatState combat) =>
        CompletedTurns.TryGetValue(combat, out var record) && record.LastConsumptionTurn == combat.TurnNumber
            ? record.Consumed
            : 0;

    public static async Task<int> ConsumeAllPetalsInHand(Player player,
        PlayerChoiceContext choiceContext, AbstractModel? source = null)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(choiceContext);

        var hand = PileType.Hand.GetPile(player);
        var exhaust = PileType.Exhaust.GetPile(player);
        var petals = PetalIdentity.SelectPetals(hand.Cards);
        var consumed = 0;
        foreach (var card in petals)
        {
            if (!hand.Cards.Contains(card)) continue;
            var result = await CardCmd.Exhaust(choiceContext, card);
            if (result is { success: true } && exhaust.Cards.Contains(card))
                consumed++;
        }

        var combat = player.PlayerCombatState;
        // Record the completion even if the player has not played Bloom and Fade yet.
        var record = combat is null ? null : CompletedTurns.GetValue(combat, static _ => new TurnRecord());
        var turn = combat?.TurnNumber ?? -1;
        var firstThisTurn = record?.RecordCompletion(turn) == true;
        var reachedNourishThreshold = record?.RecordConsumption(turn, consumed) == true;
        if (consumed > 0 && combat is not null)
        {
            foreach (var attack in combat.AllCards.OfType<FloralOnslaught>().ToArray())
                attack.InvokeEnergyCostChanged();
        }
        var bloom = firstThisTurn ? player.Creature.Powers.OfType<BloomAndFadePower>().FirstOrDefault() : null;
        var nourish = reachedNourishThreshold ? player.Creature.Powers.OfType<NourishPower>().FirstOrDefault() : null;
        FallingFlowerResolved?.Invoke(new FallingFlowerResult(player, source, consumed));
        ModEntry.Logger.Info($"Falling Flower resolved: consumed={consumed}.");
        if (nourish is { Amount: > 0 } && player.Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding)
            await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, player.Creature, nourish.Amount, player.Creature, source as CardModel);
        if (bloom is { Amount: > 0 } && player.Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding)
            await bloom.AfterFirstFallingFlower(player);
        if (player.Relics.OfType<CrownOfThorns>().FirstOrDefault() is { } crown)
            await crown.AfterFallingFlower(choiceContext, consumed);
        return consumed;
    }
}

