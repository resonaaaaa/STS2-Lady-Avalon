using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Dreamtide : ModCardTemplate, IDreamApplyingCard
{
    public const string DesignId = "U030";
    public Dreamtide() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U030_Dreamtide.png";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var draw = PileType.Draw.GetPile(Owner);
        if (draw.Cards.Any(DreamService.IsAsleep))
        {
            var prompt = new LocString("cards", Id.Entry + ".drawSelectionScreenPrompt");
            var selection = await CardSelectCmd.FromCombatPile(choiceContext, draw, Owner,
                new CardSelectorPrefs(prompt, 1), DreamService.IsAsleep);
            if (!CombatManager.Instance.IsOverOrEnding &&
                selection.SingleOrDefault() is { } card && draw.Cards.Contains(card))
                await DreamService.AwakenDream(card, choiceContext);
        }

        if (CombatManager.Instance.IsOverOrEnding) return;
        var hand = PileType.Hand.GetPile(Owner);
        if (!hand.Cards.Any(DreamService.CanEnterDream)) return;

        var selected = await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), DreamService.CanEnterDream, this);
        if (!CombatManager.Instance.IsOverOrEnding && selected.SingleOrDefault() is { } target && hand.Cards.Contains(target))
            await DreamService.ApplyDream(target, 3, choiceContext);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
