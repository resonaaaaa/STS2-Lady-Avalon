using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class DeepSlumber : ModCardTemplate, IDreamApplyingCard
{
    public const string DesignId = "U014";
    public DeepSlumber() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U014_Deep Slumber.png";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var draw = PileType.Draw.GetPile(Owner);
        if (!draw.Cards.Any(DreamService.CanEnterDream)) return;

        var selection = await CardSelectCmd.FromCombatPile(choiceContext, draw, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), DreamService.CanEnterDream);
        var target = selection.SingleOrDefault();
        if (target is not null && draw.Cards.Contains(target))
            await DreamService.ApplyDream(target, 5, choiceContext);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
