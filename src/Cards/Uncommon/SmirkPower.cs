using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

public abstract class SmirkPowerBase : ModPowerTemplate
{
    protected abstract int BlockPerCopy { get; }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S010_Smirk.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S010_Smirk.png";

    public override LocString Description
    {
        get
        {
            var description = base.Description;
            description.Add("TotalBlock", (decimal)Amount * BlockPerCopy);
            return description;
        }
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext,
        PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power is not NightmarePower || amount <= 0 || !ReferenceEquals(applier, Owner)) return;

        var copies = Amount;
        for (var i = 0; i < copies && Owner.IsAlive && !CombatManager.Instance.IsOverOrEnding; i++)
            await CreatureCmd.GainBlock(Owner, BlockPerCopy, ValueProp.Unpowered, null, false);
    }
}

[RegisterPower]
public sealed class SmirkPower : SmirkPowerBase
{
    protected override int BlockPerCopy => Smirk.BaseBlock;
}

[RegisterPower]
public sealed class SmirkPlusPower : SmirkPowerBase
{
    protected override int BlockPerCopy => Smirk.UpgradedBlock;
}
