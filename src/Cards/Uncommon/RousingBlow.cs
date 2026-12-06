using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class RousingBlow : ModCardTemplate
{
    public const string DesignId = "U007";

    public RousingBlow() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U007_Rousing Blow.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(11, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.CombatState is not { } combat) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(combat)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
    }

    internal void AfterAwakening()
    {
        EnergyCost.SetThisCombat(0, reduceOnly: true);
        InvokeEnergyCostChanged();
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
