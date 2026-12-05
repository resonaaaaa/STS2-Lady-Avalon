using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class KickThemWhileDown : ModCardTemplate
{
    public const string DesignId = "U023";
    public KickThemWhileDown() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U023_Kick Them While Down.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Vulnerable", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.CombatState is not { } combat) return;
        foreach (var enemy in combat.Enemies.ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            if (enemy.IsAlive && NightmareService.GetNightmare(enemy) > 0)
                await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, DynamicVars["Vulnerable"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Vulnerable"].UpgradeValueBy(1);
}
