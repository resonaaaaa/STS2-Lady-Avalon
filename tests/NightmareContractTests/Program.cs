using System.Reflection;
using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Cards.Starter;
using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

var creature = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
typeof(Creature).GetField("_block", BindingFlags.Instance | BindingFlags.NonPublic)!
    .SetValue(creature, 15);
var damageBlock = typeof(Creature).GetMethod(
    "DamageBlockInternal", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;
decimal Absorbed(ValueProp props) => (decimal)damageBlock.Invoke(creature, [8m, props, true])!;
var reappliedLayers = typeof(LingeringDreadPower).GetMethod("ReappliedLayers", BindingFlags.Static | BindingFlags.NonPublic)!;
int Reapplied(int stacks) => (int)reappliedLayers.Invoke(null, [stacks])!;
var creatureWithoutNightmare = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));
typeof(Creature).GetField("_powers", BindingFlags.Instance | BindingFlags.NonPublic)!
    .SetValue(creatureWithoutNightmare, new List<PowerModel>());

var whisper = new NightmareWhisper();
whisper.AfterCreated();
var upgraded = new NightmareWhisper();
upgraded.AfterCreated();
typeof(NightmareWhisper).GetMethod("OnUpgrade", BindingFlags.Instance | BindingFlags.NonPublic)!
    .Invoke(upgraded, null);

var checks = new (string Name, bool Passed)[]
{
    ("v0.114 MonsterModel.PerformMove returns Task",
        typeof(MonsterModel).GetMethod("PerformMove")?.ReturnType == typeof(Task)),
    ("native attack-intent classification exists",
        typeof(MonsterModel).GetProperty("IntendsToAttack")?.PropertyType == typeof(bool)),
    ("neutral backlash bypasses native Block",
        Absorbed(ValueProp.Unpowered | ValueProp.Unblockable) == 0m && creature.Block == 15),
    ("ordinary neutral damage is blockable",
        Absorbed(ValueProp.Unpowered) == 8m && creature.Block == 15),
    ("backlash is not a powered attack",
        !(ValueProp.Unpowered | ValueProp.Unblockable).IsPoweredAttack()),
    ("Whisper base damage 8 and Nightmare 4",
        whisper.DynamicVars.Damage.BaseValue == 8 &&
        whisper.DynamicVars["Nightmare"].BaseValue == 4),
    ("Whisper upgraded damage 10 and Nightmare 7",
        upgraded.DynamicVars.Damage.BaseValue == 10 &&
        upgraded.DynamicVars["Nightmare"].BaseValue == 7),
    ("Nightmare event exposes layers, damage and kill result",
        typeof(NightmareTriggerResult).GetProperty("RemovedLayers") is not null &&
        typeof(NightmareTriggerResult).GetProperty("NeutralDamage") is not null &&
        typeof(NightmareTriggerResult).GetProperty("Killed") is not null),
    ("Silent Nightmare removal returns zero without an active power",
        await NightmareService.RemoveNightmare(creatureWithoutNightmare) == 0),
    ("Lingering Dread reapplies the floor half, including zero for one stack",
        Reapplied(0) == 0 && Reapplied(1) == 0 && Reapplied(10) == 5 && Reapplied(13) == 6),
    ("Lingering Dread rounding handles the largest supported stack count", Reapplied(int.MaxValue) == 1073741823)
};

foreach (var (name, passed) in checks)
    Console.WriteLine($"{(passed ? "PASS" : "FAIL")} {name}");
Console.WriteLine($"{checks.Count(x => x.Passed)}/{checks.Length} passed");
if (checks.Any(x => !x.Passed)) Environment.Exit(1);




