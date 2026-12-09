using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Ancient;

[RegisterCard(typeof(LadyAvalonRelicCardPool))]
public sealed class ParadiseInvitation : ModCardTemplate
{
    public const string DesignId = "ANCIENT-01";
    public ParadiseInvitation() : base(0, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/ANCIENT-01_Nightmare Sneer.tres";
    public override bool CanBeGeneratedInCombat => false;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(15, ValueProp.Move), new DynamicVar("Nightmare", 20)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Nightmare Sneer requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (target.IsAlive && !CombatManager.Instance.IsOverOrEnding)
            await NightmareService.ApplyNightmare(choiceContext, target,
                (int)DynamicVars["Nightmare"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
        DynamicVars["Nightmare"].UpgradeValueBy(5);
    }
}
