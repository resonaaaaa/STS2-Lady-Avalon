using MegaCrit.Sts2.Core.Entities.Relics;
using STS2RitsuLib.Interop.AutoRegistration;
using LadyAvalon.Mechanics.Shaping;

namespace LadyAvalon.Relics;

[RegisterRelic(typeof(LadyAvalonRelicPool))]
[RegisterTouchOfOrobasRefinement(typeof(StaffOfAvalon))]
public sealed class FlowerWand : ShapingStaff
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override string IconName => "flower_wand";
    protected override int StartingShaping => 3;
}

public abstract class ShapingStaff : AvalonRelic
{
    protected abstract int StartingShaping { get; }
    public override async Task BeforeCombatStart()
    {
        await ShapingService.GainPermanentShaping(Owner, StartingShaping);
        ModEntry.Logger.Info($"{Id.Entry} granted {StartingShaping} permanent Shaping; total={ShapingService.GetTotalShaping(Owner)}.");
    }
}
