using LadyAvalon.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace LadyAvalon.Mechanics.Petals;

public readonly record struct FallingFlowerResult(
    Player Player, AbstractModel? Source, int ConsumedCount);

public static class FallingFlowerService
{
    public static event Action<FallingFlowerResult>? FallingFlowerResolved;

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

        FallingFlowerResolved?.Invoke(new FallingFlowerResult(player, source, consumed));
        ModEntry.Logger.Info($"Falling Flower resolved: consumed={consumed}.");
        if (player.Relics.OfType<CrownOfThorns>().FirstOrDefault() is { } crown)
            await crown.AfterFallingFlower(choiceContext, consumed);
        return consumed;
    }
}

