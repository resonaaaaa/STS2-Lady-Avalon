using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Rejuvenation : ModCardTemplate
{
    public const string DesignId = "C010";
    public Rejuvenation() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C010_Rejuvenation.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DiscardLimit", 3)];

    protected override void OnUpgrade() => DynamicVars["DiscardLimit"].UpgradeValueBy(1);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hand = PileType.Hand.GetPile(Owner);
        var max = Math.Min((int)DynamicVars["DiscardLimit"].BaseValue, hand.Cards.Count(card => !ReferenceEquals(card, this)));
        if (max == 0) return;

        var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 0, max) { RequireManualConfirmation = true };
        var selected = (await CardSelectCmd.FromHand(choiceContext, Owner, prefs,
            card => !ReferenceEquals(card, this), this)).Where(hand.Cards.Contains).ToArray();
        if (selected.Length == 0 || CombatManager.Instance.IsOverOrEnding) return;

        var history = CombatManager.Instance.History;
        var before = history.Entries.Count();
        await CardCmd.Discard(choiceContext, selected);
        // Sly and other discard effects can move cards after the game records the discard.
        var discarded = history.Entries.Skip(before).OfType<CardDiscardedEntry>()
            .Select(entry => entry.Card)
            .Where(discardedCard => selected.Any(card => ReferenceEquals(card, discardedCard)))
            .Distinct(ReferenceEqualityComparer.Instance).Count();
        if (discarded > 0 && !CombatManager.Instance.IsOverOrEnding)
            await PetalService.AddPetalsToHand(Owner, discarded, this);
    }
}
