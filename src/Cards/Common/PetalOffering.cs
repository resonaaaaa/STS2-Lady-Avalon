using LadyAvalon.Mechanics.Nightmare;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class PetalOffering : ModCardTemplate
{
    public const string DesignId = "C008";
    public PetalOffering() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C008_Petal Offering.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Nightmare", 5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.CombatState is not { } combat) return;
        // Night Bloom skips the transformation but leaves the Nightmare effect intact.
        if (!PetalService.IsGenerationBlocked(Owner))
        {
            var hand = PileType.Hand.GetPile(Owner);
            if (!hand.Cards.Any(card => !ReferenceEquals(card, this))) return;
            var selected = await CardSelectCmd.FromHand(choiceContext, Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 1), card => !ReferenceEquals(card, this), this);
            if (selected.SingleOrDefault() is not { } original || CombatManager.Instance.IsOverOrEnding) return;
            if (!await PetalService.TransformHandCardToPetal(Owner, original, this)) return;
        }

        foreach (var enemy in combat.Enemies.Where(enemy => enemy.IsAlive).ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            await NightmareService.ApplyNightmare(choiceContext, enemy,
                (int)DynamicVars["Nightmare"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Nightmare"].UpgradeValueBy(4);
}
