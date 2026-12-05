using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using LadyAvalon.Mechanics.Petals;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class PetalStrike : ModCardTemplate
{
    public const string DesignId = "C011";
    public PetalStrike() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C011_Petal Strike.tres";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move)];

    public static int CountEnemiesHit(IEnumerable<DamageResult> hits) =>
        hits.Select(hit => hit.OriginalTarget).Distinct().Count();

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.CombatState is not { } combat) return;
        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(combat)
            .WithHitFx("vfx/vfx_attack_slash", null, null)
            .Execute(choiceContext);

        if (CombatManager.Instance.IsOverOrEnding) return;

        var enemiesHit = CountEnemiesHit(attack.Results.SelectMany(hits => hits));
        if (enemiesHit > 0)
            await PetalService.AddPetalsToHand(Owner, enemiesHit, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
