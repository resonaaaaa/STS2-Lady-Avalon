using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Cards.DynamicVars;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class ThousandfoldAwakening : ModCardTemplate
{
    public const string DesignId = "R003";
    public ThousandfoldAwakening() : base(0, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R003_Thousandfold Awakening.png";
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7, ValueProp.Move),
        new ComputedDynamicVar("AttackCount", 1, static card => AttackCount(
            card is { IsMutable: true } ? card.Owner?.Creature.CombatState : null), null)
    ];

    private static int AttackCount(ICombatState? combat) =>
        combat is null ? 1 : checked(1 + DreamAwakeningHistory.GetCount(combat));

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.CombatState is not { } combat) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(combat).WithHitCount(AttackCount(combat))
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
