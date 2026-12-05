using LadyAvalon.Mechanics.Nightmare;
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

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class NightmareCascade : ModCardTemplate
{
    public const string DesignId = "U011";
    public NightmareCascade() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U011_Nightmare Cascade.png";
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new DynamicVar("CascadeDraw", 1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Nightmare Cascade requires an enemy target.");
        var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (target.IsAlive && !CombatManager.Instance.IsOverOrEnding)
        {
            var nightmare = NightmareFromAttack(attack.Results.SelectMany(hits => hits), target);
            await NightmareService.ApplyNightmare(choiceContext, target, nightmare, Owner.Creature, this);
        }
        if (!CombatManager.Instance.IsOverOrEnding)
            await CardPileCmd.Draw(choiceContext, (int)DynamicVars["CascadeDraw"].BaseValue, Owner);
    }

    internal static int NightmareFromAttack(IEnumerable<DamageResult> results, Creature target) =>
        results.Where(hit => ReferenceEquals(hit.Receiver, target))
            .Sum(hit => Math.Max(0, hit.UnblockedDamage - hit.OverkillDamage));

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["CascadeDraw"].UpgradeValueBy(1);
    }
}
