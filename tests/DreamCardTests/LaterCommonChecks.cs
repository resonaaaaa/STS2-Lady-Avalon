using System.Reflection;
using System.Runtime.CompilerServices;
using LadyAvalon.Cards.Common;
using LadyAvalon.Cards.Tokens;
using LadyAvalon.Cards.Uncommon;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

internal static class LaterCommonChecks
{
    public static IEnumerable<(string Name, bool Passed)> Run()
    {
        var checks = new List<(string, bool)>();
        var cost = typeof(CardModel).GetProperty("CanonicalEnergyCost", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        foreach (var (type, energy, kind, dreamable) in new[]
        {
            (typeof(Afterglow), 2, CardType.Skill, false), (typeof(Dreamguard), 2, CardType.Attack, true),
            (typeof(SleepTight), 1, CardType.Skill, true), (typeof(OnEdge), 1, CardType.Skill, true),
            (typeof(GentleWake), 1, CardType.Skill, true), (typeof(PetalShower), 1, CardType.Skill, true),
            (typeof(PetalEdge), 1, CardType.Attack, true)
        })
        {
            var card = (CardModel)Activator.CreateInstance(type)!; card.AfterCreated();
            var up = (CardModel)Activator.CreateInstance(type)!; up.AfterCreated();
            NativeUpgrade.Apply(up);
            checks.Add(($"{type.Name}: cost, type, Common pool registration",
                (int)cost.GetValue(card)! == energy && card.Type == kind && card.Rarity == CardRarity.Common &&
                type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute")));
            checks.Add(($"{type.Name}: Dream eligibility", DreamService.CanEnterDream(card) == dreamable));
            checks.Add(($"{type.Name}: not a Petal, no Exhaust", !PetalIdentity.IsPetal(card) && !card.CanonicalKeywords.Contains(CardKeyword.Exhaust)));
            if (card is Afterglow) checks.Add(("Afterglow Block 11/14", card.DynamicVars.Block.BaseValue == 11 && up.DynamicVars.Block.BaseValue == 14));
            if (card is Dreamguard) checks.Add(("Dreamguard damage per hit 7/10", card.DynamicVars.Damage.BaseValue == 7 && up.DynamicVars.Damage.BaseValue == 10));
            if (card is SleepTight) checks.Add(("Sleep Tight Block 7/9 and Strength loss 1/2", card.DynamicVars.Block.BaseValue == 7 && up.DynamicVars.Block.BaseValue == 9 && card.DynamicVars["StrengthLoss"].BaseValue == 1 && up.DynamicVars["StrengthLoss"].BaseValue == 2));
            if (card is OnEdge) checks.Add(("On Edge applies 9/12 Nightmare and 1/2 Weak", card.DynamicVars["Nightmare"].BaseValue == 9 &&
                up.DynamicVars["Nightmare"].BaseValue == 12 && card.DynamicVars["Weak"].BaseValue == 1 && up.DynamicVars["Weak"].BaseValue == 2 &&
                CommonBatchChecks.Before(typeof(OnEdge), "OnPlay", "GetNightmare", "ApplyNightmare") &&
                CommonBatchChecks.Before(typeof(OnEdge), "OnPlay", "ApplyNightmare", "Apply")));
            if (card is GentleWake)
            {
                checks.Add(("Gentle Wake reduces 2/3 layers", card.DynamicVars["DreamReduction"].BaseValue == 2 && up.DynamicVars["DreamReduction"].BaseValue == 3));
                checks.Add(("Gentle Wake upgrade costs 0", up.EnergyCost.GetWithModifiers(CostModifiers.All) == 0));
            }
            if (card is PetalShower shower)
                checks.Add(("C017 Petal Shower Block 6/8 and newly numbered art",
                    PetalShower.DesignId == "C017" && card.DynamicVars.Block.BaseValue == 6 &&
                    up.DynamicVars.Block.BaseValue == 8 &&
                    shower.CustomPortraitPath?.EndsWith("/C017_Petal Shower.png", StringComparison.Ordinal) == true));
            if (card is PetalEdge)
            {
                var damage = typeof(PetalEdge).GetMethod("DamageForPetals", BindingFlags.Instance | BindingFlags.NonPublic)!;
                decimal Damage(CardModel model, int consumed) => (decimal)damage.Invoke(model, [consumed])!;
                checks.Add(("Petal Edge zero consumed deals 7/9", Damage(card, 0) == 7 && Damage(up, 0) == 9));
                checks.Add(("Petal Edge increases damage by 3/4 per consumed Petal", Damage(card, 3) == 16 && Damage(up, 3) == 21));
                checks.Add(("Petal Edge preview starts at 7/9 outside combat",
                    card.DynamicVars.CalculatedDamage.BaseValue == 7 && up.DynamicVars.CalculatedDamage.BaseValue == 9));
                var player = (Player)RuntimeHelpers.GetUninitializedObject(typeof(Player));
                var combat = (PlayerCombatState)RuntimeHelpers.GetUninitializedObject(typeof(PlayerCombatState));
                var hand = new CardPile(PileType.Hand);
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(AbstractModel).GetField("<IsMutable>k__BackingField", fields)!.SetValue(card, true);
                typeof(Player).GetField("<PlayerCombatState>k__BackingField", fields)!.SetValue(player, combat);
                typeof(PlayerCombatState).GetField("<Hand>k__BackingField", fields)!.SetValue(combat, hand);
                typeof(CardModel).GetField("_owner", fields)!.SetValue(card, player);
                typeof(CardModel).GetField("_owner", fields)!.SetValue(up, player);
                var handCards = (List<CardModel>)typeof(CardPile).GetField("_cards", fields)!.GetValue(hand)!;
                handCards.AddRange([new Petal(), new PetalArrow(), new PetalShield(), new SpringMagic()]);
                decimal PreviewMultiplier(CardModel model)
                {
                    var variable = model.DynamicVars.CalculatedDamage;
                    var getMultiplier = (Func<CardModel, Creature?, decimal>)variable.GetType().BaseType!
                        .GetField("_multiplierCalc", fields)!.GetValue(variable)!;
                    return getMultiplier(model, null);
                }
                var before = PreviewMultiplier(card);
                handCards.RemoveAt(0);
                checks.Add(("Petal Edge preview multiplier counts all Petal identities and drops when one leaves hand",
                    before == 3 && PreviewMultiplier(card) == 2 && PreviewMultiplier(up) == 2));
                checks.Add(("Petal Edge consumes Petals before calculating and executing its attack",
                    CommonBatchChecks.Before(typeof(PetalEdge), "OnPlay", "ConsumeAllPetalsInHand", "DamageForPetals") &&
                    CommonBatchChecks.Before(typeof(PetalEdge), "OnPlay", "DamageForPetals", "Execute")));
            }
        }
        foreach (var (layers, reduction, remaining, awake) in new[] {(5,2,3,false), (3,2,1,false), (2,2,0,true), (4,2,2,false), (1,2,0,true), (4,3,1,false), (3,3,0,true)})
        {
            var state = new DreamState { HasDreamState = true, RemainingLayers = layers, PendingDamageBonus = 30, PendingBlockBonus = 12 };
            checks.Add(($"Gentle Wake {layers}-{reduction}: awakening and bonuses", DreamService.ReduceState(state,reduction) == awake && state.RemainingLayers == remaining && state.PendingDamageBonus == 30 && state.PendingBlockBonus == 12));
        }
        checks.Add(("Sleep Tight uses native temporary negative Strength", typeof(DarkShacklesPower).IsSubclassOf(typeof(TemporaryStrengthPower))));
        checks.Add(("Wake of Dread native attack intent classifier exists", typeof(MonsterModel).GetProperty("IntendsToAttack") is not null));
        return checks;
    }
}

