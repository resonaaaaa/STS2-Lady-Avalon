using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Mechanics.Shaping;

[RegisterPower]
public sealed class TemporaryShapingDisplayPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S002_Temporary Shaping.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S002_Temporary Shaping.png";
}
