using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Cards.Ancient;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Cards;

namespace LadyAvalon.Mechanics.Dream;

public sealed class DreamSettlement : ICardOnPlayHookListener
{
    private sealed class PlayMarker { }
    private readonly ConditionalWeakTable<CardPlay, PlayMarker> _processed = new();

    public async Task<bool> BeforeCardOnPlay(BeforeCardOnPlayContext context)
    {
        var play = context.CardPlay;
        FallingFlowerPlayHistory.Record(play);
        if (play.Player.Creature.Powers.OfType<DaydreamerPower>().FirstOrDefault() is { } daydreamer)
            await daydreamer.AwakenBeforePlay(play, context.ChoiceContext);
        return false;
    }

    public async Task AfterCardOnPlay(AfterCardOnPlayContext context)
    {
        if (!context.OriginalOnPlayRan)
            return;

        var play = context.CardPlay;
        var card = play.Card;
        DreamService.TryGetState(card, out var state);
        var settlesDream = state is { RemainingLayers: 0 };
        // Wait for the final replay before preparing Dreamfall's next use.
        var entersDream = card is NightmaresGrasp && play.PlayIndex == play.PlayCount - 1;
        if ((!settlesDream && !entersDream) || !_processed.TryAdd(play, new PlayMarker()))
            return;

        try
        {
            if (state is { RemainingLayers: 0 })
            {
                if (state.PendingDamageBonus > 0)
                {
                    var attack = DamageCmd.Attack((decimal)state.PendingDamageBonus)
                        .FromCard(card, play)
                        .Unpowered();
                    if (!ConfigureTarget(attack, card, play, context))
                    {
                        _processed.Remove(play);
                        ModEntry.Logger.Error($"Dream bonus has no valid target for {card.Id}; state retained.");
                        return;
                    }
                    await attack.Execute(context.ChoiceContext);
                    if (card is ReapersBloom reapersBloom)
                        reapersBloom.RewardForKills(play, attack);
                }

                if (state.PendingBlockBonus > 0)
                {
                    await CreatureCmd.GainBlock(card.Owner.Creature,
                        (decimal)state.PendingBlockBonus, ValueProp.Unpowered, play, false);
                }
                if (!DreamService.RetainsAwakeningBonuses(card))
                    DreamService.ClearState(card);
                ModEntry.Logger.Info($"Dream settled {card.Id} instance={card.GetHashCode()}: +{state.PendingDamageBonus} damage, +{state.PendingBlockBonus} block.");
            }

            if (entersDream && !CombatManager.Instance.IsOverOrEnding)
                await DreamService.ApplyDream(card, NightmaresGrasp.DreamLayersAfterPlay, context.ChoiceContext);
        }
        catch (Exception exception)
        {
            _processed.Remove(play);
            ModEntry.Logger.Error($"Dream settlement failed for {card.Id}; state retained: {exception}");
            throw;
        }
    }

    private static bool ConfigureTarget(AttackCommand attack, CardModel card,
        CardPlay play, AfterCardOnPlayContext context)
    {
        if (play.Target is { } target)
        {
            attack.Targeting(target);
            return true;
        }

        if (card.TargetType == TargetType.AllEnemies)
        {
            attack.TargetingAllOpponents(context.CombatState);
            return true;
        }

        if (card.TargetType == TargetType.RandomEnemy)
        {
            attack.TargetingRandomOpponents(context.CombatState);
            return true;
        }

        // The original target may have died from the base attack. A completed
        // card play still consumes its pending bonus; the damage command has no target.
        return play.Target is not null;
    }
}

