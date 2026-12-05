using System.Reflection;
using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

internal static class ThirdUncommonChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var pairs = new (CardModel Base, CardModel Upgraded)[]
        {
            (new NightmareCascade(), new NightmareCascade()), (new BloomAndFade(), new BloomAndFade()),
            (new Dreamflower(), new Dreamflower()), (new DeepSlumber(), new DeepSlumber()), (new Smirk(), new Smirk())
        };
        foreach (var (card, upgraded) in pairs)
        {
            card.AfterCreated();
            upgraded.AfterCreated();
            _ = upgraded.Keywords;
            NativeUpgrade.Apply(upgraded);
            yield return ($"{card.GetType().Name}: 1/1, Uncommon, registered",
                card.Rarity == CardRarity.Uncommon &&
                card.EnergyCost.GetWithModifiers(CostModifiers.All) == 1 &&
                upgraded.EnergyCost.GetWithModifiers(CostModifiers.All) == 1 &&
                card.GetType().GetCustomAttributesData().Any(attribute => attribute.AttributeType.Name == "RegisterCardAttribute"));
        }

        yield return ("Nightmare Cascade upgrades 6 to 8 damage",
            pairs[0].Base.DynamicVars.Damage.BaseValue == 6 && pairs[0].Upgraded.DynamicVars.Damage.BaseValue == 8);
        yield return ("Nightmare Cascade draws 1/2 after applying Nightmare",
            pairs[0].Base.DynamicVars["CascadeDraw"].BaseValue == 1 && pairs[0].Upgraded.DynamicVars["CascadeDraw"].BaseValue == 2 &&
            CommonBatchChecks.Before(typeof(NightmareCascade), "OnPlay", "ApplyNightmare", "Draw"));
        yield return ("Bloom and Fade upgrades 2 to 3 Petals",
            pairs[1].Base.DynamicVars["Petals"].BaseValue == 2 && pairs[1].Upgraded.DynamicVars["Petals"].BaseValue == 3);
        yield return ("Dreamflower upgrades 2 to 3 Petals; cannot enter Dream",
            pairs[2].Base.DynamicVars["Petals"].BaseValue == 2 && pairs[2].Upgraded.DynamicVars["Petals"].BaseValue == 3 &&
            !DreamService.CanEnterDream(pairs[2].Base));
        yield return ("Deep Slumber gains Retain on the upgraded instance; cannot enter Dream",
            !pairs[3].Base.Keywords.Contains(CardKeyword.Retain) && pairs[3].Upgraded.Keywords.Contains(CardKeyword.Retain) &&
            !DreamService.CanEnterDream(pairs[3].Base));
        yield return ("Smirk upgrades 3 to 4 Block",
            pairs[4].Base.DynamicVars["SmirkBlock"].BaseValue == 3 && pairs[4].Upgraded.DynamicVars["SmirkBlock"].BaseValue == 4);

        // Only identity is needed for the native damage records in this standalone test.
        var target = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
        var other = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
        var convert = typeof(NightmareCascade).GetMethod("NightmareFromAttack", BindingFlags.Static | BindingFlags.NonPublic)!;
        int Convert(params DamageResult[] results) => (int)convert.Invoke(null, [results, target])!;
        yield return ("Cascade: full Block and other receivers yield zero Nightmare",
            Convert(new DamageResult(target, ValueProp.Move) { BlockedDamage = 8 },
                new DamageResult(other, ValueProp.Move) { UnblockedDamage = 7 }) == 0);
        yield return ("Cascade: partial Block and overkill do not increase Nightmare",
            Convert(new DamageResult(target, ValueProp.Move) { BlockedDamage = 3, UnblockedDamage = 7, OverkillDamage = 2 }) == 5);

        var recordType = typeof(FallingFlowerService).GetNestedType("TurnRecord", BindingFlags.NonPublic)!;
        var record = Activator.CreateInstance(recordType, nonPublic: true)!;
        var complete = recordType.GetMethod("RecordCompletion", BindingFlags.Instance | BindingFlags.NonPublic)!;
        bool Mark(int turn) => (bool)complete.Invoke(record, [turn])!;
        yield return ("Bloom and Fade records the first completion even before the power is present, then resets next turn",
            Mark(1) && !Mark(1) && Mark(2) && !Mark(2));
        yield return ("Dreamflower applies Dream before generating Petals, without an Energy reward",
            CommonBatchChecks.Before(typeof(Dreamflower), "OnPlay", "ApplyDream", "AddPetalsToHand") &&
            !CommonBatchChecks.Calls(typeof(Dreamflower), "OnPlay").Contains("GainEnergy"));
    }
}
