using LadyAvalon.Cards.Common;
using LadyAvalon.Cards.Uncommon;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Utils;

namespace LadyAvalon.Mechanics.Dream;

internal static class AwakeningBonus
{
    private static readonly SavedAttachedState<CardModel, bool> Pending =
        new("LadyAvalonPendingAwakeningBonus", () => false);

    internal static void Register() => DreamEvents.DreamAwakened += Record;
    internal static bool IsReady(CardModel card) => Pending.GetValueOrDefault(card);
    internal static void Consume(CardModel card)
    {
        if (!DreamService.RetainsAwakeningBonuses(card))
            Pending.Remove(card);
    }

    private static void Record(CardModel card, DreamState state)
    {
        if (card is Sleepwalking or LatentPower or CoordinatedAssault)
            Pending.Set(card, true);
    }
}
