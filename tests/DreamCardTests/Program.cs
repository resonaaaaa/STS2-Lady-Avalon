using System.Reflection;
using LadyAvalon.Cards;
using LadyAvalon.Cards.Common;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Cards.Starter;
using LadyAvalon.Cards.Tokens;
using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

var checks = new List<(string Name, bool Passed)>();
void Check(string name, bool passed) => checks.Add((name, passed));
var findKeywordKeys = typeof(AvalonKeywordHoverTips)
    .GetMethod("FindKeywordKeys", BindingFlags.NonPublic | BindingFlags.Static)!;
IEnumerable<string> KeywordsOf(string description, bool hasDream = false) =>
    (IEnumerable<string>)findKeywordKeys.Invoke(null, [description, hasDream])!;
Check("Avalon card keyword tips appear once for each color-marked keyword",
    KeywordsOf("[purple]噩梦[/purple] [purple]噩梦[/purple] [gold]唤醒[/gold] [gold]塑造[/gold] " +
        "[purple]梦境[/purple] [purple][b]梦醒[/b][/purple] [blue][b]落花[/b][/blue]").SequenceEqual(
        ["AWAKENING", "FALLING_FLOWER", "NIGHTMARE", "DREAM", "AWAKEN", "SHAPING"]));
Check("English descriptions distinguish Awakening from the Awaken action",
    KeywordsOf("[purple][b]Awakening[/b][/purple] [gold]awakened[/gold] [purple]dreaming[/purple]")
        .SequenceEqual(["AWAKENING", "DREAM", "AWAKEN"]));
Check("A card gains the Dream tip from its state even without static Dream text",
    KeywordsOf("", hasDream: true).SequenceEqual(["DREAM"]) &&
    KeywordsOf("[purple]Dream[/purple]", hasDream: true).SequenceEqual(["DREAM"]));
Check("Unmarked strings and native tags do not add Avalon keyword tips",
    !KeywordsOf("Nightmare, Shaping and [gold]Fatal[/gold]").Any());
var findPetalPreviews = typeof(AvalonKeywordHoverTips)
    .GetMethod("FindPetalPreviews", BindingFlags.NonPublic | BindingFlags.Static)!;
IEnumerable<string> PetalPreviewsOf(string description, bool upgraded) =>
    ((System.Collections.IEnumerable)findPetalPreviews.Invoke(null, [description, upgraded])!)
        .Cast<object>().Select(item => item.ToString()!);
const string petalPreviews = "[gold]花瓣[/gold] [gold]花瓣[/gold] [gold]花之盾[/gold] " +
    "{IfUpgraded:show:升级版【[green]花之矢[/green]】|【[gold]花之矢[/gold]】}";
Check("Repeated token names are deduplicated and the base card previews a normal Petal Arrow",
    PetalPreviewsOf(petalPreviews, false).ToHashSet().SetEquals(["Petal", "Shield", "Arrow"]));
Check("The upgraded card only previews the upgraded Petal Arrow",
    PetalPreviewsOf(petalPreviews, true).ToHashSet().SetEquals(["Petal", "Shield", "UpgradedArrow"]));
static T NewCard<T>() where T : CardModel, new()
{
    var card = new T();
    card.AfterCreated();
    return card;
}
var catnap = NewCard<Catnap>();
var catnapUp = NewCard<Catnap>();
NativeUpgrade.Apply(catnapUp);
var silhouette = NewCard<HerosSilhouette>();
var silhouetteUp = NewCard<HerosSilhouette>();
_ = silhouetteUp.Keywords;
NativeUpgrade.Apply(silhouetteUp);
var rise = NewCard<RiseAndShine>();
var riseUp = NewCard<RiseAndShine>();
NativeUpgrade.Apply(riseUp);
var cost = typeof(CardModel).GetProperty("CanonicalEnergyCost", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
Check("C001 Block 8/11", catnap.DynamicVars.Block.BaseValue == 8 && catnapUp.DynamicVars.Block.BaseValue == 11);
var avalon = new LadyAvalon.LadyAvalonCharacter();
Check("Lady Avalon starts with 75 HP", avalon.StartingHp == 75);
Check("Lady Avalon exposes the custom HUD portrait through the icon and texture APIs",
    avalon.CustomIconPath == "res://LadyAvalon/images/ui/lady_avalon_hud_icon.png" &&
    avalon.CustomIconTexturePath == avalon.CustomIconPath);
Check("C001 costs 1 and cannot enter Dream", (int)cost.GetValue(catnap)! == 1 && !DreamService.CanEnterDream(catnap));
Check("C002 costs 0, exhausts, can enter Dream", (int)cost.GetValue(silhouette)! == 0 && silhouette.CanonicalKeywords.Contains(CardKeyword.Exhaust) && DreamService.CanEnterDream(silhouette));
Check("C002 upgraded instance removes Exhaust", silhouetteUp.IsUpgraded && !silhouetteUp.Keywords.Contains(CardKeyword.Exhaust));
Check("C002 grants 3 temporary Shaping in both versions", silhouette.DynamicVars["Shaping"].BaseValue == 3 &&
    silhouetteUp.DynamicVars["Shaping"].BaseValue == 3);
Check("C003 costs 0, can enter Dream", (int)cost.GetValue(rise)! == 0 && DreamService.CanEnterDream(rise));
Check("C003 upgrade costs 0 and neither version grants Block", riseUp.EnergyCost.GetWithModifiers(CostModifiers.All) == 0 &&
    !rise.GainsBlock && !riseUp.GainsBlock);
Check("C003 reduces Dream, then draws and gains Energy",
    CommonBatchChecks.Before(typeof(RiseAndShine), "OnPlay", "ReduceDream", "Draw") &&
    CommonBatchChecks.Before(typeof(RiseAndShine), "OnPlay", "Draw", "GainEnergy"));
Check("C003 reduces Dream by 2 and draws 2 cards on either version",
    rise.DynamicVars["DreamReduction"].BaseValue == 2 && riseUp.DynamicVars["DreamReduction"].BaseValue == 2 &&
    rise.DynamicVars["DrawCount"].BaseValue == 2 && riseUp.DynamicVars["DrawCount"].BaseValue == 2);
Check("C003 gains Retain only on upgrade", !rise.Keywords.Contains(CardKeyword.Retain) &&
    riseUp.Keywords.Contains(CardKeyword.Retain));
var invitation = NewCard<DreamInvitation>();
var invitationUp = NewCard<DreamInvitation>();
NativeUpgrade.Apply(invitationUp);
Check("START-01 costs 0 and gains 4/7 Block before applying Dream",
    invitation.EnergyCost.GetWithModifiers(CostModifiers.All) == 0 &&
    invitationUp.EnergyCost.GetWithModifiers(CostModifiers.All) == 0 &&
    invitation.DynamicVars.Block.BaseValue == 4 && invitationUp.DynamicVars.Block.BaseValue == 7 &&
    CommonBatchChecks.Before(typeof(DreamInvitation), "OnPlay", "GainBlock", "ApplyDream"));
Check("all three Common Skills", new CardModel[] { catnap, silhouette, rise }.All(c => c.Type == CardType.Skill && c.Rarity == CardRarity.Common));
Check("all three registered", new[] { typeof(Catnap), typeof(HerosSilhouette), typeof(RiseAndShine) }.All(t => t.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute")));
Check("Status Petal cannot enter Dream", !DreamService.CanEnterDream(new Petal()));
Check("direct ApplyDream rejects Status without state", !await DreamService.ApplyDream(new Petal(), 1));
var arrow = new PetalArrow();
Check("Ethereal attack Petal Arrow can enter Dream", arrow.CanonicalKeywords.Contains(CardKeyword.Ethereal) && DreamService.CanEnterDream(arrow));
var winds = NewCard<WindsOfAvalon>();
var windsUp = NewCard<WindsOfAvalon>();
NativeUpgrade.Apply(windsUp);
Check("Power cannot enter Dream", !DreamService.CanEnterDream(winds));
Check("R011 costs 3, then 2 after upgrading", winds.EnergyCost.GetWithModifiers(CostModifiers.All) == 3 &&
    windsUp.EnergyCost.GetWithModifiers(CostModifiers.All) == 2);
Check("R011 generates Petal Shields at turn start",
    CommonBatchChecks.Calls(typeof(WindsOfAvalonPower), "AfterSideTurnStart").Contains("AddPetalShieldsToHand") &&
    !CommonBatchChecks.Calls(typeof(WindsOfAvalonPower), "AfterSideTurnStart").Contains("AddPetalArrowsToHand"));
var shield = NewCard<PetalShield>();
var shieldUp = NewCard<PetalShield>();
_ = shieldUp.Keywords;
NativeUpgrade.Apply(shieldUp);
Check("TOKEN-03 is a zero-cost Skill token", PetalShield.DesignId == "TOKEN-03" && shield.Type == CardType.Skill &&
    shield.Rarity == CardRarity.Token && shield.TargetType == TargetType.Self &&
    shield.EnergyCost.GetWithModifiers(CostModifiers.All) == 0 && shieldUp.EnergyCost.GetWithModifiers(CostModifiers.All) == 0);
Check("Petal Shield keeps Ethereal and Exhaust on upgrade", shield.Keywords.SetEquals([CardKeyword.Ethereal, CardKeyword.Exhaust]) &&
    shieldUp.Keywords.SetEquals([CardKeyword.Ethereal, CardKeyword.Exhaust]));
Check("Petal Shield gains 7/10 Block and can enter Dream", shield.GainsBlock && shield.DynamicVars.Block.BaseValue == 7 &&
    shieldUp.DynamicVars.Block.BaseValue == 10 && DreamService.CanEnterDream(shield));
Check("Petal Shield gains Block before drawing",
    CommonBatchChecks.Before(typeof(PetalShield), "OnPlay", "GainBlock", "Draw"));
Check("Rise and Shine inherits ordinary playability", typeof(RiseAndShine).GetProperty("IsPlayable", BindingFlags.Instance | BindingFlags.NonPublic)!.DeclaringType == typeof(CardModel));

var stateA = new DreamState { HasDreamState = true, RemainingLayers = 2, PendingDamageBonus = 12 };
var stateB = new DreamState { HasDreamState = true, RemainingLayers = 3, PendingDamageBonus = 8 };
Check("2 to 1 does not awaken", !DreamService.ReduceState(stateA, 1) && stateA.RemainingLayers == 1 && stateA.PendingDamageBonus == 12);
Check("same-name cards can hold separate states", stateB.RemainingLayers == 3 && stateB.PendingDamageBonus == 8);
Check("1 to 0 awakens and keeps pending bonus", DreamService.ReduceState(stateA, 1) && stateA.RemainingLayers == 0 && stateA.HasDreamState && stateA.PendingDamageBonus == 12);
Check("awakened card does not awaken twice", !DreamService.ReduceState(stateA, 1) && stateA.RemainingLayers == 0);
stateA.RemainingLayers = 4;
stateA.PendingDamageBonus += 10;
Check("reapplied Dream keeps old bonus", DreamService.ReduceState(stateA, 5) && stateA.RemainingLayers == 0 && stateA.PendingDamageBonus == 22);
Check("no Dream does not reduce", !DreamService.ReduceState(new DreamState(), 1));
Check("zero reduction rejected", Throws<ArgumentOutOfRangeException>(() => DreamService.ReduceState(stateB, 0)));
checks.AddRange(await CommonBatchChecks.Run());
checks.AddRange(LaterCommonChecks.Run());
checks.AddRange(FirstUncommonChecks.Run());
checks.AddRange(SecondUncommonChecks.Run());
checks.AddRange(ThirdUncommonChecks.Run());
checks.AddRange(FourthUncommonChecks.Run());
checks.AddRange(FifthUncommonChecks.Run());
checks.AddRange(FirstRareChecks.Run());
checks.AddRange(SecondRareChecks.Run());
checks.AddRange(ThirdRareChecks.Run());
checks.AddRange(PotionChecks.Run());
checks.AddRange(RelicChecks.Run());
checks.AddRange(StatusDesignChecks.Run());
checks.AddRange(AncientCardChecks.Run());
var commonCosts = new (CardModel Card, int Base, int Upgraded)[]
{
    (new Catnap(), 1, 1), (new HerosSilhouette(), 0, 0), (new RiseAndShine(), 0, 0),
    (new Sleepwalking(), 1, 1), (new SweetDreams(), 0, 0), (new SpringMagic(), 1, 1),
    (new FleetingBloom(), 1, 1), (new PetalOffering(), 1, 1), (new PetalStroll(), 1, 0),
    (new Rejuvenation(), 0, 0), (new PetalStrike(), 1, 1), (new Afterglow(), 2, 2),
    (new Dreamguard(), 1, 1), (new SleepTight(), 1, 1), (new OnEdge(), 1, 1),
    (new GentleWake(), 0, 0), (new WakeOfDread(), 0, 0), (new PetalEdge(), 1, 1),
    (new PetalDrift(), 0, 0), (new AvalonSwordplay(), 2, 2)
};
foreach (var (card, baseCost, upgradedCost) in commonCosts)
{
    card.AfterCreated();
    var actualBaseCost = card.EnergyCost.GetWithModifiers(CostModifiers.All);
    NativeUpgrade.Apply(card);
    var actualUpgradedCost = card.EnergyCost.GetWithModifiers(CostModifiers.All);
    Check($"{card.GetType().Name}: base/upgraded cost {baseCost}/{upgradedCost}",
        actualBaseCost == baseCost && actualUpgradedCost == upgradedCost);
    if (card is SpringMagic)
        Check("C006 native upgrade gives 11 Block", card.DynamicVars.Block.BaseValue == 11);
    if (card is PetalStrike)
        Check("C011 native upgrade gives 3 damage per hit to all enemies", card.DynamicVars.Damage.BaseValue == 3 && card.TargetType == TargetType.AllEnemies);
}
foreach (var (name, passed) in checks) Console.WriteLine($"{(passed ? "PASS" : "FAIL")} {name}");
Console.WriteLine($"{checks.Count(c => c.Passed)}/{checks.Count} passed");
if (checks.Any(c => !c.Passed)) Environment.ExitCode = 1;

static bool Throws<T>(Action action) where T : Exception
{
    try { action(); return false; }
    catch (T) { return true; }
}
