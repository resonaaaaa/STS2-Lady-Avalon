using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Mechanics.Nightmare;

[RegisterPower]
public sealed class NightmarePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    // Temporary Nightmare icon; replace this asset when final art is available.
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S003_Nightmare.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S003_Nightmare.png";
}
