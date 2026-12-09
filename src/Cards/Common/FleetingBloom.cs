using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class FleetingBloom : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "C007";
    public FleetingBloom() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C007_Fleeting Bloom.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(11, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Fleeting Bloom requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (CombatManager.Instance.IsOverOrEnding) return;

        var consumed = await FallingFlowerService.ResolveForCard(Owner, choiceContext, this, cardPlay);
        if (consumed >= 2 && !CombatManager.Instance.IsOverOrEnding)
            await PlayerCmd.GainEnergy(1, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
