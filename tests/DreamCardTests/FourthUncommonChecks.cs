using System.Reflection;
using LadyAvalon.Cards.Common;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

internal static class FourthUncommonChecks
{
    private const BindingFlags StaticInternal = BindingFlags.Static | BindingFlags.NonPublic;

    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var specifications = new (Type Card, CardType Type, int Cost, bool X, CardKeyword[] Base, CardKeyword[] Upgraded)[]
        {
            (typeof(FallenPetals), CardType.Power, 1, false, [], []),
            (typeof(LatentPower), CardType.Attack, 2, false, [], []),
            (typeof(WakeOfDread), CardType.Attack, 0, false, [], []),
            (typeof(AvalonsBlessing), CardType.Skill, 1, false, [], []),
            (typeof(CoordinatedAssault), CardType.Attack, 0, true, [], []),
            (typeof(NightBloom), CardType.Skill, 0, false, [], []),
            (typeof(Cultivation), CardType.Attack, 1, false, [], []),
            (typeof(DreamCocoon), CardType.Power, 1, false, [], []),
            (typeof(WakeUpService), CardType.Power, 1, false, [], [CardKeyword.Innate])
        };
        var cards = new Dictionary<Type, (CardModel Base, CardModel Upgraded)>();
        foreach (var (type, kind, cost, costsX, baseKeywords, upgradedKeywords) in specifications)
        {
            var card = Create(type);
            var upgraded = Create(type);
            _ = upgraded.Keywords;
            NativeUpgrade.Apply(upgraded);
            cards.Add(type, (card, upgraded));
            yield return ($"{type.Name}: registered Uncommon {kind} with expected base and upgrade rules",
                card.Rarity == CardRarity.Uncommon && card.Type == kind &&
                card.EnergyCost.CostsX == costsX && upgraded.EnergyCost.CostsX == costsX &&
                (costsX || (card.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
                upgraded.EnergyCost.GetWithModifiers(CostModifiers.All) == cost)) &&
                card.Keywords.SetEquals(baseKeywords) && upgraded.Keywords.SetEquals(upgradedKeywords) &&
                type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute"));
        }

        yield return ("U016 damage 6/9", Values<FallenPetals>("PetalDamage", 6, 9));
        yield return ("U017 damage 15/19 with two extra draws next turn", Values<LatentPower>("Damage", 15, 19) && Values<LatentPower>("NextTurnDraw", 2, 2));
        yield return ("U018 Wake of Dread damage 4/7 and newly numbered art",
            Values<WakeOfDread>("Damage", 4, 7) && WakeOfDread.DesignId == "U018" &&
            new WakeOfDread().CustomPortraitPath?.EndsWith("/U018_Wake of Dread.png", StringComparison.Ordinal) == true);
        yield return ("U019 Block 8/9 and Shaping 2/3", Values<AvalonsBlessing>("Block", 8, 9) && Values<AvalonsBlessing>("Shaping", 2, 3));
        yield return ("U020 damage 6/8", Values<CoordinatedAssault>("Damage", 6, 8));
        yield return ("U021 Energy 2/3", Values<NightBloom>("Energy", 2, 3));
        yield return ("U022 damage 8/11", Values<Cultivation>("Damage", 8, 11));

        var hits = typeof(CoordinatedAssault).GetMethod("HitCount", StaticInternal)!;
        yield return ("U020: at 0 Energy only the awakened copy hits, exactly twice",
            (int)hits.Invoke(null, [0, false])! == 0 && (int)hits.Invoke(null, [0, true])! == 2);
        yield return ("U020: at 3 Energy the attack count is 3 or 5",
            (int)hits.Invoke(null, [3, false])! == 3 && (int)hits.Invoke(null, [3, true])! == 5);

        var bonus = typeof(LatentPower).Assembly.GetType("LadyAvalon.Mechanics.Dream.AwakeningBonus")!;
        bonus.GetMethod("Register", StaticInternal)!.Invoke(null, null);
        var publish = typeof(DreamEvents).GetMethod("PublishAwakened", StaticInternal)!;
        bool Ready(CardModel card) => (bool)bonus.GetMethod("IsReady", StaticInternal)!.Invoke(null, [card])!;
        var latent = cards[typeof(LatentPower)].Upgraded;
        var coordinated = cards[typeof(CoordinatedAssault)].Upgraded;
        var otherCoordinated = cards[typeof(CoordinatedAssault)].Base;
        yield return ("U020: no bonus before awakening", !Ready(coordinated));
        publish.Invoke(null, [latent, new DreamState()]);
        publish.Invoke(null, [coordinated, new DreamState()]);
        yield return ("U020: deferred Awakening affects only the awakened instance", Ready(coordinated) && !Ready(otherCoordinated) && !Ready(latent));
        var eligible = typeof(DreamService).GetMethod("HasPendingAwakeningBonus", StaticInternal)!;
        bool Eligible(CardModel card) => (bool)eligible.Invoke(null, [card])!;
        yield return ("R020 recognizes a deferred Awakening even with zero Shaping", Eligible(coordinated) && !Eligible(latent));
        var setState = typeof(DreamService).GetMethod("SetState", StaticInternal)!;
        setState.Invoke(null, [latent, new DreamState { HasDreamState = true, PendingDamageBonus = 4 }]);
        yield return ("R020 recognizes pending universal damage on an awake card", Eligible(latent));
        setState.Invoke(null, [latent, new DreamState { HasDreamState = true, PendingDamageBonus = 4, RemainingLayers = 1 }]);
        yield return ("R020 excludes sleeping cards even with recorded Dream damage", !Eligible(latent));
        bonus.GetMethod("Consume", StaticInternal)!.Invoke(null, [coordinated]);
        yield return ("R020 excludes a settled card", !Eligible(coordinated));

        var wake = typeof(LatentPower).GetMethod("AfterAwakening", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var costs = new[] { 2, 1, 0, 0 };
        var actual = new List<int> { latent.EnergyCost.GetWithModifiers(CostModifiers.All) };
        for (var i = 0; i < 3; i++)
        {
            wake.Invoke(latent, null);
            actual.Add(latent.EnergyCost.GetWithModifiers(CostModifiers.All));
        }
        yield return ("U017: repeated awakenings reduce this card's combat cost, capped at zero",
            actual.SequenceEqual(costs) && cards[typeof(LatentPower)].Base.EnergyCost.GetWithModifiers(CostModifiers.All) == 2 &&
            CommonBatchChecks.Before(typeof(DreamService), "ReduceDreamCore", "ReduceState", "AfterAwakening"));
        yield return ("U017 queues a delayed draw after attacking",
            CommonBatchChecks.Before(typeof(LatentPower), "OnPlay", "Execute", "Apply"));
        yield return ("U019: Block precedes temporary Shaping",
            CommonBatchChecks.Before(typeof(AvalonsBlessing), "OnPlay", "GainBlock", "GainTemporaryShaping"));
        yield return ("U021: Energy gain precedes generation lock",
            CommonBatchChecks.Before(typeof(NightBloom), "OnPlay", "GainEnergy", "Apply"));
        yield return ("U021: both Petal addition and Petal transformation consult the generation lock",
            CommonBatchChecks.Before(typeof(PetalService), "AddPetalCardsToPile", "IsGenerationBlocked", "AddGeneratedCardToCombat") &&
            CommonBatchChecks.Before(typeof(PetalService), "TransformHandCardToPetal", "IsGenerationBlocked", "TransformTo"));
        yield return ("C018: test Nightmare before applying Vulnerable",
            CommonBatchChecks.Before(typeof(KickThemWhileDown), "OnPlay", "GetNightmare", "Apply"));
        yield return ("U024 grants 5/7 Block per dreaming card in hand at turn end",
            Values<DreamCocoon>("CocoonBlock", 5, 7) &&
            new DreamCocoonPower().InstanceType == PowerInstanceType.Instanced &&
            CommonBatchChecks.Before(typeof(DreamCocoonPower), "BeforeSideTurnEnd", "Count", "GainBlock"));
        yield return ("U025 grants one independent draw per active awakening",
            new WakeUpServicePower().InstanceType == PowerInstanceType.Instanced &&
            CommonBatchChecks.Calls(typeof(WakeUpServicePower), "AfterActiveAwakening").Contains("Draw") &&
            CommonBatchChecks.Calls(typeof(DreamService), "RewardActiveAwakening").Contains("AfterActiveAwakening"));

        bool Values<T>(string name, int baseValue, int upgradedValue)
        {
            var (card, upgraded) = cards[typeof(T)];
            return card.DynamicVars[name].BaseValue == baseValue && upgraded.DynamicVars[name].BaseValue == upgradedValue;
        }

        static CardModel Create(Type type)
        {
            var card = (CardModel)Activator.CreateInstance(type)!;
            card.AfterCreated();
            return card;
        }
    }
}
