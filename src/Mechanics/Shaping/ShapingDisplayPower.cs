using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Mechanics.Shaping;

// Presentation only. ShapingService's two secondary resources remain authoritative.
[RegisterPower]
public sealed class ShapingDisplayPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override LocString Description
    {
        get
        {
            var shaping = IsMutable && Owner.Player is { } player
                ? ShapingService.GetTotalShaping(player)
                : Amount;
            var description = base.Description;
            description.Add("DamagePerDream", 2m * shaping);
            description.Add("BlockPerDream", (decimal)shaping);
            return description;
        }
    }

    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S001_Shaping.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S001_Shaping.png";
}


