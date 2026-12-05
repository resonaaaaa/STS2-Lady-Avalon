using LadyAvalon.Mechanics.Dream;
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
public sealed class GentleWake : ModCardTemplate
{
    public const string DesignId = "C016";
    public GentleWake() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C016_Gentle Wake.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DreamReduction", 2)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var draw = PileType.Draw.GetPile(Owner);
        if (!draw.Cards.Any(DreamService.IsAsleep)) return;
        var selection = await CardSelectCmd.FromCombatPile(choiceContext, draw, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), DreamService.IsAsleep);
        var target = selection.SingleOrDefault();
        if (target is null || !draw.Cards.Contains(target)) return;
        if (await DreamService.ReduceDream(target, (int)DynamicVars["DreamReduction"].BaseValue) &&
            !CombatManager.Instance.IsOverOrEnding && draw.Cards.Contains(target))
            await CardPileCmd.Add(target, PileType.Hand);
    }
    protected override void OnUpgrade() => DynamicVars["DreamReduction"].UpgradeValueBy(1);
}
