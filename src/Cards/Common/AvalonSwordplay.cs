using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class AvalonSwordplay : ModCardTemplate
{
    public const string DesignId = "C020";
    public AvalonSwordplay() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C020_Avalon Swordplay.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12, ValueProp.Move)];
    public static Creature[] OtherTargets(IEnumerable<Creature> enemies, Creature primary) =>
        enemies.Where(c => c.IsAlive && !ReferenceEquals(c, primary)).ToArray();
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var primary = cardPlay.Target ?? throw new InvalidOperationException("Avalon Swordplay requires an enemy target.");
        var combat = Owner.Creature.CombatState!;
        var damage = DynamicVars.Damage.BaseValue;
        await DamageCmd.Attack(damage).FromCard(this, cardPlay).Targeting(primary)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (CombatManager.Instance.IsOverOrEnding) return;
        var others = OtherTargets(combat.HittableEnemies, primary);
        if (others.Length == 0) return;
        var secondary = combat.RunState.Rng.CombatTargets.NextItem(others);
        if (secondary is null) return;
        await DamageCmd.Attack(damage).FromCard(this, cardPlay).Targeting(secondary)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
