using System.Reflection;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

internal static class SecondRareChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var definitions = new (CardModel Card, CardType Type, TargetType Target, int Cost, CardKeyword[] Base, CardKeyword[] Upgraded)[]
        {
            (new HeroicCreation(), CardType.Power, TargetType.Self, 1, [], []),
            (new LingeringDread(), CardType.Power, TargetType.Self, 2, [], [CardKeyword.Retain]),
            (new DazzlingBlossoms(), CardType.Skill, TargetType.AnyEnemy, 0, [CardKeyword.Exhaust], [CardKeyword.Exhaust]),
            (new Transpose(), CardType.Skill, TargetType.Self, 1, [], [CardKeyword.Retain]),
            (new Transference(), CardType.Skill, TargetType.AnyEnemy, 1, [CardKeyword.Exhaust], [CardKeyword.Exhaust]),
            (new DreamPrank(), CardType.Skill, TargetType.Self, 1, [CardKeyword.Exhaust], [CardKeyword.Exhaust]),
            (new DreamEater(), CardType.Attack, TargetType.AnyEnemy, 1, [], [])
        };
        var variants = new Dictionary<Type, (CardModel Base, CardModel Up)>();
        foreach (var (card, kind, target, cost, baseKeywords, upgradedKeywords) in definitions)
        {
            var type = card.GetType();
            card.AfterCreated();
            var up = (CardModel)Activator.CreateInstance(type)!;
            up.AfterCreated();
            _ = up.Keywords;
            NativeUpgrade.Apply(up);
            variants.Add(type, (card, up));
            yield return ($"{type.Name}: registered Rare with expected type, target, cost and keywords",
                card.Rarity == CardRarity.Rare && card.Type == kind && card.TargetType == target &&
                card.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
                up.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
                card.Keywords.SetEquals(baseKeywords) && up.Keywords.SetEquals(upgradedKeywords) &&
                type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute" &&
                    Equals(a.ConstructorArguments[0].Value, typeof(LadyAvalon.LadyAvalonCardPool))));
        }

        yield return ("R006 grants permanent Shaping, 2/3",
            Values<HeroicCreation>("Shaping", 2, 3) &&
            CommonBatchChecks.Calls(typeof(HeroicCreation), "OnPlay").Contains("GainPermanentShaping"));
        yield return ("R007 does not stack and fully removes the old Nightmare before dealing damage and applying new stacks",
            new LingeringDreadPower().StackType == PowerStackType.Single &&
            CommonBatchChecks.Before(typeof(NightmareService), "TriggerNightmare", "RemoveNightmare", "Damage") &&
            CommonBatchChecks.Before(typeof(NightmareService), "TriggerNightmare", "Damage", "ApplyNightmare") &&
            !CommonBatchChecks.Calls(typeof(NightmareService), "TriggerNightmare").Contains("ModifyAmount"));
        yield return ("R007 captures the trigger result before reapplying through the normal Nightmare path",
            CommonBatchChecks.Before(typeof(NightmareService), "TriggerNightmare", "Invoke", "ApplyNightmare"));
        var strength = CommonBatchChecks.Calls(typeof(DazzlingBlossoms), "OnPlay");
        var flowerIndex = strength.IndexOf("ResolveForCard");
        yield return ("R008 temporary loss 8/10 precedes Falling Flower and 2/3 combat loss follows it",
            Values<DazzlingBlossoms>("StrengthLoss", 8, 10) && Values<DazzlingBlossoms>("PermanentLoss", 2, 3) && strength.Count(call => call == "Apply") == 2 &&
            strength.IndexOf("Apply") < flowerIndex && strength.LastIndexOf("Apply") > flowerIndex);
        yield return ("R009 chooses from the draw pile before the sleeping hand card, without drawing",
            Transpose.DesignId == "R009" &&
            CommonBatchChecks.Before(typeof(Transpose), "OnPlay", "FromCombatPile", "FromHand") &&
            CommonBatchChecks.Before(typeof(Transpose), "OnPlay", "FromHand", "MoveToSlot") &&
            !CommonBatchChecks.Calls(typeof(Transpose), "OnPlay").Contains("Draw"));
        yield return ("R017 spends a random sleeping card before applying 1/2 native Buffer",
            Values<DreamPrank>("Buffer", 1, 2) &&
            CommonBatchChecks.Before(typeof(DreamPrank), "OnPlay", "NextItem", "Exhaust") &&
            CommonBatchChecks.Before(typeof(DreamPrank), "OnPlay", "Exhaust", "Apply"));
        yield return ("R010 settles before spreading 2x/3x the removed Nightmare",
            Values<Transference>("SpreadMultiplier", 2, 3) &&
            CommonBatchChecks.Before(typeof(Transference), "OnPlay", "TriggerNightmare", "get_RemovedLayers") &&
            CommonBatchChecks.Before(typeof(Transference), "OnPlay", "get_RemovedLayers", "ApplyNightmare"));

        yield return ("R025 base damage remains 10 when upgraded", Values<DreamEater>("CalculationBase", 10, 10));
        yield return ("R025 attacks before the base removal or upgraded trigger, and awards growth from the result",
            CommonBatchChecks.Before(typeof(DreamEater), "OnPlay", "Execute", "RemoveNightmare") &&
            CommonBatchChecks.Before(typeof(DreamEater), "OnPlay", "Execute", "TriggerNightmare") &&
            CommonBatchChecks.Before(typeof(DreamEater), "OnPlay", "get_RemovedLayers", "GainNightmareDamage") &&
            CommonBatchChecks.Before(typeof(DreamEater), "OnPlay", "RemoveNightmare", "GainNightmareDamage"));

        var (eater, otherEater) = variants[typeof(DreamEater)];
        var gain = typeof(DreamEater).GetMethod("GainNightmareDamage", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var bonus = typeof(DreamEater).GetMethod("GetNightmareDamage", BindingFlags.Static | BindingFlags.NonPublic)!;
        gain.Invoke(eater, [13]);
        gain.Invoke(eater, [6]);
        gain.Invoke(otherEater, [2]);
        yield return ("R025 growth accumulates on one combat card instance independently",
            (int)bonus.Invoke(null, [eater])! == 19 &&
            (int)bonus.Invoke(null, [otherEater])! == 2 &&
            (int)bonus.Invoke(null, [new DreamEater()])! == 0);

        bool Values<T>(string name, int baseValue, int upgradedValue)
        {
            var (card, up) = variants[typeof(T)];
            return card.DynamicVars[name].BaseValue == baseValue && up.DynamicVars[name].BaseValue == upgradedValue;
        }
    }
}
