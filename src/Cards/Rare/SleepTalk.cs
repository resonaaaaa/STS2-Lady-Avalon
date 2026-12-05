using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class SleepTalk : ModCardTemplate
{
    public const string DesignId = "R014";
    public SleepTalk() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R014_Sleep Talk.png";
    internal long DreamBonusMultiplier => (long)DynamicVars["DreamMultiplier"].BaseValue;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(12, ValueProp.Move), new DynamicVar("DreamMultiplier", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Sleep Talk requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["DreamMultiplier"].UpgradeValueBy(1);
    }
}
