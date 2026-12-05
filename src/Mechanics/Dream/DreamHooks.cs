using HarmonyLib;
using LadyAvalon.Cards.Ancient;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib;

namespace LadyAvalon.Mechanics.Dream;

public static class DreamHooks
{
    private static readonly List<IDisposable> Subscriptions = [];
    private static Harmony? _harmony;

    public static void Register()
    {
        Subscriptions.Add(RitsuLibFramework.SubscribeLifecycle<SideTurnStartedEvent>(OnSideTurnStarted));

        _harmony = new Harmony("LadyAvalon.Dream");
        var getter = AccessTools.PropertyGetter(typeof(CardModel), "IsPlayable")
            ?? throw new MissingMethodException("CardModel.IsPlayable getter not found.");
        var postfix = AccessTools.Method(typeof(DreamHooks), nameof(AfterIsPlayable))
            ?? throw new MissingMethodException("Dream playability patch not found.");
        _harmony.Patch(getter, postfix: new HarmonyMethod(postfix));

        // RitsuLib's hand-glow registry accepts only concrete card types.
        // Any card instance can acquire Dream, including cards from other pools.
        var glowGetter = AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.ShouldGlowGold))
            ?? throw new MissingMethodException("CardModel.ShouldGlowGold getter not found.");
        _harmony.Patch(glowGetter, postfix: new HarmonyMethod(typeof(DreamHooks), nameof(AfterShouldGlowGold)));
    }

    private static void AfterIsPlayable(CardModel __instance, ref bool __result)
    {
        if (__result && DreamService.IsAsleep(__instance) && !DaydreamerPower.EnablesManualPlay(__instance))
            __result = false;
    }

    private static void AfterShouldGlowGold(CardModel __instance, ref bool __result)
    {
        if (!__result && DreamService.IsAwakened(__instance))
            __result = true;
    }

    private static void OnSideTurnStarted(SideTurnStartedEvent evt)
    {
        if (evt.Side != CombatSide.Player)
            return;

        try
        {
            var round = evt.CombatState.RoundNumber;
            foreach (var player in evt.CombatState.Players)
            {
                foreach (var card in (player.PlayerCombatState?.AllCards ?? []).ToArray())
                    DreamService.TickAtTurnStart(card, round);
            }
        }
        catch (Exception exception)
        {
            ModEntry.Logger.Error($"Dream turn-start ticking failed: {exception}");
        }
    }
}

