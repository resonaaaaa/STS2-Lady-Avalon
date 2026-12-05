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
public sealed class Cultivation : ModCardTemplate
{
    public const string DesignId = "U022";
    public Cultivation() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U022_Cultivation.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Cultivation requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (CombatManager.Instance.IsOverOrEnding) return;

        var creature = Owner.Creature;
        var alreadyGrowing = creature.Powers.OfType<CultivationPower>().Any();
        var power = await PowerCmd.Apply<CultivationPower>(choiceContext, creature, 2, creature, this);
        if (!alreadyGrowing && power is not null && Owner.PlayerCombatState is { } combat)
            power.QueuedTurn = combat.TurnNumber;
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
