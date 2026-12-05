using MegaCrit.Sts2.Core.Models;

namespace LadyAvalon.Mechanics.Dream;

public static class DreamEvents
{
    public static event Action<CardModel, DreamState>? DreamApplied;
    public static event Action<CardModel, DreamState>? DreamAwakened;

    internal static void PublishApplied(CardModel card, DreamState state) =>
        DreamApplied?.Invoke(card, state.Clone());

    internal static void PublishAwakened(CardModel card, DreamState state) =>
        DreamAwakened?.Invoke(card, state.Clone());
}
