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
        yield return ("R001 creates 1/2 copies after Falling Flower",
            Values<ImaginaryGarden>("Copies", 1, 2) &&
            CommonBatchChecks.Before(typeof(ImaginaryGarden), "OnPlay", "ConsumeAllPetalsInHand", "Apply"));
        yield return ("R001 removes its effect, clones with Retain and preserves the skill cost",
            CommonBatchChecks.Before(typeof(ImaginaryGardenPower), "AfterCardPlayed", "Remove", "CreateClone") &&
            CommonBatchChecks.Before(typeof(ImaginaryGardenPower), "AfterCardPlayed", "ApplyKeyword", "AddGeneratedCopyToHand") &&
            !CommonBatchChecks.Calls(typeof(ImaginaryGardenPower), "AfterCardPlayed").Contains("SetThisTurn"));
        yield return ("R001 has no end-of-turn removal",
            typeof(ImaginaryGardenPower).GetMethod("AfterSideTurnEndLate")!.DeclaringType !=
                typeof(ImaginaryGardenPower));
        yield return ("R002 guards normal Dream cleanup", CommonBatchChecks.Before(typeof(DreamSettlement),
            "AfterCardOnPlay", "RetainsAwakeningBonuses", "ClearState"));
        yield return ("R003 damage per hit 5/7", Values<ThousandfoldAwakening>("Damage", 5, 7));
        yield return ("R004 new Energy and draw values, in the intended order",
            Values<FirstBloom>("Energy", 2, 3) && Values<FirstBloom>("BloomDraw", 3, 4) &&
            CommonBatchChecks.Before(typeof(FirstBloom), "OnPlay", "GainEnergy", "Draw") &&
            CommonBatchChecks.Before(typeof(FirstBloom), "OnPlay", "Draw", "AddPetalsToDiscard"));
        yield return ("R005 base damage 20/25", Values<TheFinalBloom>("CalculationBase", 20, 25));
        var scaleDamage = typeof(TheFinalBloom).GetMethod("ScaleDamage", InternalStatic)!;
        decimal Damage(decimal basis, int petals) => (decimal)scaleDamage.Invoke(null, [basis, petals])!;
        yield return ("R005 doubles only at complete groups of ten, for both versions",
            Damage(20, 0) == 20 && Damage(20, 9) == 20 && Damage(20, 10) == 40 && Damage(20, 19) == 40 &&
            Damage(20, 20) == 80 && Damage(20, 39) == 160 && Damage(20, 40) == 320 &&
            Damage(25, 9) == 25 && Damage(25, 10) == 50 && Damage(25, 20) == 100 && Damage(25, 40) == 400);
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

        var oldGarden = new ImaginaryGardenPower();
        var newerGarden = new ImaginaryGardenPower();
        foreach (var power in new[] { oldGarden, newerGarden })
        {
            Field(typeof(AbstractModel), "<IsMutable>k__BackingField", power, true);
            Field(typeof(PowerModel), "_owner", power, owner);
        }
        var original = cards[typeof(ImaginaryGarden)].Base;
        var play = new CardPlay
        {
            Player = player, Card = original, Target = null, ResultPile = PileType.Exhaust,
            Resources = default, IsAutoPlay = false, PlayIndex = 0, PlayCount = 1
        };
        var setDream = typeof(DreamService).GetMethod("SetState", InternalStatic)!;
        setDream.Invoke(null, [original, new DreamState { HasDreamState = true, PendingBlockBonus = 12 }]);
        oldGarden.BeforeCardPlayed(play).GetAwaiter().GetResult();
        var pending = typeof(ImaginaryGardenPower).GetField("_pendingPlay", InstanceFields)!;
        yield return ("R001 an existing Garden can copy another Garden; the newly armed effect has no pending play",
            oldGarden.InstanceType == PowerInstanceType.Instanced &&
            ReferenceEquals(pending.GetValue(oldGarden), play) && pending.GetValue(newerGarden) is null);
        setDream.Invoke(null, [original, new DreamState()]);
        var snapshot = typeof(ImaginaryGardenPower).GetField("_dreamBeforePlay", InstanceFields)!.GetValue(oldGarden);
        yield return ("R001 captures the skill's Dream state before the play consumes it",
            snapshot is DreamState { HasDreamState: true, PendingBlockBonus: 12 });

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
