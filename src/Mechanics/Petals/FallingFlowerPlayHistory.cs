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
        internal CardPlay? FirstPlay;
        internal int Bonus;
    }

    private static readonly ConditionalWeakTable<PlayerCombatState, TurnRecord> Plays = new();

    internal static int GetBonus(CardPlay play) =>
        play.Player.PlayerCombatState is { } combat && Plays.TryGetValue(combat, out var record) &&
        record.Turn == combat.TurnNumber && ReferenceEquals(record.FirstPlay, play) ? record.Bonus : 0;

    internal static void Record(CardPlay play)
    {
        var player = play.Player;
        if (play.PlayIndex != 0 || play.Card is not IFallingFlowerCard ||
            player.Creature.CombatState?.CurrentSide != CombatSide.Player ||
            player.PlayerCombatState is not { } combat) return;

        var record = Plays.GetValue(combat, static _ => new TurnRecord());
        if (record.Turn == combat.TurnNumber) return;

        record.Turn = combat.TurnNumber;
        record.FirstPlay = play;
        record.Bonus = player.Creature.Powers.OfType<ADayInBloomPower>().FirstOrDefault()?.Amount ?? 0;
    }
}
