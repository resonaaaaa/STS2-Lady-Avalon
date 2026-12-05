using System.Reflection;
using LadyAvalon.Cards.Common;
using LadyAvalon.Cards.Tokens;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Petals;
using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

internal static class PetalShowerChecks
{
    public static async Task<(string Name, bool Passed)[]> Run()
    {
        var baseCard = new PetalShower();
        baseCard.AfterCreated();
        var upgraded = new PetalShower();
        upgraded.AfterCreated();
        typeof(PetalShower).GetMethod("OnUpgrade", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(upgraded, null);

        var cost = typeof(CardModel).GetProperty(
            "CanonicalEnergyCost", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;
        var filter = typeof(LadyAvalon.LadyAvalonCardPool).GetMethod(
            "FilterThroughEpochs", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var rewards = ((IEnumerable<CardModel>)filter.Invoke(
            new LadyAvalon.LadyAvalonCardPool(),
            [null, new CardModel[] { baseCard, new Petal() }])!).ToArray();
        var checks = new List<(string Name, bool Passed)>
        {
            ("Petal Shower ID C017", PetalShower.DesignId == "C017"),
            ("Petal Shower registered in Lady Avalon pool",
                typeof(PetalShower).GetCustomAttributesData().Any(a =>
                    a.AttributeType.Name == "RegisterCardAttribute") &&
                rewards.Length == 1 && ReferenceEquals(rewards[0], baseCard)),
            ("Petal Shower can enter Dream", DreamService.CanEnterDream(baseCard)),
            ("Petal Shower is Common Skill", baseCard.Type == CardType.Skill &&
                baseCard.Rarity == CardRarity.Common),
            ("Petal Shower base and upgrade cost 1",
                (int)cost.GetValue(baseCard)! == 1 && (int)cost.GetValue(upgraded)! == 1),
            ("Petal Shower has no Exhaust", !baseCard.CanonicalKeywords.Contains(CardKeyword.Exhaust)),
            ("Petal Shower is not a Petal", !PetalIdentity.IsPetal(baseCard)),
            ("Petal Shower uses native Block variable", baseCard.GainsBlock &&
                baseCard.DynamicVars.Block.BaseValue == 6 &&
                upgraded.DynamicVars.Block.BaseValue == 8),
            ("Petal selection keeps Shower and ordinary card",
                PetalIdentity.SelectPetals([new Petal(), new PetalArrow(),
                    baseCard, new SpringMagic()]).Length == 2)
        };

        foreach (var n in new[] { 0, 1, 2, 3, 5 })
        {
            foreach (var (label, card) in new[]
            {
                ("base", baseCard), ("upgraded", upgraded)
            })
            {
                var calls = new List<(int Index, decimal Amount)>();
                await PetalShower.GrantBlockForEachPetal(n, index =>
                {
                    calls.Add((index, card.DynamicVars.Block.BaseValue));
                    return Task.CompletedTask;
                });

                checks.Add(($"Petal Shower {label}: {n} Petals make {n} separate grants",
                    calls.Count == n &&
                    calls.Select(x => x.Index).SequenceEqual(Enumerable.Range(0, n)) &&
                    calls.All(x => x.Amount == card.DynamicVars.Block.BaseValue) &&
                    calls.Sum(x => x.Amount) == n * card.DynamicVars.Block.BaseValue));
            }
        }

        return checks.ToArray();
    }
}

