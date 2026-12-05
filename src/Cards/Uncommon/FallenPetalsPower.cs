using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

public abstract class FallenPetalsPowerBase : ModPowerTemplate
{
    protected abstract int DamagePerCopy { get; }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S011_Fallen Petals.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S011_Fallen Petals.png";

    public override LocString Description
    {
        get
        {
            var description = base.Description;
            description.Add("TotalDamage", (decimal)Amount * DamagePerCopy);
            return description;
        }
    }

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) ||
            Owner.Player is not { } player || Owner.CombatState is not { } combat ||
            !PileType.Hand.GetPile(player).Cards.Any(PetalIdentity.IsPetal)) return;

        var copies = Amount;
        for (var i = 0; i < copies && !CombatManager.Instance.IsOverOrEnding; i++)
        {
            var enemies = combat.Enemies.Where(enemy => enemy.IsAlive).ToArray();
            if (enemies.Length == 0) break;
            await CreatureCmd.Damage(choiceContext, enemies, DamagePerCopy, ValueProp.Unpowered, Owner);
        }
    }
}

[RegisterPower]
public sealed class FallenPetalsPower : FallenPetalsPowerBase
{
    protected override int DamagePerCopy => FallenPetals.BaseDamage;
}

[RegisterPower]
public sealed class FallenPetalsPlusPower : FallenPetalsPowerBase
{
    protected override int DamagePerCopy => FallenPetals.UpgradedDamage;
}
