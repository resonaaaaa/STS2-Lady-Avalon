using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class TheFinalBloom : ModCardTemplate
{
    public const string DesignId = "R005";
    public TheFinalBloom() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R005_The Final Bloom.png";
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(30), new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) =>
        {
            if (!card.IsMutable || card.Owner?.PlayerCombatState is null) return 0;
            var petals = PileType.Exhaust.GetPile(card.Owner).Cards.Count(PetalIdentity.IsPetal);
            var baseline = card.DynamicVars["CalculationBase"].BaseValue;
            return ScaleDamage(baseline, petals) - baseline;
        })
    ];

    internal static decimal ScaleDamage(decimal baseline, int petals)
    {
        var damage = baseline;
        for (var groups = petals / 10; groups > 0; groups--)
        {
            // Damage previews and the native HP model use 32-bit integers.
            if (damage > int.MaxValue / 2m) return int.MaxValue;
            damage *= 2;
        }
        return damage;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("The Final Bloom requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars["CalculationBase"].UpgradeValueBy(10);
}
