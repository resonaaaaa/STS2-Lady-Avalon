using System.Reflection;
using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Common;
using LadyAvalon.Cards.Tokens;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

var petal = new Petal();
var shield = new PetalShield();
var spring = new SpringMagic();
spring.AfterCreated();
var upgradedSpring = new SpringMagic();
upgradedSpring.AfterCreated();
typeof(SpringMagic).GetMethod("OnUpgrade", BindingFlags.Instance | BindingFlags.NonPublic)!
    .Invoke(upgradedSpring, null);
var poolFilter = typeof(LadyAvalon.LadyAvalonCardPool)
    .GetMethod("FilterThroughEpochs", BindingFlags.Instance | BindingFlags.NonPublic)!;
var rewardCandidates = ((IEnumerable<CardModel>)poolFilter.Invoke(
    new LadyAvalon.LadyAvalonCardPool(),
    [null, new CardModel[] { petal, new PetalArrow(), shield, spring }])!).ToArray();
var strike = new PetalStrike();
strike.AfterCreated();
var upgradedStrike = new PetalStrike();
upgradedStrike.AfterCreated();
typeof(PetalStrike).GetMethod("OnUpgrade", BindingFlags.Instance | BindingFlags.NonPublic)!
    .Invoke(upgradedStrike, null);
var arrow = new PetalArrow();
arrow.AfterCreated();
var upgradedArrow = new PetalArrow();
upgradedArrow.AfterCreated();
typeof(PetalArrow).GetMethod("OnUpgrade", BindingFlags.Instance | BindingFlags.NonPublic)!
    .Invoke(upgradedArrow, null);
var winds = new WindsOfAvalon();
winds.AfterCreated();
var firstEnemy = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
var secondEnemy = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
var blockedHit = new DamageResult(firstEnemy, ValueProp.Move) { BlockedDamage = 8 };
var landedHit = new DamageResult(secondEnemy, ValueProp.Move) { UnblockedDamage = 8 };
var checks = new (string Name, bool Passed)[]
{
    ("Petal design ID", Petal.DesignId == "TOKEN-01"),
    ("Petal type Status", petal.Type == CardType.Status),
    ("Petal rarity Status", petal.Rarity == CardRarity.Status),
    ("Petal unplayable", petal.CanonicalKeywords.Contains(CardKeyword.Unplayable)),
    ("Petal ethereal", petal.CanonicalKeywords.Contains(CardKeyword.Ethereal)),
    ("Petal cannot upgrade", petal.MaxUpgradeLevel == 0),
    ("Reward pool excludes Petal, Petal Arrow, and Petal Shield", rewardCandidates.Length == 1 && ReferenceEquals(rewardCandidates[0], spring)),
    ("Petal semantic marker", PetalIdentity.IsPetal(petal)),
    ("Other card not Petal", !PetalIdentity.IsPetal(spring)),
    ("Empty hand selects zero Petals", PetalIdentity.SelectPetals([]).Length == 0),
    ("Mixed hand selects only Petals", PetalIdentity.SelectPetals([spring, petal, new SpringMagic(), new Petal()]).Length == 2),
("One Petal selected", PetalIdentity.SelectPetals([spring, new Petal()]).Length == 1),
    ("Three Petals selected", PetalIdentity.SelectPetals([new Petal(), spring, new Petal(), new Petal()]).Length == 3),
    ("Five Petals selected, other card kept", PetalIdentity.SelectPetals([new Petal(), new Petal(), spring, new Petal(), new Petal(), new Petal()]).Length == 5),
    ("Petal Arrow design ID", PetalArrow.DesignId == "TOKEN-02"),
    ("Petal Arrow is Attack token", arrow.Type == CardType.Attack && arrow.Rarity == CardRarity.Token),
    ("Petal Arrow semantic marker", PetalIdentity.IsPetal(arrow)),
    ("Petal Arrow selected with Status Petal", PetalIdentity.SelectPetals([spring, petal, arrow]).Length == 2),
    ("Petal Arrow Ethereal", arrow.CanonicalKeywords.Contains(CardKeyword.Ethereal)),
    ("Petal Arrow Exhaust", arrow.CanonicalKeywords.Contains(CardKeyword.Exhaust)),
    ("Petal Arrow base damage 8", arrow.DynamicVars.Damage.BaseValue == 8),
    ("Petal Arrow upgraded damage 11", upgradedArrow.DynamicVars.Damage.BaseValue == 11),
    ("Petal Arrow cost 0", (int)typeof(CardModel).GetProperty("CanonicalEnergyCost", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(arrow)! == 0),
    ("Winds of Avalon design ID", WindsOfAvalon.DesignId == "R011"),
    ("Winds of Avalon rare Power", winds.Type == CardType.Power && winds.Rarity == CardRarity.Rare),
    ("Winds of Avalon base cost 3", winds.EnergyCost.GetWithModifiers(CostModifiers.All) == 3),
    ("Falling Flower recognizes Petals across all three card types",
        PetalIdentity.SelectPetals([spring, petal, arrow, shield]).SequenceEqual([petal, arrow, shield])),
    ("Petal Strike design ID", PetalStrike.DesignId == "C011"),
    ("Petal Strike attack and common", strike.Type == CardType.Attack && strike.Rarity == CardRarity.Common),
    ("Petal Strike cost 1", (int)typeof(CardModel).GetProperty("CanonicalEnergyCost", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(strike)! == 1),
    ("Petal Strike has no Exhaust keyword", !strike.CanonicalKeywords.Contains(CardKeyword.Exhaust)),
    ("Petal Strike base damage 8", strike.DynamicVars.Damage.BaseValue == 8),
    ("Petal Strike upgrade damage 11", upgradedStrike.DynamicVars.Damage.BaseValue == 11),
    ("Both Petal Strike versions target all enemies", strike.TargetType == TargetType.AllEnemies && upgradedStrike.TargetType == TargetType.AllEnemies),
    ("Petal Strike does not request Petals if nobody was hit", PetalStrike.CountEnemiesHit([]) == 0),
    ("Petal Strike counts a blocked hit", PetalStrike.CountEnemiesHit([blockedHit]) == 1),
    ("Petal Strike counts each enemy once", PetalStrike.CountEnemiesHit([blockedHit, landedHit, blockedHit]) == 2),
    ("Spring Magic design ID", SpringMagic.DesignId == "C006"),
    ("Spring Magic skill", spring.Type == CardType.Skill),
    ("Spring Magic common", spring.Rarity == CardRarity.Common),
    ("Spring Magic gains Block", spring.GainsBlock),
    ("Spring Magic base Block 7", spring.DynamicVars.Block.BaseValue == 7),
    ("Spring Magic upgraded Block 10", upgradedSpring.DynamicVars.Block.BaseValue == 10),
    ("Spring Magic cost 1", (int)typeof(CardModel)
        .GetProperty("CanonicalEnergyCost", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!
        .GetValue(spring)! == 1)
};
checks = checks.Concat(await PetalShowerChecks.Run()).ToArray();
foreach (var (name, passed) in checks)
    Console.WriteLine($"{(passed ? "PASS" : "FAIL")} {name}");
Console.WriteLine($"{checks.Count(x => x.Passed)}/{checks.Length} passed");
if (checks.Any(x => !x.Passed)) Environment.Exit(1);



