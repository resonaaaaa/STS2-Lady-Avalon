using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Dreamflower : ModCardTemplate, IDreamApplyingCard
{
    public const string DesignId = "U013";
    public Dreamflower() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U013_Dreamflower.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Petals", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hand = PileType.Hand.GetPile(Owner);
        if (hand.Cards.Any(DreamService.CanEnterDream))
        {
            var selection = await CardSelectCmd.FromHand(choiceContext, Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 1), DreamService.CanEnterDream, this);
            var target = selection.SingleOrDefault();
            if (target is not null && hand.Cards.Contains(target) &&
                await DreamService.ApplyDream(target, 2, choiceContext) &&
                !target.Keywords.Contains(CardKeyword.Retain))
                CardCmd.ApplyKeyword(target, CardKeyword.Retain);
        }

        if (CombatManager.Instance.IsOverOrEnding) return;
        await PetalService.AddPetalsToHand(Owner, (int)DynamicVars["Petals"].BaseValue, this);
    }

    protected override void OnUpgrade() => DynamicVars["Petals"].UpgradeValueBy(1);
}
