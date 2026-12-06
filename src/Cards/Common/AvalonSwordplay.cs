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
public sealed class AvalonSwordplay : ModCardTemplate
{
    public const string DesignId = "C020";
    public AvalonSwordplay() : base(2, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C020_Avalon Swordplay.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(11, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.CombatState is not { } combat) return;

        for (var hit = 0; hit < 2 && !CombatManager.Instance.IsOverOrEnding; hit++)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
                .TargetingRandomOpponents(combat)
                .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        }
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
