
using System.Reflection;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Interop;
using LadyAvalon.Mechanics.Shaping;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Nightmare;

namespace LadyAvalon;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public const string ModId = "LadyAvalon";

    public static Logger Logger { get; private set; } = null!;

    public static void Initialize()
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Initialize the RitsuLib logger.
        Logger = RitsuLibFramework.CreateLogger(ModId);

        // Register this assembly for RitsuLib type discovery.
        ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);

        DreamService.Initialize();
        DreamAwakeningHistory.Register();
        AwakeningBonus.Register();
        Cards.Rare.DreamEater.Initialize();
        Cards.Common.PetalEdge.Initialize();
        Cards.Uncommon.Dreadmark.Register();
        Cards.Uncommon.Phantasm.Initialize();
        Cards.Uncommon.LucidAwakeningPower.Initialize();
        Relics.TinyPottedPlant.Initialize();
        ShapingService.Register();
        ShapingHooks.Register();
        DreamHooks.Register();
        NightmareHooks.Register();
        RitsuLibFramework.RegisterCardOnPlayHookListener(new DreamSettlement());

        Logger.Info("Lady Avalon initialized.");
    }
}




