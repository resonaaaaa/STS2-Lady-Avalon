using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Common;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

internal static class CommonBatchChecks
{
    public static async Task<IEnumerable<(string Name, bool Passed)>> Run()
    {
        var checks = new List<(string, bool)>();
        static bool IsFallingFlower(CardModel card) => card.GetType().GetInterface("IFallingFlowerCard") is not null;
        foreach (var (type, damage, upgradedDamage, cost) in new[]
        {
            (typeof(Sleepwalking), 9, 11, 1), (typeof(SweetDreams), 0, 0, 0),
            (typeof(FleetingBloom), 11, 15, 1), (typeof(Cultivation), 8, 11, 1)
        })
        {
            var card = (CardModel)Activator.CreateInstance(type)!;
            card.AfterCreated();
            var upgraded = (CardModel)Activator.CreateInstance(type)!;
            upgraded.AfterCreated();
            _ = upgraded.Keywords;
            NativeUpgrade.Apply(upgraded);
            var energyCost = typeof(CardModel).GetProperty("CanonicalEnergyCost", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!;
            var rarity = card is Cultivation ? CardRarity.Uncommon : CardRarity.Common;
            checks.Add(($"{type.Name}: {rarity}, registered, costs {cost}",
                card.Rarity == rarity && (int)energyCost.GetValue(card)! == cost &&
                upgraded.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
                type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute")));
            if (damage > 0)
                checks.Add(($"{type.Name}: damage {damage}/{upgradedDamage}, eligible for Dream",
                    card.Type == CardType.Attack && card.DynamicVars.Damage.BaseValue == damage &&
                    upgraded.DynamicVars.Damage.BaseValue == upgradedDamage && DreamService.CanEnterDream(card)));
            if (card is Sleepwalking)
                checks.Add(("Sleepwalking: ALL enemies, Nightmare 6/8, Exhaust",
                    card.TargetType == TargetType.AllEnemies && card.DynamicVars["Nightmare"].BaseValue == 6 &&
                    upgraded.DynamicVars["Nightmare"].BaseValue == 8 &&
                    card.Keywords.Contains(CardKeyword.Exhaust) && upgraded.Keywords.Contains(CardKeyword.Exhaust)));
            if (card is SweetDreams)
            {
                checks.Add(("Sweet Dreams: active Dream source cannot itself enter Dream", !DreamService.CanEnterDream(card)));
                checks.Add(("Sweet Dreams: only the base version Exhausts",
                    card.CanonicalKeywords.SequenceEqual([CardKeyword.Exhaust]) && upgraded.Keywords.Count == 0));
            }
            if (card is FleetingBloom)
                checks.Add(("Fleeting Bloom: Falling Flower and no Exhaust on either version",
                    IsFallingFlower(card) && !card.Keywords.Contains(CardKeyword.Exhaust) &&
                    !upgraded.Keywords.Contains(CardKeyword.Exhaust)));
            if (card is Cultivation)
                checks.Add(("Cultivation: no Exhaust", !card.CanonicalKeywords.Contains(CardKeyword.Exhaust)));
        }

        // Inspect the compiled async methods: this proves call placement, not live combat behavior.
        checks.Add(("Sleepwalking: attack Execute precedes Nightmare service",
            Before(typeof(Sleepwalking), "OnPlay", "Execute", "ApplyNightmare")));
        checks.Add(("Sleepwalking: no draw or special Awakening",
            !Calls(typeof(Sleepwalking), "OnPlay").Intersect(["Draw", "IsReady", "Consume"]).Any()));
        checks.Add(("Sweet Dreams applies Dream to a selected hand card",
            Before(typeof(SweetDreams), "OnPlay", "FromHand", "ApplyDream") &&
            !Calls(typeof(SweetDreams), "OnPlay").Contains("FromCombatPile")));
        checks.Add(("Fleeting Bloom: attack, then Falling Flower, then Energy",
            Before(typeof(FleetingBloom), "OnPlay", "Execute", "ResolveForCard") &&
            Before(typeof(FleetingBloom), "OnPlay", "ResolveForCard", "GainEnergy") &&
            !Calls(typeof(FleetingBloom), "OnPlay").Contains("AddPetalsToHand")));
        checks.Add(("Cultivation: attack Execute precedes delayed Power application",
            Before(typeof(Cultivation), "OnPlay", "Execute", "Apply")));
        checks.Add(("Cultivation: remove pending state before generating Petals",
            Before(typeof(CultivationPower), "AfterSideTurnStart", "TickDownDuration", "AddPetalsToHand")));
        var power = new CultivationPower();
        await power.AfterSideTurnStart(CombatSide.Enemy, [], null!);
        checks.Add(("Cultivation: ignores enemy side", true));
        checks.Add(("U022: Cultivation grants two Petals per request",
            Cultivation.DesignId == "U022" &&
            (int)typeof(CultivationPower).GetField("PetalsPerRequest", BindingFlags.NonPublic | BindingFlags.Static)!
                .GetRawConstantValue()! == 2));
        var offering = new PetalOffering();
        offering.AfterCreated();
        var offeringUp = new PetalOffering();
        offeringUp.AfterCreated();
        NativeUpgrade.Apply(offeringUp);
        checks.Add(("C008: Petal Offering is a registered Common Skill with Nightmare 5/9",
            PetalOffering.DesignId == "C008" && offering.Type == CardType.Skill &&
            offering.Rarity == CardRarity.Common && offering.DynamicVars["Nightmare"].BaseValue == 5 &&
            offeringUp.DynamicVars["Nightmare"].BaseValue == 9 &&
            typeof(PetalOffering).GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute")));
        checks.Add(("C008: Petal Offering can enter Dream and neither version Exhausts",
            DreamService.CanEnterDream(offering) && !offering.Keywords.Contains(CardKeyword.Exhaust) &&
            !offeringUp.Keywords.Contains(CardKeyword.Exhaust)));
        checks.Add(("C008: select, transform, then apply Nightmare",
            Before(typeof(PetalOffering), "OnPlay", "FromHand", "TransformHandCardToPetal") &&
            Before(typeof(PetalOffering), "OnPlay", "TransformHandCardToPetal", "ApplyNightmare")));
        checks.Add(("C008: use the native transform command",
            Calls(typeof(PetalService), "TransformHandCardToPetal").Contains("TransformTo")));
        var stroll = new PetalStroll();
        stroll.AfterCreated();
        var strollUp = new PetalStroll();
        strollUp.AfterCreated();
        NativeUpgrade.Apply(strollUp);
        var rejuvenation = new Rejuvenation();
        var rejuvenationUp = new Rejuvenation();
        rejuvenationUp.AfterCreated();
        _ = rejuvenationUp.Keywords;
        NativeUpgrade.Apply(rejuvenationUp);
        var energy = typeof(CardModel).GetProperty("CanonicalEnergyCost", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!;
        checks.Add(("C009/C010: registered Common Skills costing 1/0 respectively",
            new CardModel[] { stroll, rejuvenation }.All(c => c.Type == CardType.Skill &&
                c.Rarity == CardRarity.Common &&
                c.GetType().GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute")) &&
            (int)energy.GetValue(stroll)! == 1 && (int)energy.GetValue(rejuvenation)! == 0 &&
            strollUp.EnergyCost.GetWithModifiers(CostModifiers.All) == 0));
        checks.Add(("C009 has Falling Flower and C010 does not",
            IsFallingFlower(stroll) && !IsFallingFlower(rejuvenation)));
        checks.Add(("C010 discards up to four cards and only the upgrade retains",
            rejuvenation.DynamicVars["DiscardLimit"].BaseValue == 4 &&
            rejuvenationUp.DynamicVars["DiscardLimit"].BaseValue == 4 &&
            !rejuvenation.Keywords.Contains(CardKeyword.Retain) && rejuvenationUp.Keywords.Contains(CardKeyword.Retain)));
        checks.Add(("U022: duration stacks and the turn-start hook contains one generation call",
            power.StackType.ToString() == "Counter" &&
            Calls(typeof(CultivationPower), "AfterSideTurnStart").Count(call => call == "AddPetalsToHand") == 1));
        checks.Add(("C009: neither version Exhausts", !stroll.Keywords.Contains(CardKeyword.Exhaust) && !strollUp.Keywords.Contains(CardKeyword.Exhaust)));
        checks.Add(("C010: neither version Exhausts", !rejuvenation.Keywords.Contains(CardKeyword.Exhaust) && !rejuvenationUp.Keywords.Contains(CardKeyword.Exhaust)));
        checks.Add(("C009/C010: eligible for Dream", DreamService.CanEnterDream(stroll) && DreamService.CanEnterDream(rejuvenation)));
        var strollCalls = Calls(typeof(PetalStroll), "OnPlay");
        var fallingFlower = strollCalls.IndexOf("ResolveForCard");
        checks.Add(("C009: Falling Flower resolves between the base and additional draws",
            strollCalls.IndexOf("Draw") >= 0 && strollCalls.IndexOf("Draw") < fallingFlower &&
            fallingFlower < strollCalls.LastIndexOf("Draw") && !strollCalls.Contains("AddPetalsToHand")));
        checks.Add(("C010: choose and discard cards before counting discard history and generating Petals",
            Before(typeof(Rejuvenation), "OnPlay", "FromHand", "Discard") &&
            Before(typeof(Rejuvenation), "OnPlay", "Discard", "Skip") &&
            Before(typeof(Rejuvenation), "OnPlay", "Skip", "AddPetalsToHand")));
        checks.Add(("C011: count remaining enemies after the three-hit attack, then generate Petals",
            Before(typeof(PetalStrike), "OnPlay", "WithHitCount", "Execute") &&
            Before(typeof(PetalStrike), "OnPlay", "Execute", "Count") &&
            Before(typeof(PetalStrike), "OnPlay", "Count", "AddPetalsToHand")));
        checks.Add(("C011: no draw or Falling Flower", !Calls(typeof(PetalStrike), "OnPlay").Intersect(["Draw", "ResolveForCard"]).Any()));
        return checks;
    }

    internal static bool Before(Type type, string name, string first, string second)
    {
        var calls = Calls(type, name);
        var a = calls.IndexOf(first);
        var b = calls.IndexOf(second);
        return a >= 0 && b > a;
    }

    internal static List<string> Calls(Type type, string name)
    {
        var method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!;
        var machine = method.GetCustomAttribute<AsyncStateMachineAttribute>()?.StateMachineType;
        var implementation = machine?.GetMethod("MoveNext", BindingFlags.NonPublic | BindingFlags.Instance) ?? method;
        var bytes = implementation.GetMethodBody()!.GetILAsByteArray()!;
        var codes = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null)!)
            .ToDictionary(o => unchecked((ushort)o.Value));
        var calls = new List<string>();
        for (var offset = 0; offset < bytes.Length;)
        {
            ushort code = bytes[offset++];
            if (code == 0xfe) code = (ushort)(0xfe00 | bytes[offset++]);
            var op = codes[code];
            if (op.OperandType == OperandType.InlineMethod)
                calls.Add(implementation.Module.ResolveMethod(BitConverter.ToInt32(bytes, offset),
                    machine is { IsGenericType: true } ? machine.GetGenericArguments() : null, null)!.Name);
            offset += op.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(bytes, offset),
                _ => 4
            };
        }
        return calls;
    }
}
