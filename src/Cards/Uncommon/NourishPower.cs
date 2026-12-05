using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class NourishPower : ModPowerTemplate
{
    internal const int PetalsRequired = 6;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S014_Nourish.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S014_Nourish.png";
}
