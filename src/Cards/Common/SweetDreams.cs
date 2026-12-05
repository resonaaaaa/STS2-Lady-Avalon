using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class SweetDreams : ModCardTemplate, IDreamApplyingCard
{
    public const string DesignId = "C005";
    public SweetDreams() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C005_Sweet Dreams.tres";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var draw = PileType.Draw.GetPile(Owner);
        if (!draw.Cards.Any(DreamService.CanEnterDream)) return;
        var selection = await CardSelectCmd.FromCombatPile(choiceContext, draw, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), DreamService.CanEnterDream);
        var target = selection.SingleOrDefault();
        if (target is not null && draw.Cards.Contains(target)) await DreamService.ApplyDream(target, 3);
    }
}
