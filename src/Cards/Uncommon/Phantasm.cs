using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using STS2RitsuLib;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Utils;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Phantasm : ModCardTemplate
{
    public const string DesignId = "U009";
    private static readonly SavedAttachedState<CardModel, bool> TemporaryEthereal =
        new("LadyAvalonPhantasmEthereal", () => false);
    private static IDisposable? _turnEndSubscription;

    public Phantasm() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U009_Phantasm.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    internal static void Initialize()
    {
        _turnEndSubscription ??= RitsuLibFramework.SubscribeLifecycle<SideTurnEndedEvent>(ClearTemporaryEthereal);
    }

    internal static bool IsAttackCandidate(CardModel card) =>
        card.Type == CardType.Attack && card.Rarity != CardRarity.Token;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hand = PileType.Hand.GetPile(Owner);
        if (!hand.Cards.Any(PetalIdentity.IsPetal) || Owner.Creature.CombatState is not { } combat) return;

        var candidates = ModelDb.CardPool<LadyAvalonCardPool>().AllCards.Where(IsAttackCandidate)
            .OrderBy(card => card.Id.ToString(), StringComparer.Ordinal).ToArray();
        if (candidates.Length == 0) return;

        var selection = await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), PetalIdentity.IsPetal, this);
        var petal = selection.SingleOrDefault();
        if (petal is null || !hand.Cards.Contains(petal) || CombatManager.Instance.IsOverOrEnding) return;

        var model = combat.RunState.Rng.CombatCardGeneration.NextItem(candidates);
        if (model is null) return;

        var replacement = combat.CreateCard(model, Owner);
        if (IsUpgraded && replacement.IsUpgradable)
            CardCmd.Upgrade(replacement, CardPreviewStyle.None);

        replacement.EnergyCost.SetThisTurn(0, reduceOnly: false);
        if (!replacement.Keywords.Contains(CardKeyword.Ethereal))
        {
            CardCmd.ApplyKeyword(replacement, CardKeyword.Ethereal);
            TemporaryEthereal.Set(replacement, true);
        }

        // Use the normal combat generation command so other effects can see the new attack.
        await CardPileCmd.RemoveFromCombat(petal);
        if (!hand.Cards.Contains(petal) && !CombatManager.Instance.IsOverOrEnding)
            await CardPileCmd.AddGeneratedCardToCombat(replacement, PileType.Hand, Owner);
    }

    private static void ClearTemporaryEthereal(SideTurnEndedEvent evt)
    {
        if (evt.Side != CombatSide.Player) return;
        var participants = evt.Participants ?? evt.CombatState.Players.Select(player => player.Creature).ToArray();
        foreach (var creature in participants)
        {
            var state = creature.Player?.PlayerCombatState;
            if (state is null) continue;
            foreach (var card in state.AllCards.Where(card => TemporaryEthereal.GetValueOrDefault(card)).ToArray())
            {
                TemporaryEthereal.Remove(card);
                card.RemoveKeyword(CardKeyword.Ethereal);
            }
        }
    }
}
