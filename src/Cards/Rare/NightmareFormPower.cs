using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterPower]
public sealed class NightmareFormPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S018_Nightmare Form.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S018_Nightmare Form.png";
}
