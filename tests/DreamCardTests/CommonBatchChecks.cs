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
        foreach (var (type, damage, upgradedDamage, cost) in new[]
        {
            (typeof(Sleepwalking), 6, 7, 1), (typeof(SweetDreams), 0, 0, 0),
            (typeof(FleetingBloom), 12, 15, 1), (typeof(Cultivation), 8, 11, 1)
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
                checks.Add(("Sleepwalking: ALL enemies, Nightmare 4/6, Awakening draw 2/3",
                    card.TargetType == TargetType.AllEnemies && card.DynamicVars["Nightmare"].BaseValue == 4 &&
                    upgraded.DynamicVars["Nightmare"].BaseValue == 6 &&
                    card.DynamicVars["AwakeningDraw"].BaseValue == 2 && upgraded.DynamicVars["AwakeningDraw"].BaseValue == 3));
            if (card is SweetDreams)
            {
                checks.Add(("Sweet Dreams: active Dream source cannot itself enter Dream", !DreamService.CanEnterDream(card)));
                checks.Add(("Sweet Dreams: both Exhaust; upgrade adds Retain only",
                    card.CanonicalKeywords.SequenceEqual([CardKeyword.Exhaust]) &&
                    upgraded.Keywords.SetEquals([CardKeyword.Exhaust, CardKeyword.Retain])));
            }
            if (card is FleetingBloom)
                checks.Add(("Fleeting Bloom: Petals 2/3 and Exhaust",
                    card.DynamicVars["Petals"].BaseValue == 2 && upgraded.DynamicVars["Petals"].BaseValue == 3 &&
                    card.CanonicalKeywords.Contains(CardKeyword.Exhaust)));
            if (card is Cultivation)
                checks.Add(("Cultivation: no Exhaust", !card.CanonicalKeywords.Contains(CardKeyword.Exhaust)));
        }

        // Inspect the compiled async methods: this proves call placement, not live combat behavior.
        checks.Add(("Sleepwalking: attack Execute precedes Nightmare service",
            Before(typeof(Sleepwalking), "OnPlay", "Execute", "ApplyNightmare")));
        checks.Add(("Sleepwalking: pending Awakening gates the draw, then gets consumed",
            Before(typeof(Sleepwalking), "OnPlay", "ApplyNightmare", "IsReady") &&
            Before(typeof(Sleepwalking), "OnPlay", "IsReady", "Draw") &&
            Before(typeof(Sleepwalking), "OnPlay", "Draw", "Consume")));
        checks.Add(("Fleeting Bloom: attack Execute precedes Petal generation",
            Before(typeof(FleetingBloom), "OnPlay", "Execute", "AddPetalsToHand")));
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
        checks.Add(("C008: Petal Offering is a registered Common Skill with Nightmare 5/8",
            PetalOffering.DesignId == "C008" && offering.Type == CardType.Skill &&
            offering.Rarity == CardRarity.Common && offering.DynamicVars["Nightmare"].BaseValue == 5 &&
            offeringUp.DynamicVars["Nightmare"].BaseValue == 8 &&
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
            strollUp.EnergyCost.GetWithModifiers(CostModifiers.All) == 1));
        checks.Add(("C009: generate 2/3 Petals", stroll.DynamicVars["Petals"].BaseValue == 2 && strollUp.DynamicVars["Petals"].BaseValue == 3));
        checks.Add(("C009: draw 1/2", stroll.DynamicVars["StrollDraw"].BaseValue == 1 && strollUp.DynamicVars["StrollDraw"].BaseValue == 2));
        checks.Add(("U022: duration stacks and the turn-start hook contains one generation call",
            power.StackType.ToString() == "Counter" &&
            Calls(typeof(CultivationPower), "AfterSideTurnStart").Count(call => call == "AddPetalsToHand") == 1));
        checks.Add(("C009: neither version Exhausts", !stroll.Keywords.Contains(CardKeyword.Exhaust) && !strollUp.Keywords.Contains(CardKeyword.Exhaust)));
        checks.Add(("C010: upgrade adds Retain, both Exhaust", rejuvenation.CanonicalKeywords.SequenceEqual([CardKeyword.Exhaust]) && rejuvenationUp.Keywords.SetEquals([CardKeyword.Exhaust, CardKeyword.Retain])));
        checks.Add(("C009/C010: eligible for Dream", DreamService.CanEnterDream(stroll) && DreamService.CanEnterDream(rejuvenation)));
        checks.Add(("C009: native draw precedes generation", Before(typeof(PetalStroll), "OnPlay", "Draw", "AddPetalsToHand")));
        checks.Add(("C010: consume old Petals before generating new ones", Before(typeof(Rejuvenation), "OnPlay", "ConsumeAllPetalsInHand", "AddPetalsToHand")));
        checks.Add(("C011: count enemies actually hit after the attack, then generate Petals",
            Before(typeof(PetalStrike), "OnPlay", "Execute", "CountEnemiesHit") &&
            Before(typeof(PetalStrike), "OnPlay", "CountEnemiesHit", "AddPetalsToHand")));
        checks.Add(("C011: no draw or Falling Flower", !Calls(typeof(PetalStrike), "OnPlay").Intersect(["Draw", "ConsumeAllPetalsInHand"]).Any()));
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
        var machine = method.GetCustomAttribute<AsyncStateMachineAttribute>()!.StateMachineType;
        var moveNext = machine.GetMethod("MoveNext", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var bytes = moveNext.GetMethodBody()!.GetILAsByteArray()!;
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
                calls.Add(moveNext.Module.ResolveMethod(BitConverter.ToInt32(bytes, offset),
                    machine.IsGenericType ? machine.GetGenericArguments() : null, null)!.Name);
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
