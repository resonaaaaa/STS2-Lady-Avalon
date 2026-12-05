using System.Reflection;
using LadyAvalon.Cards.Common;
using LadyAvalon.Cards.Starter;
using LadyAvalon.Cards.Tokens;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

internal static class SecondUncommonChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var cards = new (CardModel Base, CardModel Upgraded, int BaseCost, int UpgradedCost)[]
        {
            (new SilentPetals(), new SilentPetals(), 2, 2),
            (new RousingBlow(), new RousingBlow(), 2, 2),
            (new Dreamshield(), new Dreamshield(), 1, 1),
            (new Phantasm(), new Phantasm(), 0, 0),
            (new LucidDream(), new LucidDream(), 1, 0)
        };
        foreach (var (card, upgraded, baseCost, upgradedCost) in cards)
        {
            card.AfterCreated();
            upgraded.AfterCreated();
            NativeUpgrade.Apply(upgraded);
            yield return ($"{card.GetType().Name}: Uncommon, registered, base and upgraded costs",
                card.Rarity == CardRarity.Uncommon &&
                card.GetType().GetCustomAttributesData().Any(attribute =>
                    attribute.AttributeType.Name == "RegisterCardAttribute" &&
                    Equals(attribute.ConstructorArguments[0].Value, typeof(LadyAvalon.LadyAvalonCardPool))) &&
                card.EnergyCost.GetWithModifiers(CostModifiers.All) == baseCost &&
                upgraded.EnergyCost.GetWithModifiers(CostModifiers.All) == upgradedCost);
        }

        yield return ("Silent Petals: 12/14 Block and 2/3 Energy",
            cards[0].Base.DynamicVars.Block.BaseValue == 12 && cards[0].Upgraded.DynamicVars.Block.BaseValue == 14 &&
            cards[0].Base.DynamicVars.Energy.BaseValue == 2 && cards[0].Upgraded.DynamicVars.Energy.BaseValue == 3);
        yield return ("Silent Petals: Block then Falling Flower then Energy",
            CommonBatchChecks.Before(typeof(SilentPetals), "OnPlay", "GainBlock", "ConsumeAllPetalsInHand") &&
            CommonBatchChecks.Before(typeof(SilentPetals), "OnPlay", "ConsumeAllPetalsInHand", "GainEnergy"));
        yield return ("Rousing Blow: 15/19 damage and can enter Dream",
            cards[1].Base.DynamicVars.Damage.BaseValue == 15 && cards[1].Upgraded.DynamicVars.Damage.BaseValue == 19 &&
            DreamService.CanEnterDream(cards[1].Base));
        yield return ("Rousing Blow: native attack resolves before the awakening",
            CommonBatchChecks.Before(typeof(RousingBlow), "OnPlay", "Execute", "ReduceDream"));
        yield return ("Dreamshield: 8/10 Block per grant",
            cards[2].Base.DynamicVars.Block.BaseValue == 8 && cards[2].Upgraded.DynamicVars.Block.BaseValue == 10);
        yield return ("Phantasm: both versions Exhaust",
            cards[3].Base.Keywords.Contains(CardKeyword.Exhaust) && cards[3].Upgraded.Keywords.Contains(CardKeyword.Exhaust));
        yield return ("Phantasm: selects canonicals from the character pool, upgrades the new instance before generation",
            CommonBatchChecks.Before(typeof(Phantasm), "OnPlay", "CardPool", "CreateCard") &&
            CommonBatchChecks.Before(typeof(Phantasm), "OnPlay", "CreateCard", "Upgrade") &&
            CommonBatchChecks.Before(typeof(Phantasm), "OnPlay", "Upgrade", "AddGeneratedCardToCombat"));
        yield return ("Phantasm: removes the selected Petal before combat generation",
            CommonBatchChecks.Before(typeof(Phantasm), "OnPlay", "RemoveFromCombat", "AddGeneratedCardToCombat"));
        var candidate = typeof(Phantasm).GetMethod("IsAttackCandidate", BindingFlags.Static | BindingFlags.NonPublic)!;
        bool IsCandidate(CardModel card) => (bool)candidate.Invoke(null, [card])!;
        var petalArrow = new PetalArrow();
        yield return ("Phantasm: Petal Arrow can be the input and is excluded from the output",
            PetalIdentity.IsPetal(petalArrow) && !IsCandidate(petalArrow));
        yield return ("Phantasm: accepts registered starter, common and uncommon attacks, excludes non-attacks",
            IsCandidate(new LadyAvalonStrike()) && IsCandidate(new AvalonSwordplay()) &&
            IsCandidate(new RousingBlow()) && !IsCandidate(new Petal()) && !IsCandidate(new Dreamshield()) &&
            !IsCandidate(new LucidDream()));
        yield return ("Lucid Dream: Power cannot enter Dream; native draw hook can chain",
            cards[4].Base.Type == CardType.Power && !DreamService.CanEnterDream(cards[4].Base) &&
            CommonBatchChecks.Before(typeof(LucidDreamPower), "AfterCardDrawn", "IsAsleep", "Draw"));
    }
}
