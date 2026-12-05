using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Ancient;

[RegisterCard(typeof(LadyAvalonRelicCardPool))]
public sealed class ParadiseInvitation : ModCardTemplate, IDreamApplyingCard
{
    public const string DesignId = "ANCIENT-01";
    public ParadiseInvitation() : base(0, CardType.Skill, CardRarity.Ancient, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/ANCIENT-01_Paradise Invitation.tres";
    public override bool GainsBlock => true;
    public override bool CanBeGeneratedInCombat => false;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(10, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay, false);
        if (CombatManager.Instance.IsOverOrEnding) return;

        var hand = PileType.Hand.GetPile(Owner);
        var max = Math.Min(2, hand.Cards.Count(DreamService.CanEnterDream));
        if (max == 0) return;

        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 0, max) { RequireManualConfirmation = true };
        var selected = await CardSelectCmd.FromHand(choiceContext, Owner, prefs, DreamService.CanEnterDream, this);
        foreach (var card in selected.ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            if (hand.Cards.Contains(card))
                await DreamService.ApplyDream(card, 3);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(5);
}
