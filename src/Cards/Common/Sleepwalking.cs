using LadyAvalon.Mechanics.Dream;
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
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new DynamicVar("Nightmare", 4), new DynamicVar("AwakeningDraw", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = Owner.Creature.CombatState!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(combat).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (!CombatManager.Instance.IsOverOrEnding)
        {
            foreach (var enemy in combat.Enemies.Where(c => c.IsAlive).ToArray())
                await NightmareService.ApplyNightmare(choiceContext, enemy,
                    (int)DynamicVars["Nightmare"].BaseValue, Owner.Creature, this);
        }

        if (!AwakeningBonus.IsReady(this)) return;
        if (!CombatManager.Instance.IsOverOrEnding)
            await CardPileCmd.Draw(choiceContext, (int)DynamicVars["AwakeningDraw"].BaseValue, Owner);
        AwakeningBonus.Consume(this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(1);
        DynamicVars["Nightmare"].UpgradeValueBy(2);
        DynamicVars["AwakeningDraw"].UpgradeValueBy(1);
    }
}
