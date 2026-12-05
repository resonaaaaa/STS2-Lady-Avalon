using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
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
        foreach (var card in draw.Cards.Where(DreamService.IsAsleep).ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) return;
            if (draw.Cards.Contains(card)) await DreamService.ReduceDream(card, 1);
        }

        if (CombatManager.Instance.IsOverOrEnding) return;
        var hand = PileType.Hand.GetPile(Owner);
        if (!hand.Cards.Any(DreamService.CanEnterDream)) return;

        var selected = await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), DreamService.CanEnterDream, this);
        if (!CombatManager.Instance.IsOverOrEnding && selected.SingleOrDefault() is { } target && hand.Cards.Contains(target))
            await DreamService.ApplyDream(target, 3);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
