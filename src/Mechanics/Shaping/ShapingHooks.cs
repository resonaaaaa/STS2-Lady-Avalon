using MegaCrit.Sts2.Core.Combat;
using STS2RitsuLib;

namespace LadyAvalon.Mechanics.Shaping;

public static class ShapingHooks
{
    private static readonly List<IDisposable> Subscriptions = [];

    public static void Register()
    {
        Subscriptions.Add(RitsuLibFramework.SubscribeLifecycle<SideTurnEndedEvent>(OnSideTurnEnded));
        Subscriptions.Add(RitsuLibFramework.SubscribeLifecycle<CombatEndedEvent>(OnCombatEnded));
    }

    private static async void OnSideTurnEnded(SideTurnEndedEvent evt)
    {
        if (evt.Side != CombatSide.Player)
            return;

        try
        {
            foreach (var player in evt.CombatState.Players)
            {
                var before = ShapingService.GetState(player);
                await ShapingService.ClearTemporaryShaping(player);
                ModEntry.Logger.Info($"Shaping turn end: temporary {before.Temporary} -> 0, permanent {before.Permanent}.");
            }
        }
        catch (Exception exception)
        {
            ModEntry.Logger.Error($"Shaping turn-end cleanup failed: {exception}");
        }
    }

    private static async void OnCombatEnded(CombatEndedEvent evt)
    {
        try
        {
            if (evt.CombatState is null) return;
            foreach (var player in evt.CombatState.Players)
                await ShapingService.ClearCombatShaping(player);
        }
        catch (Exception exception)
        {
            ModEntry.Logger.Error($"Shaping combat cleanup failed: {exception}");
        }
    }
}
