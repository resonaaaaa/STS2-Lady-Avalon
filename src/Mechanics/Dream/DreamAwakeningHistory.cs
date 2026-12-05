using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;

namespace LadyAvalon.Mechanics.Dream;

internal static class DreamAwakeningHistory
{
    private sealed class Counter
    {
        internal int Count;
    }

    private static readonly ConditionalWeakTable<ICombatState, Counter> Combats = new();

    internal static void Register() => DreamEvents.DreamAwakened += (card, _) =>
    {
        if (card.IsMutable && card.Owner?.Creature.CombatState is { } combat)
            Record(combat);
    };

    internal static void Record(ICombatState combat) =>
        Combats.GetValue(combat, static _ => new Counter()).Count++;

    internal static int GetCount(ICombatState combat) =>
        Combats.TryGetValue(combat, out var counter) ? counter.Count : 0;
}
