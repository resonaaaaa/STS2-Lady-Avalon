using MegaCrit.Sts2.Core.Entities.Relics;
using STS2RitsuLib.Interop.AutoRegistration;

namespace LadyAvalon.Relics;

[RegisterRelic(typeof(LadyAvalonRelicPool))]
public sealed class StaffOfAvalon : ShapingStaff
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    protected override string IconName => "relic_02";
    protected override int StartingShaping => 5;
}
