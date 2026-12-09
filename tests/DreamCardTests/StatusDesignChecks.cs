using System.Reflection;
using LadyAvalon.Cards.Common;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Nightmare;
using LadyAvalon.Mechanics.Petals;
using LadyAvalon.Mechanics.Shaping;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Scaffolding.Content;

internal static class StatusDesignChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var arts = new (ModPowerTemplate Power, string Asset)[]
        {
            (new ShapingDisplayPower(), "S001_Shaping"),
            (new TemporaryShapingDisplayPower(), "S002_Temporary Shaping"),
            (new NightmarePower(), "S003_Nightmare"),
            (new PetalGenerationBlockedPower(), "S004_Night Bloom"),
            (new InAFlashPower(), "S005_In a Flash"),
            (new NightlongVigilPower(), "S006_Nightlong Vigil"),
            (new WhisperingNightmaresPower(), "S007_Nightmare Whisper"),
            (new LucidDreamPower(), "S008_stream of consciousness"),
            (new BloomAndFadePower(), "S009_Bloom and Fade"),
            (new SmirkPower(), "S010_Smirk"),
            (new SmirkPlusPower(), "S010_Smirk"),
            (new FallenPetalsPower(), "S011_Fallen Petals"),
            (new FallenPetalsPlusPower(), "S011_Fallen Petals"),
            (new DreamCocoonPower(), "S012_Dream Cocoon"),
            (new LucidAwakeningPower(), "S013_Lucid Dream"),
            (new FleetingReveriePower(), "S015_Fleeting Reverie"),
            (new DaylongDreadPower(), "S016_Daylong Dread"),
            (new CursedBlossomPower(), "S017_Cursed Blossom"),
            (new NightmareFormPower(), "S018_Nightmare Form"),
            (new LingeringDreadPower(), "S019_Lingering Dread"),
            (new WindsOfAvalonPower(), "S020_Winds of Avalon"),
            (new IllusionistPower(), "S021_Illusionist"),
            (new WitheringGazePower(), "S022_Withering Gaze"),
            (new WakeUpServicePower(), "S023_Wake-Up Service"),
            (new ADayInBloomPower(), "S024_A Day in Bloom"),
            (new DreamguardPower(), "S025_Dreamguard"),
            (new CultivationPower(), "S026_Cultivation"),
            (new PursuitPower(), "S027_Pursuit"),
            (new ArrowbloomPower(), "S030_Arrowbloom"),
            (new ArrowbloomPlusPower(), "S030_Arrowbloom"),
        };
        foreach (var (power, asset) in arts)
            yield return ($"{asset} binds both official textures",
                power.CustomIconPath == $"res://LadyAvalon/images/powers/thumbnail/{asset}.png" &&
                power.CustomBigIconPath == $"res://LadyAvalon/images/powers/large/{asset}.png");

        var pursuit = new PursuitPower();
        var amount = typeof(PowerModel).GetField("_amount", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var recordApplication = typeof(PursuitPower).GetMethod("RecordApplication",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        var dueAmount = typeof(PursuitPower).GetMethod("GetDueAmount",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        int Due(int turn) => (int)dueAmount.Invoke(pursuit, [turn])!;
        amount.SetValue(pursuit, 11);
        recordApplication.Invoke(pursuit, [1, 4]);
        recordApplication.Invoke(pursuit, [1, 7]);
        yield return ("Pursuit stacks two hits on one target into one amount due next turn",
            Due(1) == 0 && Due(2) == 11 &&
            CommonBatchChecks.Calls(typeof(PursuitPower), "AfterSideTurnStart").Count(call => call == "ApplyNightmare") == 1);
        amount.SetValue(pursuit, 14);
        recordApplication.Invoke(pursuit, [2, 3]);
        var dueDuringTurnStart = Due(2);
        amount.SetValue(pursuit, 3);
        yield return ("Pursuit preserves a new turn-start play until the following turn",
            dueDuringTurnStart == 11 && Due(2) == 0 && Due(3) == 3);

        var newCards = new (CardModel Card, int Cost, int UpgradedCost, CardType Type)[]
        {
            (new Illusionist(), 2, 1, CardType.Power), (new WitheringGaze(), 1, 1, CardType.Power),
            (new LucidAwakening(), 2, 1, CardType.Power), (new Arrowbloom(), 1, 1, CardType.Skill),
            (new ADayInBloom(), 1, 1, CardType.Power), (new InAFlash(), 1, 1, CardType.Skill),
            (new NightlongVigil(), 0, 0, CardType.Skill)
        };
        foreach (var (card, cost, upgradedCost, kind) in newCards)
        {
            card.AfterCreated();
            var baseCost = card.EnergyCost.GetWithModifiers(CostModifiers.All);
            _ = card.Keywords;
            NativeUpgrade.Apply(card);
            yield return ($"{card.GetType().Name} registers the expected type and base/upgrade costs",
                card.Type == kind && baseCost == cost &&
                card.EnergyCost.GetWithModifiers(CostModifiers.All) == upgradedCost &&
                card.GetType().GetCustomAttributesData().Any(attribute => attribute.AttributeType.Name == "RegisterCardAttribute"));
        }

        yield return ("Nightmare Whisper stacks the amount and makes one application",
            new WhisperingNightmaresPower().StackType == PowerStackType.Counter &&
            CommonBatchChecks.Calls(typeof(WhisperingNightmaresPower), "AfterSideTurnStart")
                .Count(call => call == "ApplyNightmare") == 1);
        yield return ("R020 Lucid Dream is Rare, non-stacking, and marks the first eligible play",
            new LucidAwakening().Rarity == CardRarity.Rare &&
            new LucidAwakeningPower().StackType == PowerStackType.Single &&
            CommonBatchChecks.Before(typeof(LucidAwakeningPower), "BeforeCardPlayed", "IsFree", "Refresh"));
        yield return ("Illusionist handles an independent copy before the source is put to sleep",
            CommonBatchChecks.Before(typeof(DreamService), "ApplyDream", "BeforeDreamApplied", "SetState") &&
            CommonBatchChecks.Before(typeof(IllusionistPower), "BeforeDreamApplied", "CreateClone", "AddGeneratedCopyToHand"));
        yield return ("In a Flash sets the rule before applying Dream, then awakens after Dream commits",
            CommonBatchChecks.Before(typeof(InAFlash), "OnPlay", "Apply", "ApplyDream") &&
            CommonBatchChecks.Before(typeof(DreamService), "ApplyDream", "PublishApplied", "AwakenDream"));
        yield return ("In a Flash does not stack or extend into the next turn",
            new InAFlashPower().StackType == PowerStackType.Single &&
            CommonBatchChecks.Calls(typeof(InAFlashPower), "AfterSideTurnEndLate").Contains("Remove"));
        yield return ("Nightlong Vigil awakens before applying the non-stacking play limit",
            new NightlongVigilPower().DisplayAmount == 2 &&
            CommonBatchChecks.Before(typeof(NightlongVigil), "OnPlay", "AwakenDream", "Apply") &&
            CommonBatchChecks.Before(typeof(NightlongVigil), "OnPlay", "Any", "Apply"));
        yield return ("Arrowbloom caps each Falling Flower and keeps each pending effect independent",
            new ArrowbloomPower().InstanceType == PowerInstanceType.Instanced &&
            new ArrowbloomPlusPower().InstanceType == PowerInstanceType.Instanced &&
            CommonBatchChecks.Before(typeof(Arrowbloom), "OnPlay", "ResolveForCard", "Min") &&
            CommonBatchChecks.Before(typeof(ArrowbloomPowerBase), "AfterSideTurnStart", "Remove", "AddPetalArrowsToHand"));
        yield return ("Bloom and Fade copies show separate counters while Fleeting Reverie stacks",
            new BloomAndFadePower().InstanceType == PowerInstanceType.Instanced &&
            new BloomAndFadePower().StackType == PowerStackType.Counter &&
            new FleetingReveriePower().StackType == PowerStackType.Counter);
        var holiday = new ADayInBloom();
        holiday.AfterCreated();
        var extra = holiday.DynamicVars["ExtraPetals"].BaseValue;
        NativeUpgrade.Apply(holiday);
        yield return ("A Day in Bloom upgrades the virtual count from two to three and loses Innate",
            extra == 2 && holiday.DynamicVars["ExtraPetals"].BaseValue == 3 &&
            !holiday.Keywords.Contains(CardKeyword.Innate));
        yield return ("Virtual Petals affect the card's result without exhausting extra cards",
            CommonBatchChecks.Before(typeof(FallingFlowerService), "ResolveForCard", "GetBonus", "Resolve") &&
            CommonBatchChecks.Calls(typeof(FallingFlowerService), "ResolveForCard").Contains("get_EffectiveConsumedCount") &&
            CommonBatchChecks.Calls(typeof(FallingFlowerService), "ConsumeAllPetalsInHand").Contains("get_ConsumedCount"));
        yield return ("Unused Nourish and Imaginary Garden powers are no longer registered",
            typeof(ADayInBloomPower).Assembly.GetType("LadyAvalon.Cards.Uncommon.NourishPower") is null &&
            typeof(ADayInBloomPower).Assembly.GetType("LadyAvalon.Cards.Rare.ImaginaryGardenPower") is null);
    }
}
