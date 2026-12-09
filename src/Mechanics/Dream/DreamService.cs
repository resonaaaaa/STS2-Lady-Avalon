using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Utils;
using LadyAvalon.Mechanics.Shaping;
using STS2RitsuLib.Scaffolding.Content.Patches;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Cards.Ancient;
using LadyAvalon.Relics;

namespace LadyAvalon.Mechanics.Dream;

public static class DreamService
{
    // RitsuLib 0.6.14 persists scalar attached values, not arbitrary classes.
    private static readonly SavedAttachedState<CardModel, bool> HasDream =
        new("LadyAvalonDreamHas", () => false);
    private static readonly SavedAttachedState<CardModel, int> Layers =
        new("LadyAvalonDreamLayers", () => 0);
    private static readonly SavedAttachedState<CardModel, int> Damage =
        new("LadyAvalonDreamDamage", () => 0);
    private static readonly SavedAttachedState<CardModel, int> Block =
        new("LadyAvalonDreamBlock", () => 0);
    private static readonly SavedAttachedState<CardModel, int> LastTick =
        new("LadyAvalonDreamLastTick", () => -1);

    public static void Initialize()
    {
        _ = HasDream;
        _ = Layers;
        _ = Damage;
        _ = Block;
        _ = LastTick;
    }

    public static bool IsAsleep(CardModel card) =>
        HasDream.GetValueOrDefault(card) && Layers.GetValueOrDefault(card) > 0;

    internal static bool IsAwakened(CardModel card) =>
        HasDream.GetValueOrDefault(card) && Layers.GetValueOrDefault(card) == 0;

    public static bool CanEnterDream(CardModel card) =>
        card.Type is CardType.Attack or CardType.Skill && card is not IDreamApplyingCard;

    internal static bool HasPendingAwakeningBonus(CardModel card) =>
        !IsAsleep(card) &&
        ((IsAwakened(card) && (Damage.GetValueOrDefault(card) > 0 || Block.GetValueOrDefault(card) > 0)) ||
            AwakeningBonus.IsReady(card) || (card is Dreadmark && Dreadmark.HasAwakeningBonus(card)));

    internal static bool RetainsAwakeningBonuses(CardModel card) =>
        card.IsMutable && card.Owner?.Creature.Powers.Any(power => power is NightmareFormPower) == true;

    public static bool TryGetState(CardModel card, out DreamState? state)
    {
        if (HasDream.GetValueOrDefault(card))
        {
            state = Read(card);
            return true;
        }

        state = null;
        return false;
    }

    private static DreamState Read(CardModel card) => new()
    {
        HasDreamState = HasDream.GetValueOrDefault(card),
        RemainingLayers = Layers.GetValueOrDefault(card),
        PendingDamageBonus = Damage.GetValueOrDefault(card),
        PendingBlockBonus = Block.GetValueOrDefault(card),
        LastTickedTurnId = LastTick.GetValueOrDefault(card, -1)
    };

    internal static void SetState(CardModel card, DreamState state)
    {
        HasDream.Set(card, state.HasDreamState);
        Layers.Set(card, state.RemainingLayers);
        Damage.Set(card, checked((int)state.PendingDamageBonus));
        Block.Set(card, checked((int)state.PendingBlockBonus));
        LastTick.Set(card, checked((int)state.LastTickedTurnId));
    }

    public static void ClearState(CardModel card)
    {
        HasDream.Remove(card);
        Layers.Remove(card);
        Damage.Remove(card);
        Block.Remove(card);
        LastTick.Remove(card);
        RefreshDescription(card);
    }
    public static void TickAtTurnStart(CardModel card, int round)
    {
        if (!TryGetState(card, out var state) || state is null ||
            state.RemainingLayers <= 0 || state.LastTickedTurnId >= round)
            return;

        state.LastTickedTurnId = round;
        var awakened = ReduceDreamCore(card, state, 1);
        ModEntry.Logger.Info($"Dream tick {card.Id} instance={card.GetHashCode()}: round={round}, remaining={state.RemainingLayers}.");
        if (awakened)
            ModEntry.Logger.Info($"Dream awakened {card.Id} instance={card.GetHashCode()}: pendingDamage={state.PendingDamageBonus}, pendingBlock={state.PendingBlockBonus}.");
    }

    // Returns true only when this reduction awakens the card. Pending bonuses remain intact.
    public static async Task<bool> ReduceDream(CardModel card, int layers, bool isActive = true,
        PlayerChoiceContext? choiceContext = null)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (layers <= 0)
            throw new ArgumentOutOfRangeException(nameof(layers), "Dream reduction must be positive.");
        if (!TryGetState(card, out var state) || state is null || state.RemainingLayers <= 0)
            return false;

        var awakened = ReduceDreamCore(card, state, layers);
        ModEntry.Logger?.Info($"Dream reduced on {card.Id} instance={card.GetHashCode()}: -{layers}, remaining={state.RemainingLayers}, awakened={awakened}.");
        if (awakened && isActive)
            await RewardActiveAwakening(card, choiceContext);
        return awakened;
    }

    internal static async Task<bool> AwakenDream(CardModel card, PlayerChoiceContext? choiceContext = null)
    {
        if (!TryGetState(card, out var state) || state is not { RemainingLayers: > 0 } ||
            !ReduceDreamCore(card, state, state.RemainingLayers)) return false;

        await RewardActiveAwakening(card, choiceContext);
        return true;
    }

    private static async Task RewardActiveAwakening(CardModel card, PlayerChoiceContext? choiceContext)
    {
        var player = card.Owner;
        var services = player.Creature.Powers.OfType<WakeUpServicePower>().ToArray();
        if (services.Length > 0)
        {
            choiceContext ??= new ThrowingPlayerChoiceContext();
            foreach (var service in services)
                await service.AfterActiveAwakening(choiceContext);
        }
        if (player.Relics.OfType<AnnoyingAlarmClock>().FirstOrDefault() is { } clock)
            await clock.AfterActiveAwakening();
    }

    private static bool ReduceDreamCore(CardModel card, DreamState state, int layers)
    {
        var awakened = ReduceState(state, layers);
        SetState(card, state);
        if (awakened && card is RousingBlow rousingBlow)
            rousingBlow.AfterAwakening();
        if (!awakened)
        {
            RefreshDescription(card);
            return false;
        }

        if (card is LatentPower latent)
            latent.AfterAwakening();
        DreamEvents.PublishAwakened(card, state);
        RefreshDescription(card);
        if (card.Owner?.Creature.CombatState is { } combat)
            RuntimeAssetRefreshCoordinator.RequestCardsWhere(candidate =>
                candidate is ThousandfoldAwakening { IsMutable: true } &&
                ReferenceEquals(candidate.Owner?.Creature.CombatState, combat));
        return true;
    }

    // Shared by turn-start ticking and card effects; only the Dream countdown changes.
    public static bool ReduceState(DreamState state, int layers)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (layers <= 0)
            throw new ArgumentOutOfRangeException(nameof(layers));
        if (!state.HasDreamState || state.RemainingLayers <= 0)
            return false;

        state.RemainingLayers = Math.Max(0, state.RemainingLayers - layers);
        return state.RemainingLayers == 0;
    }
    private static void RefreshDescription(CardModel card)
    {
        RuntimeAssetRefreshCoordinator.RequestCardsWhere(candidate => ReferenceEquals(candidate, card));
        if (NPlayerHand.Instance?.GetCardHolder(card) is NHandCardHolder holder)
            holder.UpdateCard();
        if (card.IsMutable && (DaydreamerPower.EnablesManualPlay(card) ||
            card.Owner?.Creature.Powers.Any(power => power is LucidAwakeningPower) == true))
            card.InvokeEnergyCostChanged();
    }

    public static async Task<bool> ApplyDream(CardModel card, int layers, PlayerChoiceContext? choiceContext = null)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (layers <= 0)
            throw new ArgumentOutOfRangeException(nameof(layers), "Dream layers must be positive.");
        if (!CanEnterDream(card))
            return false;

        var shaping = ShapingService.GetTotalShaping(card.Owner);
        var (addedDamage, addedBlock) = CalculateBonuses(card, shaping, layers);

        var illusionist = card.Owner.Creature.Powers.OfType<IllusionistPower>().FirstOrDefault();
        if (illusionist is not null)
        {
            TryGetState(card, out var previous);
            await illusionist.BeforeDreamApplied(card, previous);
            if (CombatManager.Instance.IsOverOrEnding) return false;
        }

        var state = Read(card);
        state.HasDreamState = true;
        state.RemainingLayers = checked(state.RemainingLayers + layers);
        state.PendingDamageBonus = checked(state.PendingDamageBonus + addedDamage);
        state.PendingBlockBonus = checked(state.PendingBlockBonus + addedBlock);
        var currentRound = card.Owner.Creature.CombatState?.RoundNumber;
        if (currentRound is not null)
            state.LastTickedTurnId = Math.Max(state.LastTickedTurnId, currentRound.Value);
        SetState(card, state);
        RefreshDescription(card);

        ModEntry.Logger.Info(
            $"Dream applied to {card.Id} instance={card.GetHashCode()}: " +
            $"+{layers} layers, shaping={shaping}, +{addedDamage} damage, +{addedBlock} block; " +
            $"remaining={state.RemainingLayers}, pendingDamage={state.PendingDamageBonus}, pendingBlock={state.PendingBlockBonus}.");
        DreamEvents.PublishApplied(card, state);
        if (card.Owner.Relics.OfType<SoothingIncense>().FirstOrDefault() is { } incense)
            await incense.AfterDreamApplied();
        if (!CombatManager.Instance.IsOverOrEnding &&
            card.Owner.Creature.Powers.Any(power => power is InAFlashPower { Amount: > 0 }))
            await AwakenDream(card, choiceContext);
        return true;
    }

    internal static (long Damage, long Block) CalculateBonuses(CardModel card, long shaping, int layers)
    {
        var bonus = checked(shaping * layers * (card is SleepTalk sleepTalk ? sleepTalk.DreamBonusMultiplier : 1));
        return card.Type switch
        {
            CardType.Attack => (checked(2L * bonus), 0),
            CardType.Skill => (0, bonus),
            _ => (0, 0)
        };
    }
}



