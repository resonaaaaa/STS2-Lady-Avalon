using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Rare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;

namespace LadyAvalon.Mechanics.Petals;

internal static class FallingFlowerPlayHistory
{
    private sealed class TurnRecord
    {
        internal int Turn = -1;
        internal int Count;
    }

    private static readonly ConditionalWeakTable<PlayerCombatState, TurnRecord> Plays = new();

    internal static int GetCount(Player player) =>
        player.PlayerCombatState is { } combat && Plays.TryGetValue(combat, out var record) &&
        record.Turn == combat.TurnNumber ? record.Count : 0;

    internal static void Record(CardPlay play)
    {
        var player = play.Player;
        if (play.PlayIndex != 0 || play.Card is not IFallingFlowerCard ||
            player.Creature.CombatState?.CurrentSide != CombatSide.Player ||
            player.PlayerCombatState is not { } combat) return;

        var record = Plays.GetValue(combat, static _ => new TurnRecord());
        if (record.Turn != combat.TurnNumber)
        {
            record.Turn = combat.TurnNumber;
            record.Count = 0;
        }
        record.Count++;
        if (player.Creature.Powers.Any(power => power is ADayInBloomPower)) Refresh(player);
    }

    internal static void Refresh(Player player)
    {
        if (player.PlayerCombatState is not { } combat) return;
        foreach (var card in combat.AllCards.Where(card => card is IFallingFlowerCard))
            card.InvokeEnergyCostChanged();
    }
}
