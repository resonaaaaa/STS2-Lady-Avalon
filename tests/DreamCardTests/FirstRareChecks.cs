using System.Reflection;
using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Rare;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Cards.DynamicVars;

internal static class FirstRareChecks
{
    private const BindingFlags InternalStatic = BindingFlags.Static | BindingFlags.NonPublic;
    private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.NonPublic;

    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var specs = new (CardModel Card, CardType Type, TargetType Target, int Cost, CardKeyword[] Base, CardKeyword[] Upgrade)[]
        {
            (new ImaginaryGarden(), CardType.Skill, TargetType.Self, 1, [CardKeyword.Exhaust], [CardKeyword.Exhaust]),
            (new NightmareForm(), CardType.Power, TargetType.Self, 3, [CardKeyword.Ethereal], []),
            (new ThousandfoldAwakening(), CardType.Attack, TargetType.AllEnemies, 0, [], []),
            (new FirstBloom(), CardType.Skill, TargetType.Self, 0, [CardKeyword.Exhaust], [CardKeyword.Exhaust]),
            (new TheFinalBloom(), CardType.Attack, TargetType.AnyEnemy, 3, [], [])
        };
        var cards = new Dictionary<Type, (CardModel Base, CardModel Up)>();
        foreach (var (card, kind, target, cost, baseKeywords, upKeywords) in specs)
        {
            var type = card.GetType();
            card.AfterCreated();
            var up = (CardModel)Activator.CreateInstance(type)!;
            up.AfterCreated();
            _ = up.Keywords;
            NativeUpgrade.Apply(up);
            cards.Add(type, (card, up));
            yield return ($"{type.Name}: registered Rare with expected type, cost, target and keywords",
                card.Rarity == CardRarity.Rare && card.Type == kind && card.TargetType == target &&
                card.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
                up.EnergyCost.GetWithModifiers(CostModifiers.All) == cost &&
                card.Keywords.SetEquals(baseKeywords) && up.Keywords.SetEquals(upKeywords) &&
                type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute" &&
                    Equals(a.ConstructorArguments[0].Value, typeof(LadyAvalon.LadyAvalonCardPool))));
        }
        yield return ("R001 generates after the actual Falling Flower consumption and upgrades before adding to hand",
            CommonBatchChecks.Before(typeof(ImaginaryGarden), "OnPlay", "ConsumeAllPetalsInHand", "GetForCombat") &&
            CommonBatchChecks.Before(typeof(ImaginaryGarden), "OnPlay", "GetForCombat", "Upgrade") &&
            CommonBatchChecks.Before(typeof(ImaginaryGarden), "OnPlay", "Upgrade", "AddGeneratedCardToCombat") &&
            !CommonBatchChecks.Calls(typeof(ImaginaryGarden), "OnPlay").Contains("Apply"));
        yield return ("R002 guards normal Dream cleanup", CommonBatchChecks.Before(typeof(DreamSettlement),
            "AfterCardOnPlay", "RetainsAwakeningBonuses", "ClearState"));
        yield return ("R003 damage per hit 7/9", Values<ThousandfoldAwakening>("Damage", 7, 9));
        yield return ("R004 new Energy and draw values, in the intended order",
            Values<FirstBloom>("Energy", 2, 3) && Values<FirstBloom>("BloomDraw", 3, 4) &&
            CommonBatchChecks.Before(typeof(FirstBloom), "OnPlay", "GainEnergy", "Draw") &&
            CommonBatchChecks.Before(typeof(FirstBloom), "OnPlay", "Draw", "AddPetalsToDiscard"));
        yield return ("R005 base damage 30/40", Values<TheFinalBloom>("CalculationBase", 30, 40));
        var scaleDamage = typeof(TheFinalBloom).GetMethod("ScaleDamage", InternalStatic)!;
        decimal Damage(decimal basis, int petals) => (decimal)scaleDamage.Invoke(null, [basis, petals])!;
        yield return ("R005 doubles only at complete groups of ten, for both versions",
            Damage(30, 0) == 30 && Damage(30, 9) == 30 && Damage(30, 10) == 60 && Damage(30, 19) == 60 &&
            Damage(30, 20) == 120 && Damage(30, 39) == 240 && Damage(30, 40) == 480 &&
            Damage(40, 9) == 40 && Damage(40, 10) == 80 && Damage(40, 20) == 160 && Damage(40, 40) == 640);
        yield return ("R005 extreme counts fit the native damage range", Damage(25, int.MaxValue) == int.MaxValue);

        // A bare player and creature are enough to exercise persistent modifiers without a live Godot combat.
        var player = Bare<Player>();
        var owner = Bare<Creature>();
        var powers = new List<PowerModel>();
        Field(typeof(Player), "<Creature>k__BackingField", player, owner);
        Field(typeof(Creature), "_powers", owner, powers);
        var combat = Bare<CombatState>();
        Field(typeof(CombatState), "<CurrentSide>k__BackingField", combat, CombatSide.Player);
        Field(typeof(Creature), "<CombatState>k__BackingField", owner, combat);

        var latent = new LatentPower();
        latent.AfterCreated();
        NativeUpgrade.Apply(latent);
        Field(typeof(CardModel), "_owner", latent, player);
        var bonus = typeof(LatentPower).Assembly.GetType("LadyAvalon.Mechanics.Dream.AwakeningBonus")!;
        var isReady = bonus.GetMethod("IsReady", InternalStatic)!;
        var consume = bonus.GetMethod("Consume", InternalStatic)!;
        var record = bonus.GetMethod("Record", InternalStatic)!;
        record.Invoke(null, [latent, new DreamState()]);
        powers.Add(new NightmareFormPower());
        consume.Invoke(null, [latent]);
        yield return ("R002 keeps a card's special Awakening while its owner has Nightmare Form",
            (bool)isReady.Invoke(null, [latent])!);
        powers.Clear();
        consume.Invoke(null, [latent]);
        yield return ("R002 absence restores ordinary one-use cleanup",
            !(bool)isReady.Invoke(null, [latent])!);

        var history = typeof(LatentPower).Assembly.GetType("LadyAvalon.Mechanics.Dream.DreamAwakeningHistory")!;
        history.GetMethod("Register", InternalStatic)!.Invoke(null, null);
        var publish = typeof(DreamEvents).GetMethod("PublishAwakened", InternalStatic)!;
        var (thousandfold, thousandfoldUp) = cards[typeof(ThousandfoldAwakening)];
        decimal Preview(CardModel card) => ((ComputedDynamicVar)card.DynamicVars["AttackCount"]).Calculate();
        yield return ("R003 displays one base attack outside combat", Preview(thousandfold) == 1);
        Field(typeof(AbstractModel), "<IsMutable>k__BackingField", thousandfold, true);
        Field(typeof(CardModel), "_owner", thousandfold, player);
        Field(typeof(CardModel), "_owner", thousandfoldUp, player);
        yield return ("R003 displays one attack before any awakening", Preview(thousandfold) == 1);
        publish.Invoke(null, [latent, new DreamState()]);
        publish.Invoke(null, [latent, new DreamState()]);
        yield return ("R003 displays three attacks after two awakenings in either version",
            Preview(thousandfold) == 3 && Preview(thousandfoldUp) == 3 &&
            CommonBatchChecks.Before(typeof(ThousandfoldAwakening), "OnPlay", "AttackCount", "WithHitCount"));
        Field(typeof(Creature), "<CombatState>k__BackingField", owner, Bare<CombatState>());
        yield return ("R003 displays one attack again in a different combat", Preview(thousandfold) == 1);

        bool Values<T>(string name, int baseValue, int upValue)
        {
            var (card, up) = cards[typeof(T)];
            return card.DynamicVars[name].BaseValue == baseValue && up.DynamicVars[name].BaseValue == upValue;
        }
    }

    private static T Bare<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    private static void Field(Type type, string name, object target, object value) =>
        type.GetField(name, InstanceFields)!.SetValue(target, value);
}
