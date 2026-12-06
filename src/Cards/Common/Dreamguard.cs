using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Dreamguard : ModCardTemplate
{
    public const string DesignId = "C013";
    public Dreamguard() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C013_Dreamguard.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Dreamguard requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .Targeting(target).WithHitCount(2).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (CombatManager.Instance.IsOverOrEnding) return;
        DreamguardPower.RetainDreamingHand(Owner);
        var power = await PowerCmd.Apply<DreamguardPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        if (power is not null && Owner.PlayerCombatState is { } combat)
            power.LastAppliedTurn = combat.TurnNumber;
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
