using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Pursuit : ModCardTemplate
{
    public const string DesignId = "U035";
    public Pursuit() : base(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U035_Pursuit.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Pursuit requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (!target.IsAlive || CombatManager.Instance.IsOverOrEnding) return;

        var nightmare = NightmareService.GetNightmare(target);
        if (nightmare <= 0) return;

        var applier = Owner.Creature;
        var previousAmount = target.Powers.OfType<PursuitPower>()
            .FirstOrDefault(power => ReferenceEquals(power.Applier, applier))?.Amount ?? 0;
        var pending = await PowerCmd.Apply<PursuitPower>(choiceContext, target, nightmare, applier, this);
        if (pending is not null && Owner.PlayerCombatState is { } combat)
            pending.RecordApplication(combat.TurnNumber, pending.Amount - previousAmount);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
