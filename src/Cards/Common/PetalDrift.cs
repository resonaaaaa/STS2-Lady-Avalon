using LadyAvalon.Mechanics.Petals;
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
public sealed class PetalDrift : ModCardTemplate
{
    public const string DesignId = "C019";
    public PetalDrift() : base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C019_Petal Drift.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Petal Drift requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (!CombatManager.Instance.IsOverOrEnding)
            await PetalService.AddPetalsToDiscard(Owner, 1, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
