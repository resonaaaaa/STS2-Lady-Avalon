using System.Reflection;
using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

internal static class FifthUncommonChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var specifications = new (CardModel Card, CardType Type, TargetType Target, int Cost, int UpCost)[]
        {
            (new Nourish(), CardType.Skill, TargetType.Self, 2, 2),
            (new FleetingReverie(), CardType.Power, TargetType.Self, 1, 0),
            (new DaylongDread(), CardType.Power, TargetType.Self, 1, 1),
            (new Omen(), CardType.Skill, TargetType.AnyEnemy, 1, 1),
            (new Dreamtide(), CardType.Skill, TargetType.Self, 1, 0),
            (new CursedBlossom(), CardType.Attack, TargetType.AnyEnemy, 1, 1),
            (new WarmUp(), CardType.Attack, TargetType.AnyEnemy, 1, 1),
            (new FloralOnslaught(), CardType.Attack, TargetType.AnyEnemy, 4, 4),
            (new Parasite(), CardType.Skill, TargetType.Self, 1, 1),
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
        yield return ("U029 Nightmare 8/12", Values<Omen>("Nightmare", 8, 12));
        yield return ("U031 damage 9/9, Nightmare 3/5", Values<CursedBlossom>("Damage", 9, 9) && Values<CursedBlossom>("Nightmare", 3, 5));
        yield return ("U032 damage 11/14", Values<WarmUp>("Damage", 11, 14));
        yield return ("U033 damage 21/27", Values<FloralOnslaught>("Damage", 21, 27));
        yield return ("U035 damage 6/9", Values<Pursuit>("Damage", 6, 9));
        var (dreamtide, dreamtideUp) = upgrades[typeof(Dreamtide)];
        yield return ("U030 neither version Retains; Dreamtide itself cannot enter Dream",
            !dreamtide.Keywords.Contains(CardKeyword.Retain) && !dreamtideUp.Keywords.Contains(CardKeyword.Retain) &&
            !DreamService.CanEnterDream(dreamtide));
        var (parasite, parasiteUp) = upgrades[typeof(Parasite)];
        yield return ("U034 selects 1/2 cards for Exhaust, then adds 1/2 Petals",
            Parasite.DesignId == "U034" && Values<Parasite>("ParasiteCount", 1, 2) &&
            parasite.Keywords.Count == 0 && parasiteUp.Keywords.Count == 0 &&
            CommonBatchChecks.Before(typeof(Parasite), "OnPlay", "FromCombatPile", "Exhaust") &&
            CommonBatchChecks.Before(typeof(Parasite), "OnPlay", "Exhaust", "AddPetalsToHand"));

        var (nourish, nourishUp) = upgrades[typeof(Nourish)];
        yield return ("U026 transforms hand cards before granting 3/4 next-turn Energy and Exhausts",
            nourish.Keywords.Contains(CardKeyword.Exhaust) && nourishUp.Keywords.Contains(CardKeyword.Exhaust) &&
            Values<Nourish>("NextTurnEnergy", 3, 4) &&
            CommonBatchChecks.Before(typeof(Nourish), "OnPlay", "TransformHandCardToPetal", "Apply"));

        const BindingFlags internalStatic = BindingFlags.Static | BindingFlags.NonPublic;
        var playerCombat = (PlayerCombatState)RuntimeHelpers.GetUninitializedObject(typeof(PlayerCombatState));
        var otherCombat = (PlayerCombatState)RuntimeHelpers.GetUninitializedObject(typeof(PlayerCombatState));
        var incrementTurn = typeof(PlayerCombatState).GetMethod("IncrementTurnNumber",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        var record = typeof(PetalService).GetMethod("RecordGeneration", internalStatic)!;
        var getGenerated = typeof(PetalService).GetMethod("GetGeneratedThisTurn", internalStatic)!;
        int Generated(PlayerCombatState combat) => (int)getGenerated.Invoke(null, [combat])!;
        record.Invoke(null, [playerCombat, 2]);
        record.Invoke(null, [playerCombat, 3]);
        yield return ("U033 cumulatively counts actual generation for one player combat",
            Generated(playerCombat) == 5 && Generated(otherCombat) == 0 &&
            CommonBatchChecks.Before(typeof(PetalService), "PublishGeneration", "get_ActualCount", "RecordGeneration") &&
            CommonBatchChecks.Calls(typeof(FloralOnslaught), "TryModifyEnergyCostInCombat").Contains("GetGeneratedThisTurn"));
        incrementTurn.Invoke(playerCombat, null);
        yield return ("U033 reports zero across the turn boundary, before the next generation",
            Generated(playerCombat) == 0);
        record.Invoke(null, [playerCombat, 1]);
        var discount = typeof(FloralOnslaught).GetMethod("DiscountedCost", internalStatic)!;
        decimal Cost(int generated) => (decimal)discount.Invoke(null, [4m, generated])!;
        yield return ("U033 discounts cost by generation and caps at zero",
            Generated(playerCombat) == 1 && Cost(0) == 4 && Cost(2) == 2 && Cost(4) == 0 && Cost(9) == 0);

        yield return ("U027 awakens before moving an existing card to the hand",
            CommonBatchChecks.Before(typeof(FleetingReveriePower), "AfterShuffle", "AwakenDream", "Add"));
        yield return ("U029 applies Nightmare, moves the chosen discard, then grants fixed next-turn energy",
            CommonBatchChecks.Before(typeof(Omen), "OnPlay", "ApplyNightmare", "FromCombatPile") &&
            CommonBatchChecks.Before(typeof(Omen), "OnPlay", "Add", "Apply") &&
            !CommonBatchChecks.Calls(typeof(Omen), "OnPlay").Contains("IsAsleep"));
        yield return ("U030 selects and awakens a draw pile card before applying Dream to the hand",
            CommonBatchChecks.Before(typeof(Dreamtide), "OnPlay", "FromCombatPile", "AwakenDream") &&
            CommonBatchChecks.Before(typeof(Dreamtide), "OnPlay", "AwakenDream", "FromHand") &&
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
