using LadyAvalon.Mechanics.Nightmare;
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
public sealed class WakeOfDread : ModCardTemplate
{
    public const string DesignId = "U018";
    public WakeOfDread() : base(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U018_Wake of Dread.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Wake of Dread requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (CombatManager.Instance.IsOverOrEnding || !target.IsAlive || target.Monster is not { } monster || monster.IntendsToAttack) return;
        var layers = NightmareService.GetNightmare(target);
        if (layers > 0) await NightmareService.ApplyNightmare(choiceContext, target, layers, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
