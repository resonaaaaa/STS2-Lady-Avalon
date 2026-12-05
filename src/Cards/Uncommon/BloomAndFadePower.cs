using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class BloomAndFadePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S009_Bloom and Fade.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S009_Bloom and Fade.png";

    internal Task<int> AfterFirstFallingFlower(Player player) => PetalService.AddPetalsToHand(player, Amount, this);
}
