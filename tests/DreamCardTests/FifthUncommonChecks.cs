using System.Reflection;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;

internal static class FifthUncommonChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var specifications = new (CardModel Card, CardType Type, TargetType Target, int Cost, int UpCost)[]
        {
            (new Nourish(), CardType.Power, TargetType.Self, 2, 1),
            (new FleetingReverie(), CardType.Power, TargetType.Self, 1, 0),
            (new DaylongDread(), CardType.Power, TargetType.Self, 1, 1),
            (new Omen(), CardType.Skill, TargetType.AnyEnemy, 1, 1),
            (new Dreamtide(), CardType.Skill, TargetType.Self, 1, 1),
            (new CursedBlossom(), CardType.Attack, TargetType.AnyEnemy, 1, 1),
            (new WarmUp(), CardType.Attack, TargetType.AnyEnemy, 1, 1),
            (new FloralOnslaught(), CardType.Attack, TargetType.AnyEnemy, 4, 4),
            (new Transpose(), CardType.Skill, TargetType.Self, 1, 1),
            (new Pursuit(), CardType.Attack, TargetType.AnyEnemy, 0, 0)
        };

        var upgrades = new Dictionary<Type, (CardModel Base, CardModel Upgraded)>();
        foreach (var (card, type, target, cost, upCost) in specifications)
        {
            card.AfterCreated();
            var modelType = card.GetType();
            var up = (CardModel)Activator.CreateInstance(modelType)!;
            up.AfterCreated();
            _ = up.Keywords;
            NativeUpgrade.Apply(up);
            upgrades.Add(modelType, (card, up));
            yield return ($"{modelType.Name}: registered Uncommon with expected type, target and costs",
                card.Rarity == CardRarity.Uncommon && card.Type == type && card.TargetType == target &&
                card.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
                up.EnergyCost.GetWithModifiers(CostModifiers.All) == upCost &&
                modelType.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute" &&
                    Equals(a.ConstructorArguments[0].Value, typeof(LadyAvalon.LadyAvalonCardPool))));
        }

        yield return ("U028 Nightmare increase 4/6", Values<DaylongDread>("ExtraNightmare", 4, 6));
        yield return ("U029 Nightmare 8/11", Values<Omen>("Nightmare", 8, 11));
        yield return ("U031 damage 9/9, Nightmare 3/5", Values<CursedBlossom>("Damage", 9, 9) && Values<CursedBlossom>("Nightmare", 3, 5));
        yield return ("U032 damage 11/14", Values<WarmUp>("Damage", 11, 14));
        yield return ("U033 damage 21/26", Values<FloralOnslaught>("Damage", 21, 26));
        yield return ("U035 damage 6/9", Values<Pursuit>("Damage", 6, 9));
        var (dreamtide, dreamtideUp) = upgrades[typeof(Dreamtide)];
        yield return ("U030 upgrade gains Retain; Dreamtide itself cannot enter Dream",
            !dreamtide.Keywords.Contains(CardKeyword.Retain) && dreamtideUp.Keywords.Contains(CardKeyword.Retain) &&
            !DreamService.CanEnterDream(dreamtide));
        var (transpose, transposeUp) = upgrades[typeof(Transpose)];
        yield return ("U034 sees 3/5 cards and neither version Exhausts",
            transpose.DynamicVars["SampleSize"].BaseValue == 3 && transposeUp.DynamicVars["SampleSize"].BaseValue == 5 &&
            !transpose.Keywords.Contains(CardKeyword.Exhaust) && !transposeUp.Keywords.Contains(CardKeyword.Exhaust));

        var turnRecord = typeof(FallingFlowerService).GetNestedType("TurnRecord", BindingFlags.NonPublic)!;
        var record = Activator.CreateInstance(turnRecord, nonPublic: true)!;
        var recordConsumption = turnRecord.GetMethod("RecordConsumption", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var consumed = turnRecord.GetField("Consumed", BindingFlags.Instance | BindingFlags.NonPublic)!;
        bool Consume(int round, int amount) => (bool)recordConsumption.Invoke(record, [round, amount])!;
        yield return ("U026 crosses the cumulative threshold once, including an overrun",
            !Consume(1, 0) && !Consume(1, 2) && Consume(1, 5) && !Consume(1, 6) &&
            (int)consumed.GetValue(record)! == 13);
        yield return ("U026/U033 reset the cumulative count next turn",
            !Consume(2, 3) && (int)consumed.GetValue(record)! == 3 && Consume(2, 3));
        var discount = typeof(FloralOnslaught).GetMethod("DiscountedCost", BindingFlags.Static | BindingFlags.NonPublic)!;
        decimal Cost(int spent) => (decimal)discount.Invoke(null, [4m, spent])!;
        yield return ("U033 discounts cost by actual consumption and caps at zero",
            Cost(0) == 4 && Cost(2) == 2 && Cost(4) == 0 && Cost(9) == 0);

        var sample = typeof(Transpose).GetMethod("SampleDrawPile", BindingFlags.Static | BindingFlags.NonPublic)!;
        var options = specifications.Select(pair => pair.Card).ToArray();
        IReadOnlyList<CardModel> Sample(CardModel[] cards, int count) =>
            (IReadOnlyList<CardModel>)sample.Invoke(null, [cards, new Rng(210UL), count])!;
        foreach (var count in new[] { 3, 5 })
        {
            var selection = Sample(options, count);
            yield return ($"U034 samples {count} distinct original instances using the combat seed",
                selection.Count == count && selection.Distinct().Count() == count &&
                selection.All(options.Contains) && selection.SequenceEqual(Sample(options, count)));
        }
        yield return ("U034 presents all options for small piles and none for an empty pile",
            Sample(options[..2], 3).SequenceEqual(options[..2]) &&
            Sample(options[..4], 5).SequenceEqual(options[..4]) && Sample([], 5).Count == 0);

        yield return ("U027 awakens before moving an existing card to the hand",
            CommonBatchChecks.Before(typeof(FleetingReveriePower), "AfterShuffle", "AwakenDream", "Add"));
        yield return ("U029 applies Nightmare, moves the chosen discard, then checks Dream",
            CommonBatchChecks.Before(typeof(Omen), "OnPlay", "ApplyNightmare", "FromCombatPile") &&
            CommonBatchChecks.Before(typeof(Omen), "OnPlay", "Add", "IsAsleep"));
        yield return ("U030 reduces draw-pile Dreams before choosing a hand card",
            CommonBatchChecks.Before(typeof(Dreamtide), "OnPlay", "ReduceDream", "FromHand") &&
            CommonBatchChecks.Before(typeof(Dreamtide), "OnPlay", "FromHand", "ApplyDream"));
        yield return ("U031 ordinary generation and transformation both report real Petals",
            CommonBatchChecks.Before(typeof(PetalService), "TransformHandCardToPetal", "TransformTo", "PublishGeneration") &&
            CommonBatchChecks.Before(typeof(PetalService), "AddPetalCardsToPile", "AddGeneratedCardToCombat", "PublishGeneration"));
        yield return ("U031 and U035 markers stack separately per applier on each target",
            new CursedBlossomPower().InstanceType == PowerInstanceType.InstancedPerApplier &&
            new PursuitPower().InstanceType == PowerInstanceType.InstancedPerApplier);
        yield return ("U032 attack precedes hand Dream reduction",
            CommonBatchChecks.Before(typeof(WarmUp), "OnPlay", "Execute", "ReduceDream"));
        yield return ("U035 snapshots Nightmare after damage and removes the delay before applying it",
            CommonBatchChecks.Before(typeof(Pursuit), "OnPlay", "Execute", "GetNightmare") &&
            CommonBatchChecks.Before(typeof(PursuitPower), "AfterSideTurnStart", "Remove", "ApplyNightmare"));

        bool Values<T>(string name, int baseValue, int upgradedValue)
        {
            var (card, up) = upgrades[typeof(T)];
            return card.DynamicVars[name].BaseValue == baseValue && up.DynamicVars[name].BaseValue == upgradedValue;
        }
    }
}
