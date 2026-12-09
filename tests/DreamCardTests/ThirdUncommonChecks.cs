using System.Reflection;
using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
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
            yield return ($"{card.GetType().Name}: expected costs, Uncommon, registered",
                card.Rarity == CardRarity.Uncommon &&
                card.EnergyCost.GetWithModifiers(CostModifiers.All) == (card is BloomAndFade ? 2 : 1) &&
                upgraded.EnergyCost.GetWithModifiers(CostModifiers.All) == 1 &&
                card.GetType().GetCustomAttributesData().Any(attribute => attribute.AttributeType.Name == "RegisterCardAttribute"));
        }

        yield return ("Nightmare Cascade upgrades 6 to 8 damage",
            pairs[0].Base.DynamicVars.Damage.BaseValue == 6 && pairs[0].Upgraded.DynamicVars.Damage.BaseValue == 8);
        yield return ("Nightmare Cascade draws 1/2 after applying Nightmare",
            pairs[0].Base.DynamicVars["CascadeDraw"].BaseValue == 1 && pairs[0].Upgraded.DynamicVars["CascadeDraw"].BaseValue == 2 &&
            CommonBatchChecks.Before(typeof(NightmareCascade), "OnPlay", "ApplyNightmare", "Draw"));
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

        var bloom = new BloomAndFadePower();
        var record = typeof(BloomAndFadePower).GetMethod("TryRecordReward", BindingFlags.Instance | BindingFlags.NonPublic)!;
        bool TryReward(int turn, int petals) => (bool)record.Invoke(bloom, [turn, petals])!;
        yield return ("Bloom and Fade rewards once at six Petal exhausts and resets next turn",
            !TryReward(1, 5) && TryReward(1, 6) && !TryReward(1, 8) &&
            !TryReward(2, 2) && TryReward(2, 7) && !TryReward(2, 7));
        var progress = typeof(BloomAndFadePower).GetMethod("UpdateRemaining", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var secondBloom = new BloomAndFadePower();
        bool Shows(BloomAndFadePower power, int count) =>
            power.DisplayAmount == count && power.DynamicVars["RemainingPetals"].BaseValue == count;
        yield return ("Bloom and Fade starts each new status at six", Shows(bloom, 6) && Shows(secondBloom, 6));
        progress.Invoke(bloom, [2]);
        yield return ("Bloom and Fade updates its icon and description on the same instance",
            Shows(bloom, 4) && Shows(secondBloom, 6));
        progress.Invoke(secondBloom, [2]);
        yield return ("Multiple copies show the same progress when updated from the same turn history",
            Shows(bloom, 4) && Shows(secondBloom, 4));
        progress.Invoke(bloom, [9]);
        yield return ("Bloom and Fade never displays a negative remainder after the threshold", Shows(bloom, 0));
        progress.Invoke(bloom, [0]);
        yield return ("Bloom and Fade returns to six when the turn history clears", Shows(bloom, 6));
        yield return ("Bloom and Fade checks native exhaust history before queuing next-turn Energy",
            CommonBatchChecks.Before(typeof(BloomAndFadePower), "AfterCardExhausted", "IsPetal", "UpdateProgress") &&
            CommonBatchChecks.Calls(typeof(BloomAndFadePower), "CountConsumed").Contains("get_History") &&
            CommonBatchChecks.Before(typeof(BloomAndFadePower), "UpdateProgress", "CountConsumed", "TryRecordReward") &&
            CommonBatchChecks.Before(typeof(BloomAndFadePower), "UpdateProgress", "TryRecordReward", "Apply"));
        yield return ("Dreamflower applies Dream before generating Petals, without an Energy reward",
            CommonBatchChecks.Before(typeof(Dreamflower), "OnPlay", "ApplyDream", "ApplyKeyword") &&
            CommonBatchChecks.Before(typeof(Dreamflower), "OnPlay", "ApplyKeyword", "AddPetalsToHand") &&
            !CommonBatchChecks.Calls(typeof(Dreamflower), "OnPlay").Contains("GainEnergy"));
    }
}
