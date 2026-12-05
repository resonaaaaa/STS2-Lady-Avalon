using System.Reflection;
using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Cards.Starter;
using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

internal static class ThirdRareChecks
{
    private const BindingFlags InternalStatic = BindingFlags.Static | BindingFlags.NonPublic;

    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var definitions = new (CardModel Card, CardType Type, TargetType Target, int Cost, CardKeyword[] Base, CardKeyword[] Upgraded)[]
        {
            (new FullBloom(), CardType.Attack, TargetType.AllEnemies, 2, [], []),
            (new WakeUpCall(), CardType.Skill, TargetType.Self, 1, [CardKeyword.Exhaust], [CardKeyword.Exhaust, CardKeyword.Retain]),
            (new SleepTalk(), CardType.Attack, TargetType.AnyEnemy, 1, [], []),
            (new ReapersBloom(), CardType.Attack, TargetType.AnyEnemy, 1, [CardKeyword.Exhaust], [CardKeyword.Exhaust])
        };
        var variants = new Dictionary<Type, (CardModel Base, CardModel Up)>();
        foreach (var (card, kind, target, cost, baseKeywords, upgradedKeywords) in definitions)
        {
            var type = card.GetType();
            card.AfterCreated();
            var up = (CardModel)Activator.CreateInstance(type)!;
            up.AfterCreated();
            _ = up.Keywords;
            NativeUpgrade.Apply(up);
            variants.Add(type, (card, up));
            yield return ($"{type.Name}: registered Rare with the expected type, cost, target and keywords",
                card.Rarity == CardRarity.Rare && card.Type == kind && card.TargetType == target &&
                card.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
                up.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
                card.Keywords.SetEquals(baseKeywords) && up.Keywords.SetEquals(upgradedKeywords) &&
                type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute" &&
                    Equals(a.ConstructorArguments[0].Value, typeof(LadyAvalon.LadyAvalonCardPool))));
        }
        yield return ("R012 hits for 20/26 before filling the hand with Petals",
            Values<FullBloom>("Damage", 20, 26) &&
            CommonBatchChecks.Before(typeof(FullBloom), "OnPlay", "Execute", "AddPetalsToHand"));
        yield return ("R013 draws 3 in both versions, before awakening the drawn cards",
            Values<WakeUpCall>("WakeDraw", 3, 3) &&
            CommonBatchChecks.Before(typeof(WakeUpCall), "OnPlay", "Draw", "AwakenDream") &&
            CommonBatchChecks.Before(typeof(WakeUpCall), "OnPlay", "get_CostsX", "SetThisCombat"));
        yield return ("R014 normal attack damage is 12/15", Values<SleepTalk>("Damage", 12, 15));
        var calculate = typeof(DreamService).GetMethod("CalculateBonuses", InternalStatic)!;
        (long Damage, long Block) Bonus(CardModel card, long shaping, int layers) =>
            ((long, long))calculate.Invoke(null, [card, shaping, layers])!;
        var (sleepTalk, upgradedSleepTalk) = variants[typeof(SleepTalk)];
        yield return ("R014 uses a 2/3 multiplier without increasing Dream layers",
            Bonus(sleepTalk, 3, 2) == (24L, 0L) && Bonus(upgradedSleepTalk, 3, 2) == (36L, 0L) &&
            Bonus(sleepTalk, 0, 2) == (0L, 0L));
        yield return ("Existing Attack and Skill Dream bonuses keep their original formula",
            Bonus(new LadyAvalonStrike(), 3, 2) == (12L, 0L) && Bonus(new LadyAvalonDefend(), 3, 2) == (0L, 6L));
        var enemy = TestCreature(CombatSide.Enemy);
        var ally = TestCreature(CombatSide.Player);
        var minion = TestCreature(CombatSide.Enemy, new MinionPower());
        var fatal = typeof(ReapersBloom).GetMethod("CanTriggerFatal", InternalStatic)!;
        bool CanTriggerFatal(Creature target) => (bool)fatal.Invoke(null, [target])!;
        yield return ("R015 uses the native Fatal eligibility before damage",
            CanTriggerFatal(enemy) && !CanTriggerFatal(ally) && !CanTriggerFatal(minion) &&
            CommonBatchChecks.Before(typeof(ReapersBloom), "OnPlay", "CanTriggerFatal", "Execute"));
        var hasKill = typeof(ReapersBloom).GetMethod("GetEnemyKills", InternalStatic)!;
        bool Killed(params DamageResult[] hits) => ((IEnumerable<Creature>)hasKill.Invoke(null, [hits])!).Any();
        yield return ("R015 distinguishes an enemy killed by its hit from a miss or an ally kill",
            Killed(new DamageResult(enemy, ValueProp.Move) { WasTargetKilled = true }) &&
            !Killed(new DamageResult(enemy, ValueProp.Move)) &&
            !Killed(new DamageResult(ally, ValueProp.Move) { WasTargetKilled = true }) && !Killed());
        yield return ("R015 checks both regular and unpowered Dream damage",
            Values<ReapersBloom>("Damage", 10, 15) &&
            Killed(new DamageResult(enemy, ValueProp.Unpowered) { WasTargetKilled = true }) &&
            CommonBatchChecks.Before(typeof(ReapersBloom), "OnPlay", "Execute", "RewardForKills") &&
            CommonBatchChecks.Before(typeof(DreamSettlement), "AfterCardOnPlay", "Execute", "RewardForKills"));
        var secondEnemy = TestCreature(CombatSide.Enemy);
        var multiple = new DamageResult[]
        {
            new(enemy, ValueProp.Move) { WasTargetKilled = true },
            new(enemy, ValueProp.Unpowered) { WasTargetKilled = true },
            new(secondEnemy, ValueProp.Move) { WasTargetKilled = true }
        };
        yield return ("R015 awards one potion per distinct enemy killed through native procurement",
            ((IEnumerable<Creature>)hasKill.Invoke(null, [multiple])!).SequenceEqual([enemy, secondEnemy]) &&
            CommonBatchChecks.Before(typeof(ReapersBloom), "RewardForKills", "GetEnemyKills", "Add") &&
            CommonBatchChecks.Before(typeof(ReapersBloom), "RewardForKills", "Add", "TryToProcure"));

        bool Values<T>(string name, int baseline, int upgraded)
        {
            var (card, up) = variants[typeof(T)];
            return card.DynamicVars[name].BaseValue == baseline && up.DynamicVars[name].BaseValue == upgraded;
        }
    }

    private static Creature TestCreature(CombatSide side, params PowerModel[] powers)
    {
        var creature = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
        typeof(Creature).GetField("<Side>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(creature, side);
        typeof(Creature).GetField("_powers", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(creature, powers.ToList());
        return creature;
    }
}
