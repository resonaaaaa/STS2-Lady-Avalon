using System.Reflection;
using LadyAvalon.Cards.Common;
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
            (typeof(KickThemWhileDown), CardType.Skill, 0, false, [CardKeyword.Exhaust], [CardKeyword.Exhaust]),
            (typeof(DreamCocoon), CardType.Power, 1, false, [], [CardKeyword.Innate]),
            (typeof(LucidAwakening), CardType.Power, 1, false, [], [])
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

        yield return ("U016 damage 7/10", Values<FallenPetals>("PetalDamage", 7, 10));
        yield return ("U017 damage 14/19 and Energy 3/4", Values<LatentPower>("Damage", 14, 19) && Values<LatentPower>("Energy", 3, 4));
        yield return ("U018 Wake of Dread damage 4/7 and newly numbered art",
            Values<WakeOfDread>("Damage", 4, 7) && WakeOfDread.DesignId == "U018" &&
            new WakeOfDread().CustomPortraitPath?.EndsWith("/U018_Wake of Dread.png", StringComparison.Ordinal) == true);
        yield return ("U019 Block 7/9 and Shaping 2/3", Values<AvalonsBlessing>("Block", 7, 9) && Values<AvalonsBlessing>("Shaping", 2, 3));
        yield return ("U020 damage 6/8", Values<CoordinatedAssault>("Damage", 6, 8));
        yield return ("U021 Energy 2/3", Values<NightBloom>("Energy", 2, 3));
        yield return ("U022 damage 8/11", Values<Cultivation>("Damage", 8, 11));
        yield return ("U023 Vulnerable 2/3", Values<KickThemWhileDown>("Vulnerable", 2, 3));

        var hits = typeof(CoordinatedAssault).GetMethod("HitCount", StaticInternal)!;
        yield return ("U020: at 0 Energy only the awakened copy hits, exactly twice",
            (int)hits.Invoke(null, [0, false])! == 0 && (int)hits.Invoke(null, [0, true])! == 2);
        yield return ("U020: at 3 Energy the attack count is 3 or 5",
            (int)hits.Invoke(null, [3, false])! == 3 && (int)hits.Invoke(null, [3, true])! == 5);

        var bonus = typeof(LatentPower).Assembly.GetType("LadyAvalon.Mechanics.Dream.AwakeningBonus")!;
        bonus.GetMethod("Register", StaticInternal)!.Invoke(null, null);
        var publish = typeof(DreamEvents).GetMethod("PublishAwakened", StaticInternal)!;
        bool Ready(CardModel card) => (bool)bonus.GetMethod("IsReady", StaticInternal)!.Invoke(null, [card])!;
        var latent = cards[typeof(LatentPower)].Base;
        var coordinated = cards[typeof(CoordinatedAssault)].Upgraded;
        yield return ("U017/U020: no bonus before awakening", !Ready(latent) && !Ready(coordinated));
        publish.Invoke(null, [latent, new DreamState()]);
        publish.Invoke(null, [latent, new DreamState()]);
        publish.Invoke(null, [coordinated, new DreamState()]);
        yield return ("U017/U020: awakening affects only the awakened instance",
            Ready(latent) && Ready(coordinated) && !Ready(cards[typeof(LatentPower)].Upgraded));
        bonus.GetMethod("Consume", StaticInternal)!.Invoke(null, [latent]);
        yield return ("U017/U020: one consumption clears repeated awakenings on that instance",
            !Ready(latent) && Ready(coordinated));
        var sleepwalking = new Sleepwalking();
        var otherSleepwalking = new Sleepwalking();
        publish.Invoke(null, [sleepwalking, new DreamState()]);
        yield return ("C004: Awakening draw is pending only on the awakened instance",
            Ready(sleepwalking) && !Ready(otherSleepwalking));
        bonus.GetMethod("Consume", StaticInternal)!.Invoke(null, [sleepwalking]);
        yield return ("C004: spending the Awakening draw clears it", !Ready(sleepwalking));

        yield return ("U017: attack precedes Energy gain and bonus consumption",
            CommonBatchChecks.Before(typeof(LatentPower), "OnPlay", "Execute", "GainEnergy") &&
            CommonBatchChecks.Before(typeof(LatentPower), "OnPlay", "GainEnergy", "Consume"));
        yield return ("U019: Block precedes temporary Shaping",
            CommonBatchChecks.Before(typeof(AvalonsBlessing), "OnPlay", "GainBlock", "GainTemporaryShaping"));
        yield return ("U021: Energy gain precedes generation lock",
            CommonBatchChecks.Before(typeof(NightBloom), "OnPlay", "GainEnergy", "Apply"));
        yield return ("U021: both Petal addition and Petal transformation consult the generation lock",
            CommonBatchChecks.Before(typeof(PetalService), "AddPetalCardsToPile", "IsGenerationBlocked", "AddGeneratedCardToCombat") &&
            CommonBatchChecks.Before(typeof(PetalService), "TransformHandCardToPetal", "IsGenerationBlocked", "TransformTo"));
        yield return ("U023: test Nightmare before applying Vulnerable",
            CommonBatchChecks.Before(typeof(KickThemWhileDown), "OnPlay", "GetNightmare", "Apply"));
        yield return ("U025 stacks 1/2 layers of reduction independently of U010",
            Values<LucidAwakening>("DreamReduction", 1, 2) &&
            new LucidAwakeningPower().StackType == PowerStackType.Counter &&
            new LucidDreamPower().StackType == PowerStackType.Counter);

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
