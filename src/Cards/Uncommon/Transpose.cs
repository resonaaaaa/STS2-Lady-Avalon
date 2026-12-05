using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Random;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Transpose : ModCardTemplate
{
    public const string DesignId = "U034";
    public Transpose() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U034_Transpose.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("SampleSize", 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.CombatState is not { } combat) return;
        var hand = PileType.Hand.GetPile(Owner);
        var draw = PileType.Draw.GetPile(Owner);
        if (draw.Cards.Count == 0 || !hand.Cards.Any(DreamService.IsAsleep)) return;

        var selectedHand = await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), DreamService.IsAsleep, this);
        if (CombatManager.Instance.IsOverOrEnding || selectedHand.SingleOrDefault() is not { } outgoing ||
            !hand.Cards.Contains(outgoing) || !DreamService.IsAsleep(outgoing)) return;

        var options = SampleDrawPile(draw.Cards, combat.RunState.Rng.CombatCardSelection,
            (int)DynamicVars["SampleSize"].BaseValue);
        if (options.Count == 0) return;
        var prompt = new LocString("cards", Id.Entry + ".drawSelectionScreenPrompt");
        var selectedDraw = await CardSelectCmd.FromSimpleGrid(choiceContext, options, Owner, new CardSelectorPrefs(prompt, 1));
        if (CombatManager.Instance.IsOverOrEnding || selectedDraw.SingleOrDefault() is not { } incoming ||
            !hand.Cards.Contains(outgoing) || !draw.Cards.Contains(incoming)) return;

        var handIndex = hand.Cards.ToList().IndexOf(outgoing);
        var drawIndex = draw.Cards.ToList().IndexOf(incoming);
        var moved = await CardPileCmd.Add(outgoing, PileType.Draw, CardPilePosition.Bottom, this);
        if (!moved.success || !draw.Cards.Contains(outgoing) || CombatManager.Instance.IsOverOrEnding) return;

        var received = await CardPileCmd.Add(incoming, PileType.Hand, CardPilePosition.Bottom, this);
        if (!received.success || !hand.Cards.Contains(incoming))
        {
            if (!CombatManager.Instance.IsOverOrEnding)
            {
                if (received.success && !draw.Cards.Contains(incoming))
                {
                    await CardPileCmd.Add(incoming, PileType.Draw, CardPilePosition.Bottom, this);
                    MoveToSlot(draw, incoming, drawIndex);
                }
                await CardPileCmd.Add(outgoing, PileType.Hand, CardPilePosition.Bottom, this);
                MoveToSlot(hand, outgoing, handIndex);
                RefreshHandSlot(outgoing);
            }
            return;
        }

        MoveToSlot(draw, outgoing, drawIndex);
        MoveToSlot(hand, incoming, handIndex);
        RefreshHandSlot(incoming);
    }

    internal static IReadOnlyList<CardModel> SampleDrawPile(IReadOnlyList<CardModel> pile, Rng rng, int count)
    {
        if (pile.Count <= count) return pile.ToArray();

        var remaining = pile.ToList();
        var options = new CardModel[count];
        for (var i = 0; i < options.Length; i++)
        {
            var index = rng.NextInt(remaining.Count);
            options[i] = remaining[index];
            remaining.RemoveAt(index);
        }
        return options;
    }

    private static void MoveToSlot(CardPile pile, CardModel card, int index)
    {
        var current = pile.Cards.ToList().IndexOf(card);
        if (current < 0 || current == index) return;

        // The native move already delivered its gameplay and UI events. Only reorder within the same pile.
        pile.RemoveInternal(card, silent: true);
        pile.AddInternal(card, Math.Min(index, pile.Cards.Count), silent: true);
    }

    private static void RefreshHandSlot(CardModel card)
    {
        var hand = NPlayerHand.Instance;
        if (hand?.GetCardHolder(card) is not { } holder || holder.GetParent() is not { } parent) return;

        var childIndex = hand.GetHandInsertIndex(card);
        if (childIndex < 0) return;
        parent.MoveChild(holder, Math.Min(childIndex, parent.GetChildCount() - 1));
        hand.RefreshLayout();
    }

    protected override void OnUpgrade() => DynamicVars["SampleSize"].UpgradeValueBy(2);
}
