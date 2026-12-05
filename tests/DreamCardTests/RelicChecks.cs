using System.Reflection;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using LadyAvalon.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

internal static class RelicChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var relics = new (RelicModel Relic, RelicRarity Rarity)[]
        {
            (new FlowerWand(), RelicRarity.Starter),
            (new StaffOfAvalon(), RelicRarity.Ancient),
            (new SoothingIncense(), RelicRarity.Common),
            (new CrownOfThorns(), RelicRarity.Uncommon),
            (new HorrorComic(), RelicRarity.Uncommon),
            (new AnnoyingAlarmClock(), RelicRarity.Rare),
            (new TinyPottedPlant(), RelicRarity.Rare),
            (new CathPalug(), RelicRarity.Rare),
            (new EverlastingBouquet(), RelicRarity.Shop)
        };
        foreach (var (relic, rarity) in relics)
        {
            var type = relic.GetType();
            yield return ($"{type.Name}: correct rarity and registration in Lady Avalon relic pool",
                relic.Rarity == rarity && type.GetCustomAttributesData().Any(attribute =>
                    attribute.AttributeType.Name == "RegisterRelicAttribute" &&
                    Equals(attribute.ConstructorArguments[0].Value, typeof(LadyAvalon.LadyAvalonRelicPool))));
        }

        yield return ("Orobas refines the existing starter relic into the Ancient staff",
            typeof(FlowerWand).GetCustomAttributesData().Any(attribute =>
                attribute.AttributeType.Name == "RegisterTouchOfOrobasRefinementAttribute" &&
                Equals(attribute.ConstructorArguments[0].Value, typeof(StaffOfAvalon))) &&
            Shaping(new FlowerWand()) == 3 && Shaping(new StaffOfAvalon()) == 5);

        yield return ("Incense runs after a successful Dream application is recorded",
            CommonBatchChecks.Before(typeof(DreamService), "ApplyDream", "PublishApplied", "AfterDreamApplied") &&
            CommonBatchChecks.Calls(typeof(SoothingIncense), "AfterDreamApplied").Contains("GainBlock"));

        yield return ("Crown resolves from completed Falling Flower after the actual exhausts",
            CommonBatchChecks.Before(typeof(FallingFlowerService), "ConsumeAllPetalsInHand", "Exhaust", "AfterFallingFlower") &&
            CommonBatchChecks.Calls(typeof(CrownOfThorns), "AfterFallingFlower").Contains("Damage"));

        yield return ("Horror Comic checks Nightmare and uses native temporary Strength",
            typeof(HorrorComicStrengthPower).BaseType?.Name == "TemporaryStrengthPower" &&
            CommonBatchChecks.Before(typeof(HorrorComic), "AfterSideTurnStartLate", "Any", "Apply"));

        yield return ("Alarm Clock gains Block after a card wakes from an explicit effect",
            CommonBatchChecks.Before(typeof(DreamService), "ReduceDream", "ReduceDreamCore", "RewardActiveAwakening") &&
            CommonBatchChecks.Before(typeof(DreamService), "AwakenDream", "ReduceDreamCore", "RewardActiveAwakening") &&
            CommonBatchChecks.Calls(typeof(AnnoyingAlarmClock), "AfterActiveAwakening").Contains("GainBlock"));

        yield return ("A new Plant starts at zero and exposes a counter",
            new TinyPottedPlant() is { ShowCounter: true, DisplayAmount: 0 });
        yield return ("Plant awards every complete group of ten and retains the remainder",
            Count(7, 0) == (0, 7) && Count(9, 1) == (1, 0) &&
            Count(7, 5) == (1, 2) && Count(8, 25) == (3, 3));
        yield return ("Plant records actual generation and updates its counter before granting Energy",
            CommonBatchChecks.Before(typeof(PetalService), "PublishGeneration", "get_ActualCount", "AfterPetalGeneration") &&
            CommonBatchChecks.Before(typeof(TinyPottedPlant), "AfterPetalGeneration", "Set", "GainEnergy"));

        yield return ("Cath Palug uses a deferred draw Power",
            CommonBatchChecks.Before(typeof(CathPalug), "AfterSideTurnEndLate", "All", "Apply"));
        yield return ("Bouquet uses the native hand-generation service at player turn start",
            CommonBatchChecks.Calls(typeof(EverlastingBouquet), "AfterPlayerTurnStart").Contains("AddPetalsToHand"));
    }

    private static int Shaping(RelicModel relic) =>
        (int)relic.GetType().GetProperty("StartingShaping", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(relic)!;

    private static (int Rewards, int Remainder) Count(int progress, int generated) =>
        ((int, int))typeof(TinyPottedPlant)
            .GetMethod("CountRewards", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, [progress, generated])!;
}
