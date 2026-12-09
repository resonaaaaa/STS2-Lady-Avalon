using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class FleetingReveriePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S015_Fleeting Reverie.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S015_Fleeting Reverie.png";

    public override async Task AfterShuffle(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner) || CombatManager.Instance.IsOverOrEnding) return;

        var draw = PileType.Draw.GetPile(player);
        var hand = PileType.Hand.GetPile(player);
        var copies = Amount;
        var prompt = new LocString("powers", Id.Entry + ".selectionScreenPrompt");
        for (var i = 0; i < copies && !CombatManager.Instance.IsOverOrEnding; i++)
        {
            if (hand.Cards.Count >= CardPile.MaxCardsInHand || !draw.Cards.Any(DreamService.IsAsleep)) break;
            var selected = await CardSelectCmd.FromCombatPile(choiceContext, draw, player,
                new CardSelectorPrefs(prompt, 1), DreamService.IsAsleep);
            if (CombatManager.Instance.IsOverOrEnding || selected.SingleOrDefault() is not { } card ||
                !draw.Cards.Contains(card) || !await DreamService.AwakenDream(card, choiceContext)) break;

            if (!CombatManager.Instance.IsOverOrEnding && draw.Cards.Contains(card) &&
                hand.Cards.Count < CardPile.MaxCardsInHand)
                await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}
