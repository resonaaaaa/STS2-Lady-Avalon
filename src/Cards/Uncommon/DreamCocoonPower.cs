using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class DreamCocoonPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S012_Dream Cocoon.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S012_Dream Cocoon.png";

    internal async Task AfterDreamApplied()
    {
        if (!Owner.IsAlive || Amount <= 0 || CombatManager.Instance.IsOverOrEnding) return;

        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null, false);
    }
}
