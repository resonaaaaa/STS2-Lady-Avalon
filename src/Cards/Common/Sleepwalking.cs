using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Sleepwalking : ModCardTemplate
{
    public const string DesignId = "C004";
    public Sleepwalking() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C004_Sleepwalking.tres";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new DynamicVar("Nightmare", 6), new DynamicVar("DrawCount", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.CombatState is not { } combat) return;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(combat).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        foreach (var enemy in combat.Enemies.Where(enemy => enemy.IsAlive).ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) return;
            await NightmareService.ApplyNightmare(choiceContext, enemy,
                (int)DynamicVars["Nightmare"].BaseValue, Owner.Creature, this);
        }

        if (!CombatManager.Instance.IsOverOrEnding)
            await CardPileCmd.Draw(choiceContext, DynamicVars["DrawCount"].BaseValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Nightmare"].UpgradeValueBy(2);
        DynamicVars["DrawCount"].UpgradeValueBy(1);
    }
}
