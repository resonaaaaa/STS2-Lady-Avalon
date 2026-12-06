using System.Reflection;
using LadyAvalon.Cards.Starter;
using LadyAvalon.Cards.Tokens;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

internal static class SecondUncommonChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var cards = new (CardModel Base, CardModel Upgraded, int BaseCost, int UpgradedCost)[]
        {
            (new SilentPetals(), new SilentPetals(), 2, 2),
            (new RousingBlow(), new RousingBlow(), 2, 2),
            (new Dreamshield(), new Dreamshield(), 1, 1),
            (new Phantasm(), new Phantasm(), 0, 0),
            (new LucidDream(), new LucidDream(), 1, 0)
        };
        foreach (var (card, upgraded, baseCost, upgradedCost) in cards)
        {
            card.AfterCreated();
            upgraded.AfterCreated();
            NativeUpgrade.Apply(upgraded);
            yield return ($"{card.GetType().Name}: Uncommon, registered, base and upgraded costs",
                card.Rarity == CardRarity.Uncommon &&
                card.GetType().GetCustomAttributesData().Any(attribute =>
                    attribute.AttributeType.Name == "RegisterCardAttribute" &&
                    Equals(attribute.ConstructorArguments[0].Value, typeof(LadyAvalon.LadyAvalonCardPool))) &&
                card.EnergyCost.GetWithModifiers(CostModifiers.All) == baseCost &&
                upgraded.EnergyCost.GetWithModifiers(CostModifiers.All) == upgradedCost);
        }

        yield return ("Silent Petals: 12/14 Block and 2/3 Energy",
            cards[0].Base.DynamicVars.Block.BaseValue == 12 && cards[0].Upgraded.DynamicVars.Block.BaseValue == 14 &&
            cards[0].Base.DynamicVars.Energy.BaseValue == 2 && cards[0].Upgraded.DynamicVars.Energy.BaseValue == 3);
        yield return ("Silent Petals: Block then Falling Flower then Energy",
            CommonBatchChecks.Before(typeof(SilentPetals), "OnPlay", "GainBlock", "ConsumeAllPetalsInHand") &&
            CommonBatchChecks.Before(typeof(SilentPetals), "OnPlay", "ConsumeAllPetalsInHand", "GainEnergy"));
        yield return ("Rousing Blow: 11/15 damage to all enemies and can enter Dream",
            cards[1].Base.DynamicVars.Damage.BaseValue == 11 && cards[1].Upgraded.DynamicVars.Damage.BaseValue == 15 &&
            cards[1].Base.TargetType == TargetType.AllEnemies && DreamService.CanEnterDream(cards[1].Base));
        yield return ("Rousing Blow: native combat cost modification follows the awakening",
            CommonBatchChecks.Before(typeof(DreamService), "ReduceDreamCore", "ReduceState", "AfterAwakening") &&
            CommonBatchChecks.Calls(typeof(RousingBlow), "AfterAwakening").Contains("SetThisCombat") &&
            !CommonBatchChecks.Calls(typeof(RousingBlow), "OnPlay").Contains("ReduceDream"));
        var wakingCard = cards[1].Base;
        typeof(AbstractModel).GetField("<IsMutable>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(wakingCard, true);
        typeof(RousingBlow).GetMethod("AfterAwakening", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(wakingCard, null);
        yield return ("Rousing Blow: discounted cost is zero on that instance only",
            wakingCard.EnergyCost.GetWithModifiers(CostModifiers.All) == 0 &&
            cards[1].Upgraded.EnergyCost.GetWithModifiers(CostModifiers.All) == 2);
        yield return ("Dreamshield: 8/10 Block per grant",
            cards[2].Base.DynamicVars.Block.BaseValue == 8 && cards[2].Upgraded.DynamicVars.Block.BaseValue == 10);
        yield return ("Phantasm: exhausts an Attack before granting 1/2 next-turn Energy",
            !cards[3].Base.Keywords.Contains(CardKeyword.Exhaust) && !cards[3].Upgraded.Keywords.Contains(CardKeyword.Exhaust) &&
            cards[3].Base.DynamicVars["NextTurnEnergy"].BaseValue == 1 &&
            cards[3].Upgraded.DynamicVars["NextTurnEnergy"].BaseValue == 2 &&
            CommonBatchChecks.Before(typeof(Phantasm), "OnPlay", "FromHand", "Exhaust") &&
            CommonBatchChecks.Before(typeof(Phantasm), "OnPlay", "Exhaust", "Apply"));
        var candidate = typeof(Phantasm).GetMethod("IsAttack", BindingFlags.Static | BindingFlags.NonPublic)!;
        bool IsAttack(CardModel card) => (bool)candidate.Invoke(null, [card])!;
        yield return ("Phantasm: accepts Attack cards, including Petal Arrow, and excludes other cards",
            IsAttack(new LadyAvalonStrike()) && IsAttack(new PetalArrow()) &&
            !IsAttack(new Petal()) && !IsAttack(new Dreamshield()));
        yield return ("Lucid Dream: Power cannot enter Dream; native draw hook can chain",
            cards[4].Base.Type == CardType.Power && !DreamService.CanEnterDream(cards[4].Base) &&
            CommonBatchChecks.Before(typeof(LucidDreamPower), "AfterCardDrawn", "IsAsleep", "Draw"));
    }
}
