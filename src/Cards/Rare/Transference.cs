using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Transference : ModCardTemplate
{
    public const string DesignId = "R010";
    public Transference() : base(1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R010_Transference.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("SpreadMultiplier", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Transference requires an enemy target.");
        if (Owner.Creature.CombatState is not { } combat) return;
        var result = await NightmareService.TriggerNightmare(target);
        if (result is not { RemovedLayers: > 0 } triggered || CombatManager.Instance.IsOverOrEnding) return;

        var amount = checked(triggered.RemovedLayers * (int)DynamicVars["SpreadMultiplier"].BaseValue);
        foreach (var enemy in combat.Enemies.Where(enemy => enemy.IsAlive && !ReferenceEquals(enemy, target)).ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            await NightmareService.ApplyNightmare(choiceContext, enemy, amount, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["SpreadMultiplier"].UpgradeValueBy(1);
}
