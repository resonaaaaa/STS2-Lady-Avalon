using LadyAvalon.Cards.Rare;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace LadyAvalon.Mechanics.Nightmare;

public readonly record struct NightmareTriggerResult(
    Creature Enemy, int RemovedLayers, int NeutralDamage, int HpLost, bool Killed);

public static class NightmareService
{
    public static event Action<NightmareTriggerResult>? NightmareTriggered;

    public static int GetNightmare(Creature target) =>
        target.Powers.OfType<NightmarePower>().FirstOrDefault()?.Amount ?? 0;

    public static async Task ApplyNightmare(PlayerChoiceContext choiceContext, Creature target,
        int amount, Creature applier, CardModel? cardSource = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (amount == 0 || !target.IsAlive) return;

        await PowerCmd.Apply<NightmarePower>(choiceContext, target, amount, applier, cardSource!);
        ModEntry.Logger.Info($"Nightmare applied target={target.GetHashCode()}: +{amount}, total={GetNightmare(target)}.");
    }

    public static async Task<int> RemoveNightmare(Creature target)
    {
        var power = target.Powers.OfType<NightmarePower>().FirstOrDefault();
        if (power is not { Amount: > 0 }) return 0;

        var layers = power.Amount;
        await PowerCmd.Remove(power);
        return layers;
    }

    public static async Task<NightmareTriggerResult?> TriggerNightmare(Creature enemy)
    {
        if (!enemy.IsAlive) return null;

        var lingeringOwner = enemy.CombatState?.Players.Select(player => player.Creature)
            .FirstOrDefault(creature => creature.IsAlive && creature.Powers.Any(power => power is LingeringDreadPower));
        var layers = await RemoveNightmare(enemy);
        if (layers == 0) return null;

        var hpBefore = enemy.CurrentHp;
        var choiceContext = new ThrowingPlayerChoiceContext();

        // The native damage path handles HP loss and death. These flags exclude Block
        // and powered-attack modifiers; no attacker, card, or card play is attributed.
        var results = await CreatureCmd.Damage(
            choiceContext, enemy, (decimal)layers,
            ValueProp.Unpowered | ValueProp.Unblockable,
            (CardModel)null!, (CardPlay)null!);
        var killed = results.Any(result =>
            ReferenceEquals(result.Receiver, enemy) && result.WasTargetKilled);
        var hpLost = Math.Max(0, hpBefore - enemy.CurrentHp);
        // Record the finished trigger before any new Nightmare is applied.
        var trigger = new NightmareTriggerResult(enemy, layers, layers, hpLost, killed);
        NightmareTriggered?.Invoke(trigger);
        if (enemy.IsAlive && lingeringOwner is { IsAlive: true })
            await ApplyNightmare(choiceContext, enemy, LingeringDreadPower.ReappliedLayers(layers), lingeringOwner);

        ModEntry.Logger.Info(
            $"Nightmare triggered enemy={enemy.GetHashCode()}: layers={layers}, neutral={layers}, hpLost={hpLost}, killed={killed}, remaining={GetNightmare(enemy)}. Removed={trigger.RemovedLayers}.");
        return trigger;
    }
}
