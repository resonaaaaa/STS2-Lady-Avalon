using System.Reflection;
using LadyAvalon;
using LadyAvalon.Cards.Ancient;
using LadyAvalon.Cards.Starter;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;

internal static class AncientCardChecks
{
    internal static IEnumerable<(string Name, bool Passed)> Run()
    {
        var invitation = new ParadiseInvitation();
        var daydreamer = new Daydreamer();
        foreach (var card in new CardModel[] { invitation, daydreamer })
        {
            card.AfterCreated();
            var register = card.GetType().GetCustomAttribute<RegisterCardAttribute>();
            yield return ($"{card.GetType().Name}: Ancient, not combat-generated, and registered outside the reward pool",
                card.Rarity == CardRarity.Ancient && !card.CanBeGeneratedInCombat &&
                register is not null &&
                card.GetType().GetCustomAttributesData().Single(a => a.AttributeType == typeof(RegisterCardAttribute))
                    .ConstructorArguments[0].Value is Type pool && pool == typeof(LadyAvalonRelicCardPool));
        }
        var filter = typeof(LadyAvalonRelicCardPool).GetMethod("FilterThroughEpochs",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        yield return ("Relic card pool exposes no unlocked reward, shop or transform candidates",
            typeof(LadyAvalonRelicCardPool).IsDefined(typeof(RegisterSharedCardPoolAttribute), false) &&
            !((IEnumerable<CardModel>)filter.Invoke(new LadyAvalonRelicCardPool(),
                [null, new CardModel[] { invitation, daydreamer }])!).Any());
        yield return ("Archaic Tooth maps Dream Invitation, while Dusty Tome maps Lady Avalon to Daydreamer",
            typeof(DreamInvitation).GetCustomAttribute<RegisterArchaicToothTranscendenceAttribute>()?.AncientCardType ==
                typeof(ParadiseInvitation) &&
            typeof(Daydreamer).GetCustomAttribute<RegisterDustyTomeCardAttribute>()?.CharacterType ==
                typeof(LadyAvalonCharacter) &&
            !typeof(ParadiseInvitation).IsDefined(typeof(RegisterDustyTomeCardAttribute), false));

        var choice = new CardSelectorPrefs(new LocString("cards", "TEST"), 0, 2) { RequireManualConfirmation = true };
        yield return ("Paradise Invitation is a zero-cost skill, blocks for 10 and accepts an optional multi-selection",
            invitation.Type == CardType.Skill && invitation.EnergyCost.GetWithModifiers(CostModifiers.All) == 0 &&
            invitation.DynamicVars.Block.BaseValue == 10 && choice.MinSelect == 0 && choice.MaxSelect == 2 &&
            CommonBatchChecks.Before(typeof(ParadiseInvitation), "OnPlay", "GainBlock", "FromHand") &&
            CommonBatchChecks.Before(typeof(ParadiseInvitation), "OnPlay", "FromHand", "ApplyDream"));
        _ = invitation.Keywords;
        NativeUpgrade.Apply(invitation);
        yield return ("Paradise Invitation upgrades to 15 Block at zero cost",
            invitation.DynamicVars.Block.BaseValue == 15 && invitation.EnergyCost.GetWithModifiers(CostModifiers.All) == 0);

        var initialKeywords = daydreamer.Keywords.Count;
        NativeUpgrade.Apply(daydreamer);
        yield return ("Daydreamer is a one-cost Power with Innate only after upgrade",
            initialKeywords == 0 && daydreamer.Type == CardType.Power &&
            daydreamer.EnergyCost.GetWithModifiers(CostModifiers.All) == 1 &&
            daydreamer.Keywords.SetEquals([CardKeyword.Innate]));
        yield return ("Daydreamer surcharge is paid before the native play wrapper wakes the card",
            new DaydreamerPower().StackType == PowerStackType.Single &&
            CommonBatchChecks.Before(typeof(PlayCardAction), "ExecuteAction", "SpendResources", "OnPlayWrapper") &&
            CommonBatchChecks.Before(typeof(CardModel), "OnPlayWrapper", "BeforeCardPlayed", "OnPlay") &&
            CommonBatchChecks.Before(typeof(DaydreamerPower), "BeforeCardPlayed", "set_CapturedXValue", "AwakenDream"));
    }
}
