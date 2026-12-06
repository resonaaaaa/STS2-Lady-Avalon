using System.Reflection;
using LadyAvalon.Cards.Common;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

internal static class FirstUncommonChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var checks = new List<(string, bool)>();
        var cost = typeof(CardModel).GetProperty("CanonicalEnergyCost", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        foreach (var (type, energy, kind, rarity) in new[] {
            (typeof(PetalDrift),0,CardType.Skill,CardRarity.Common),
            (typeof(AvalonSwordplay),2,CardType.Attack,CardRarity.Common),
            (typeof(SleeplessNight),2,CardType.Skill,CardRarity.Uncommon),
            (typeof(Dreadmark),1,CardType.Attack,CardRarity.Uncommon),
            (typeof(DreamUnraveling),2,CardType.Skill,CardRarity.Uncommon),
            (typeof(NightmaresGrasp),1,CardType.Attack,CardRarity.Uncommon),
            (typeof(WhisperingNightmares),1,CardType.Power,CardRarity.Uncommon) })
        {
            var card = (CardModel)Activator.CreateInstance(type)!; card.AfterCreated();
            var up = (CardModel)Activator.CreateInstance(type)!; up.AfterCreated();
            NativeUpgrade.Apply(up);
            checks.Add(($"{type.Name}: registered, cost and rarity", (int)cost.GetValue(card)! == energy &&
                card.Type == kind && card.Rarity == rarity && type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute")));
            checks.Add(($"{type.Name}: Dream eligibility and no Exhaust", DreamService.CanEnterDream(card) == (kind != CardType.Power) && !card.CanonicalKeywords.Contains(CardKeyword.Exhaust)));
            if (card is PetalDrift)
                checks.Add(("C019 Petal Traveler is a self Skill granting 6/9 Block",
                    card.TargetType == TargetType.Self && up.TargetType == TargetType.Self &&
                    card.DynamicVars.Block.BaseValue == 6 && up.DynamicVars.Block.BaseValue == 9 &&
                    card.GainsBlock && up.GainsBlock));
            if (card is AvalonSwordplay) checks.Add(("Avalon Swordplay damage 11/13 with a native random target",
                card.TargetType == TargetType.RandomEnemy && card.DynamicVars.Damage.BaseValue == 11 && up.DynamicVars.Damage.BaseValue == 13 &&
                CommonBatchChecks.Before(typeof(AvalonSwordplay), "OnPlay", "TargetingRandomOpponents", "Execute")));
            if (card is SleeplessNight) checks.Add(("Sleepless Night Nightmare 21/28", card.DynamicVars["Nightmare"].BaseValue == 21 && up.DynamicVars["Nightmare"].BaseValue == 28));
            if (card is Dreadmark) checks.Add(("Dreadmark damage 10/13", card.DynamicVars.Damage.BaseValue == 10 && up.DynamicVars.Damage.BaseValue == 13));
            if (card is DreamUnraveling) checks.Add(("Dream Unraveling Block 9/12", card.DynamicVars.Block.BaseValue == 9 && up.DynamicVars.Block.BaseValue == 12));
            if (card is NightmaresGrasp)
                checks.Add(("Dreamfall damage 12/15, draw 2/3 and Dream 2",
                    card.DynamicVars.Damage.BaseValue == 12 && up.DynamicVars.Damage.BaseValue == 15 &&
                    card.DynamicVars["DrawCount"].BaseValue == 2 && up.DynamicVars["DrawCount"].BaseValue == 3 &&
                    card.DynamicVars["DreamLayers"].BaseValue == 2 && up.DynamicVars["DreamLayers"].BaseValue == 2));
            if (card is WhisperingNightmares) checks.Add(("Nightmare Whisper 6/9 per turn", card.DynamicVars["Nightmare"].BaseValue == 6 && up.DynamicVars["Nightmare"].BaseValue == 9));
        }
        var a = new Dreadmark(); a.AfterCreated();
        var b = new Dreadmark(); b.AfterCreated();
        var upgradedDreadmark = new Dreadmark(); upgradedDreadmark.AfterCreated();
        NativeUpgrade.Apply(upgradedDreadmark);
        var mark = typeof(Dreadmark).GetMethod("RecordAwakening", BindingFlags.Static | BindingFlags.NonPublic)!;
        var consume = typeof(Dreadmark).GetMethod("ConsumeAwakening", BindingFlags.Static | BindingFlags.NonPublic)!;
        checks.Add(("Dreadmark unawakened debuffs 1", Dreadmark.DebuffAmount(a) == 1));
        mark.Invoke(null, [a]);
        checks.Add(("Dreadmark awakening enhances only this instance", Dreadmark.DebuffAmount(a) == 2 && Dreadmark.DebuffAmount(b) == 1));
        checks.Add(("Upgraded Dreadmark debuffs are 2, or 3 after awakening",
            Dreadmark.DebuffAmount(upgradedDreadmark) == 2 &&
            upgradedDreadmark.DynamicVars["AwakenedDebuff"].BaseValue == 3));
        mark.Invoke(null, [upgradedDreadmark]);
        checks.Add(("Upgraded Dreadmark uses the awakened debuff value", Dreadmark.DebuffAmount(upgradedDreadmark) == 3));
        mark.Invoke(null, [a]);
        checks.Add(("Dreadmark repeated awakenings remain fixed at 2", Dreadmark.DebuffAmount(a) == 2));
        consume.Invoke(null, [a]);
        checks.Add(("Dreadmark next play clears enhancement", Dreadmark.DebuffAmount(a) == 1));
        checks.Add(("Petal Traveler grants Block before generating into the discard pile",
            CommonBatchChecks.Before(typeof(PetalDrift), "OnPlay", "GainBlock", "AddPetalsToDiscard") &&
            !CommonBatchChecks.Calls(typeof(PetalDrift), "OnPlay").Intersect(["AddPetalsToHand", "ConsumeAllPetalsInHand", "Execute"]).Any()));
        checks.Add(("Dreadmark records Nightmare before attacking and applies debuffs afterward",
            CommonBatchChecks.Before(typeof(Dreadmark), "OnPlay", "GetNightmare", "Execute") &&
            CommonBatchChecks.Before(typeof(Dreadmark), "OnPlay", "Execute", "Apply")));
        checks.Add(("Dreadmark debuffs precede enhancement clearing", CommonBatchChecks.Before(typeof(Dreadmark),"OnPlay","Apply","ConsumeAwakening")));
        checks.Add(("Dream Unraveling base Block precedes Nightmare", CommonBatchChecks.Before(typeof(DreamUnraveling),"OnPlay","GainBlock","TriggerNightmare")));
        checks.Add(("Dreamfall attacks, then draws, and leaves the new Dream to the settlement hook",
            CommonBatchChecks.Before(typeof(NightmaresGrasp), "OnPlay", "Execute", "Draw") &&
            !CommonBatchChecks.Calls(typeof(NightmaresGrasp), "OnPlay").Intersect(["ApplyDream", "TriggerNightmare"]).Any()));
        checks.Add(("Dreamfall applies its next Dream after the prior bonus is cleared",
            CommonBatchChecks.Before(typeof(DreamSettlement), "AfterCardOnPlay", "ClearState", "ApplyDream") &&
            (int)typeof(NightmaresGrasp).GetField("DreamLayersAfterPlay", BindingFlags.Static | BindingFlags.NonPublic)!.GetRawConstantValue()! == 2));
        return checks;
    }
}
