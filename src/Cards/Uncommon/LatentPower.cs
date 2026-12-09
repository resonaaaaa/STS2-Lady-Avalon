using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class LatentPower : ModCardTemplate
{
    public const string DesignId = "U017";
    public LatentPower() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U017_Latent Power.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(15, ValueProp.Move), new DynamicVar("NextTurnDraw", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Latent Power requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);

        if (!CombatManager.Instance.IsOverOrEnding)
            await PowerCmd.Apply<DrawCardsNextTurnPower>(choiceContext, Owner.Creature,
                DynamicVars["NextTurnDraw"].BaseValue, Owner.Creature, this);
    }

    internal void AfterAwakening()
    {
        EnergyCost.AddThisCombat(-1, reduceOnly: true);
        InvokeEnergyCostChanged();
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
