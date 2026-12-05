using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterPower]
public sealed class LingeringDreadPower : ModPowerTemplate
{
    internal static int ReappliedLayers(int triggeredLayers) => triggeredLayers / 2;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S019_Lingering Dread.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S019_Lingering Dread.png";
}
