using LadyAvalon.Mechanics.Shaping;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class HerosSilhouette : ModCardTemplate
{
    public const string DesignId = "C002";

    public HerosSilhouette() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C002_Hero's Silhouette.tres";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await ShapingService.GainTemporaryShaping(Owner, 2);
    }
}
