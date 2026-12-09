using LadyAvalon;
using LadyAvalon.Potions;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Models;

internal static class PotionChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var specifications = new (PotionModel Potion, PotionRarity Rarity, PotionUsage Usage, TargetType Target, string Variable, int Value)[]
        {
            (new BloomPotion(), PotionRarity.Common, PotionUsage.CombatOnly, TargetType.Self, "Petals", 3),
            (new NightmareDrink(), PotionRarity.Uncommon, PotionUsage.CombatOnly, TargetType.AllEnemies, "Nightmare", 15),
            (new AvalonsBlend(), PotionRarity.Rare, PotionUsage.AnyTime, TargetType.Self, "Heal", 10)
        };

        foreach (var (potion, rarity, usage, target, variable, value) in specifications)
        {
            var type = potion.GetType();
            yield return ($"{type.Name}: Lady Avalon potion pool, rarity and use conditions",
                potion.Rarity == rarity && potion.Usage == usage && potion.TargetType == target &&
                type.GetCustomAttributesData().Any(attribute => attribute.AttributeType.Name == "RegisterPotionAttribute" &&
                    Equals(attribute.ConstructorArguments[0].Value, typeof(LadyAvalonPotionPool))));
            yield return ($"{type.Name}: {variable} value is {value}", potion.DynamicVars[variable].BaseValue == value);
        }

        yield return ("P001 generates through the shared hand-limit and Petal event pipeline",
            CommonBatchChecks.Calls(typeof(BloomPotion), "OnUse").Contains("AddPetalsToHand"));
        yield return ("P002 enumerates enemies and applies through the shared Nightmare pipeline",
            CommonBatchChecks.Before(typeof(NightmareDrink), "OnUse", "get_Enemies", "ApplyNightmare") &&
            CommonBatchChecks.Before(typeof(NightmareDrink), "OnUse", "get_IsOverOrEnding", "ApplyNightmare"));
        yield return ("P003 heals in any room before testing combat and awakening hand cards",
            CommonBatchChecks.Before(typeof(AvalonsBlend), "OnUse", "Heal", "get_CombatState") &&
            CommonBatchChecks.Before(typeof(AvalonsBlend), "OnUse", "get_IsInProgress", "AwakenDream") &&
            CommonBatchChecks.Before(typeof(AvalonsBlend), "OnUse", "IsAsleep", "AwakenDream"));
    }
}
