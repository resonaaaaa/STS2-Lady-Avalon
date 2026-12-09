using System.Reflection;
using LadyAvalon;
using LadyAvalon.Cards.Ancient;
using LadyAvalon.Cards.Starter;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions;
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
        yield return ("Archaic Tooth maps Nightmare Whisper, while Dusty Tome maps Lady Avalon to Daydreamer",
            typeof(NightmareWhisper).GetCustomAttribute<RegisterArchaicToothTranscendenceAttribute>()?.AncientCardType ==
                typeof(ParadiseInvitation) &&
            typeof(Daydreamer).GetCustomAttribute<RegisterDustyTomeCardAttribute>()?.CharacterType ==
                typeof(LadyAvalonCharacter) &&
            !typeof(DreamInvitation).IsDefined(typeof(RegisterArchaicToothTranscendenceAttribute), false) &&
            !typeof(ParadiseInvitation).IsDefined(typeof(RegisterDustyTomeCardAttribute), false));

        yield return ("Nightmare Sneer is a zero-cost single-target Attack that deals 15 and applies 20 Nightmare",
            invitation.Type == CardType.Attack && invitation.TargetType == TargetType.AnyEnemy &&
            invitation.EnergyCost.GetWithModifiers(CostModifiers.All) == 0 &&
            invitation.DynamicVars.Damage.BaseValue == 15 && invitation.DynamicVars["Nightmare"].BaseValue == 20 &&
            CommonBatchChecks.Before(typeof(ParadiseInvitation), "OnPlay", "Execute", "ApplyNightmare"));
        NativeUpgrade.Apply(invitation);
        yield return ("Nightmare Sneer upgrades to 20 damage and 25 Nightmare at zero cost",
            invitation.DynamicVars.Damage.BaseValue == 20 && invitation.DynamicVars["Nightmare"].BaseValue == 25 &&
            invitation.EnergyCost.GetWithModifiers(CostModifiers.All) == 0);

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
            CommonBatchChecks.Before(typeof(LadyAvalon.Mechanics.Dream.DreamSettlement), "BeforeCardOnPlay", "get_ChoiceContext", "AwakenBeforePlay") &&
            CommonBatchChecks.Before(typeof(DaydreamerPower), "AwakenBeforePlay", "set_CapturedXValue", "AwakenDream"));
    }
}
