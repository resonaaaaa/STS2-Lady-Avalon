using HarmonyLib;
using MegaCrit.Sts2.Core.Models;

namespace LadyAvalon.Mechanics.Nightmare;

public static class NightmareHooks
{
    private static Harmony? _harmony;

    public static void Register()
    {
        if (_harmony is not null) return;

        var move = AccessTools.Method(typeof(MonsterModel), nameof(MonsterModel.PerformMove), Type.EmptyTypes)
            ?? throw new MissingMethodException("MonsterModel.PerformMove not found.");
        var prefix = AccessTools.Method(typeof(NightmareHooks), nameof(BeforePerformMove))
            ?? throw new MissingMethodException("Nightmare move prefix not found.");
        var postfix = AccessTools.Method(typeof(NightmareHooks), nameof(AfterPerformMove))
            ?? throw new MissingMethodException("Nightmare move postfix not found.");

        _harmony = new Harmony("LadyAvalon.Nightmare");
        _harmony.Patch(move, prefix: new HarmonyMethod(prefix), postfix: new HarmonyMethod(postfix));
    }

    private static void BeforePerformMove(MonsterModel __instance, out bool __state)
    {
        // Capture the move classification before the game advances NextMove.
        __state = __instance.CombatState is not null
            && __instance.Creature is { IsAlive: true }
            && __instance.NextMove is not null
            && __instance.IntendsToAttack;
    }

    private static void AfterPerformMove(MonsterModel __instance, bool __state, ref Task __result)
    {
        if (__state)
            __result = TriggerAfterCompletedMove(__result, __instance);
    }

    private static async Task TriggerAfterCompletedMove(Task move, MonsterModel monster)
    {
        // A faulted or cancelled move does not complete an attack.
        await move;
        var enemy = monster.Creature;
        if (!enemy.IsAlive || NightmareService.GetNightmare(enemy) <= 0) return;
        ModEntry.Logger.Info($"Nightmare attack completed enemy={enemy.GetHashCode()}.");
        await NightmareService.TriggerNightmare(enemy);
    }
}



