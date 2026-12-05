using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class DaylongDreadPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S016_Daylong Dread.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S016_Daylong Dread.png";

    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power, Creature giver, decimal amount,
        Creature? target, CardModel? cardSource) =>
        power is NightmarePower && amount > 0 && ReferenceEquals(giver, Owner) ? Amount : 0;
}
