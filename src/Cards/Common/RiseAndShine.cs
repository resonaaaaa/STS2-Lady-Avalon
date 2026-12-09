using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class RiseAndShine : ModCardTemplate
{
    public const string DesignId = "C003";

    public RiseAndShine() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C003_Rise and Shine.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("DrawCount", 1), new DynamicVar("DreamReduction", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!PileType.Hand.GetPile(Owner).Cards.Any(DreamService.IsAsleep))
            return;

        var selection = await CardSelectCmd.FromHand(
            choiceContext, Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1),
            DreamService.IsAsleep, this);
        var target = selection.SingleOrDefault();
        if (target is null || !await DreamService.ReduceDream(target, (int)DynamicVars["DreamReduction"].BaseValue, choiceContext: choiceContext))
            return;

        if (!CombatManager.Instance.IsOverOrEnding)
            await CardPileCmd.Draw(choiceContext, DynamicVars["DrawCount"].BaseValue, Owner);
        if (!CombatManager.Instance.IsOverOrEnding)
            await PlayerCmd.GainEnergy(1, Owner);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
