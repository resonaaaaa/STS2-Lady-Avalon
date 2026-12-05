using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace LadyAvalon.Mechanics.Shaping;

internal static class ShapingBuffSync
{
    public static async Task Sync(Player player)
    {
        var creature = player.Creature;
        if (creature is null) return;

        var state = ShapingService.GetState(player);
        await SyncPower<ShapingDisplayPower>(creature, state.Permanent);
        await SyncPower<TemporaryShapingDisplayPower>(creature, state.Temporary);
    }

    private static async Task SyncPower<T>(Creature creature, int shown) where T : PowerModel
    {
        var existing = creature.Powers.OfType<T>().FirstOrDefault();
        if (shown <= 0)
        {
            if (existing is not null) await PowerCmd.Remove(existing);
            return;
        }

        var choice = new ThrowingPlayerChoiceContext();
        if (existing is null)
            await PowerCmd.Apply<T>(choice, creature, shown, creature, null!, silent: true);
        else if (existing.Amount != shown)
            await PowerCmd.ModifyAmount(choice, existing, shown - (decimal)existing.Amount,
                creature, null!, silent: true);
    }
}
