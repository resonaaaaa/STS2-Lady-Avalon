using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class ImaginaryGarden : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "R001";
    public ImaginaryGarden() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R001_Imaginary Garden.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var consumed = await FallingFlowerService.ResolveForCard(Owner, choiceContext, this, cardPlay);
        if (consumed == 0 || CombatManager.Instance.IsOverOrEnding) return;

        var hand = PileType.Hand.GetPile(Owner);
        var pool = Owner.Character.CardPool
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(card => !IsUpgraded || card.IsUpgradable).ToArray();
        for (var i = 0; i < consumed && !CombatManager.Instance.IsOverOrEnding &&
            hand.Cards.Count < CardPile.MaxCardsInHand; i++)
        {
            var generated = CardFactory.GetForCombat(Owner, pool, 1, Owner.RunState.Rng.CombatCardGeneration)
                .SingleOrDefault();
            if (generated is null) break;
            if (IsUpgraded) CardCmd.Upgrade(generated, CardPreviewStyle.None);
            await CardPileCmd.AddGeneratedCardToCombat(generated, PileType.Hand, Owner);
        }
    }
}
