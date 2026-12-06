using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using LadyAvalon.Cards.Tokens;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Relics;

namespace LadyAvalon.Mechanics.Petals;

public readonly record struct PetalGenerationResult(
    Player Player, AbstractModel? Source, int RequestedCount, int ActualCount,
    PileType Destination, IReadOnlyList<CardModel> Cards);

public static class PetalService
{
    private sealed class TurnRecord
    {
        internal int Turn = -1;
        internal int Generated;
    }

    private static readonly ConditionalWeakTable<PlayerCombatState, TurnRecord> GeneratedPetals = new();

    public static event Action<PetalGenerationResult>? PetalGenerated;

    internal static int GetGeneratedThisTurn(PlayerCombatState combat) =>
        GeneratedPetals.TryGetValue(combat, out var record) && record.Turn == combat.TurnNumber
            ? record.Generated
            : 0;

    private static void RecordGeneration(PlayerCombatState combat, int generated)
    {
        var record = GeneratedPetals.GetValue(combat, static _ => new TurnRecord());
        if (record.Turn != combat.TurnNumber)
        {
            record.Turn = combat.TurnNumber;
            record.Generated = 0;
        }
        record.Generated = checked(record.Generated + generated);
    }

    internal static bool IsGenerationBlocked(Player player) =>
        player.Creature.Powers.Any(power => power is PetalGenerationBlockedPower);

    public static Task<int> AddPetalsToHand(Player player, int requestedCount,
        AbstractModel? source = null) =>
        AddPetalCardsToHand<Petal>(player, requestedCount, source);

    public static Task<int> AddPetalArrowsToHand(Player player, int requestedCount,
        AbstractModel? source = null, bool upgraded = false) =>
        AddPetalCardsToPile<PetalArrow>(player, requestedCount, PileType.Hand, source, upgraded);

    public static Task<int> AddPetalShieldsToHand(Player player, int requestedCount,
        AbstractModel? source = null) =>
        AddPetalCardsToHand<PetalShield>(player, requestedCount, source);

    public static Task<int> AddPetalsToDiscard(Player player, int requestedCount,
        AbstractModel? source = null) =>
        AddPetalCardsToPile<Petal>(player, requestedCount, PileType.Discard, source);

    internal static async Task AddGeneratedCopyToHand(CardModel card, Player player, AbstractModel source)
    {
        var petal = PetalIdentity.IsPetal(card);
        var hand = PileType.Hand.GetPile(player);
        if (hand.Cards.Count >= CardPile.MaxCardsInHand || (petal && IsGenerationBlocked(player))) return;

        var result = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        if (petal && result.success && result.targetPile == PileType.Hand && hand.Cards.Contains(result.cardAdded))
            await PublishGeneration(new PetalGenerationResult(player, source, 1, 1, PileType.Hand, [result.cardAdded]));
    }

    public static async Task<bool> TransformHandCardToPetal(Player player, CardModel original,
        AbstractModel? source = null)
    {
        if (IsGenerationBlocked(player)) return false;
        var hand = PileType.Hand.GetPile(player);
        if (!hand.Cards.Contains(original)) return false;

        var result = await CardCmd.TransformTo<Petal>(original, CardPreviewStyle.None);
        if (result is not { success: true, cardAdded: Petal petal } ||
            !hand.Cards.Contains(petal)) return false;

        await PublishGeneration(new PetalGenerationResult(player, source, 1, 1, PileType.Hand, [petal]));
        return true;
    }

    private static async Task<int> AddPetalCardsToHand<TCard>(Player player,
        int requestedCount, AbstractModel? source) where TCard : CardModel, IPetalCard, new()
        => await AddPetalCardsToPile<TCard>(player, requestedCount, PileType.Hand, source);

    private static async Task<int> AddPetalCardsToPile<TCard>(Player player,
        int requestedCount, PileType destination, AbstractModel? source, bool upgraded = false) where TCard : CardModel, IPetalCard, new()
    {
        ArgumentNullException.ThrowIfNull(player);
        if (requestedCount < 0) throw new ArgumentOutOfRangeException(nameof(requestedCount));
        if (IsGenerationBlocked(player)) return 0;

        var pile = destination.GetPile(player);
        var generated = new List<CardModel>();
        for (var i = 0; i < requestedCount && !IsGenerationBlocked(player); i++)
        {
            // The native Add command redirects a full-hand addition to the discard pile.
            // Stop before creating the next instance so a failed hand request goes nowhere.
            if (destination == PileType.Hand && pile.Cards.Count >= CardPile.MaxCardsInHand) break;

            try
            {
                var combatState = player.Creature.CombatState ??
                    throw new InvalidOperationException("Petal generation requires an active combat.");
                var card = combatState.CreateCard<TCard>(player);
                if (upgraded) CardCmd.Upgrade(card, CardPreviewStyle.None);
                var result = await CardPileCmd.AddGeneratedCardToCombat(card, destination, player);
                if (!result.success || result.targetPile != destination ||
                    !pile.Cards.Contains(result.cardAdded))
                    break;
                generated.Add(result.cardAdded);
            }
            catch (Exception exception)
            {
                ModEntry.Logger.Error($"{typeof(TCard).Name} generation failed after {generated.Count} cards: {exception}");
                break;
            }
        }

        await PublishGeneration(new PetalGenerationResult(
            player, source, requestedCount, generated.Count, destination, generated));
        ModEntry.Logger.Info(destination == PileType.Hand
            ? $"{typeof(TCard).Name} generated: requested={requestedCount}, hand={generated.Count}."
            : $"{typeof(TCard).Name} generated: requested={requestedCount}, destination={destination}, actual={generated.Count}.");
        return generated.Count;
    }

    private static async Task PublishGeneration(PetalGenerationResult result)
    {
        if (result.ActualCount > 0 && result.Player.PlayerCombatState is { } playerCombat)
        {
            RecordGeneration(playerCombat, result.ActualCount);
            foreach (var attack in playerCombat.AllCards.OfType<FloralOnslaught>().ToArray())
                attack.InvokeEnergyCostChanged();
        }

        var generator = result.Player.Creature;
        var observers = result.ActualCount > 0 && generator.CombatState is { } combat
            ? combat.Enemies.SelectMany(enemy => enemy.Powers.OfType<CursedBlossomPower>()).ToArray()
            : [];
        PetalGenerated?.Invoke(result);
        if (result.Player.Relics.OfType<TinyPottedPlant>().FirstOrDefault() is { } plant)
            await plant.AfterPetalGeneration(result.ActualCount);
        foreach (var observer in observers)
            await observer.AfterPetalGeneration(generator, result.ActualCount);
    }
}
