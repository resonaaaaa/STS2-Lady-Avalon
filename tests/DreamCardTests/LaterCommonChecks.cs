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
            (typeof(Afterglow), 2, CardType.Skill, false), (typeof(Dreamguard), 1, CardType.Attack, true),
            (typeof(SleepTight), 1, CardType.Skill, true), (typeof(OnEdge), 1, CardType.Skill, true),
            (typeof(GentleWake), 0, CardType.Skill, true), (typeof(PetalShower), 1, CardType.Skill, true),
            (typeof(KickThemWhileDown), 0, CardType.Skill, true), (typeof(PetalEdge), 1, CardType.Attack, true)
        })
        {
            var card = (CardModel)Activator.CreateInstance(type)!; card.AfterCreated();
            var up = (CardModel)Activator.CreateInstance(type)!; up.AfterCreated();
            NativeUpgrade.Apply(up);
            checks.Add(($"{type.Name}: cost, type, rarity and pool registration",
                (int)cost.GetValue(card)! == energy && card.Type == kind &&
                card.Rarity == (card is PetalEdge ? CardRarity.Uncommon : CardRarity.Common) &&
                type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "RegisterCardAttribute")));
            checks.Add(($"{type.Name}: Dream eligibility", DreamService.CanEnterDream(card) == dreamable));
            checks.Add(($"{type.Name}: not a Petal and correct Exhaust keyword", !PetalIdentity.IsPetal(card) &&
                card.CanonicalKeywords.Contains(CardKeyword.Exhaust) == (card is KickThemWhileDown) &&
                up.Keywords.Contains(CardKeyword.Exhaust) == (card is KickThemWhileDown)));
            if (card is Afterglow) checks.Add(("Afterglow Block 11/14", card.DynamicVars.Block.BaseValue == 11 && up.DynamicVars.Block.BaseValue == 14));
            if (card is Dreamguard) checks.Add(("Dreamguard damage per hit 4/6", card.DynamicVars.Damage.BaseValue == 4 && up.DynamicVars.Damage.BaseValue == 6));
            if (card is SleepTight) checks.Add(("Sleep Tight Block 7/9 and Strength loss 1/2", card.DynamicVars.Block.BaseValue == 7 && up.DynamicVars.Block.BaseValue == 9 && card.DynamicVars["StrengthLoss"].BaseValue == 1 && up.DynamicVars["StrengthLoss"].BaseValue == 2));
            if (card is OnEdge) checks.Add(("On Edge applies 7/10 Nightmare and 1/2 Weak", card.DynamicVars["Nightmare"].BaseValue == 7 &&
                up.DynamicVars["Nightmare"].BaseValue == 10 && card.DynamicVars["Weak"].BaseValue == 1 && up.DynamicVars["Weak"].BaseValue == 2 &&
                !CommonBatchChecks.Calls(typeof(OnEdge), "OnPlay").Contains("GetNightmare") &&
                CommonBatchChecks.Before(typeof(OnEdge), "OnPlay", "ApplyNightmare", "Apply")));
            if (card is GentleWake)
            {
                checks.Add(("Gentle Wake reduces 2 layers in both versions", card.DynamicVars["DreamReduction"].BaseValue == 2 && up.DynamicVars["DreamReduction"].BaseValue == 2));
                checks.Add(("Gentle Wake retains only on upgrade and costs 0",
                    !card.Keywords.Contains(CardKeyword.Retain) && up.Keywords.Contains(CardKeyword.Retain) &&
                    up.EnergyCost.GetWithModifiers(CostModifiers.All) == 0));
                checks.Add(("Gentle Wake selects a pile card and returns it only after reducing Dream",
                    CommonBatchChecks.Before(typeof(GentleWake), "OnPlay", "FromCombatPile", "ReduceDream") &&
                    CommonBatchChecks.Before(typeof(GentleWake), "OnPlay", "ReduceDream", "Add")));
            }
            if (card is KickThemWhileDown kick)
                checks.Add(("C018: Vulnerable 2/3, Common, with updated art",
                    KickThemWhileDown.DesignId == "C018" && kick.DynamicVars["Vulnerable"].BaseValue == 2 &&
                    up.DynamicVars["Vulnerable"].BaseValue == 3 &&
                    kick.CustomPortraitPath?.EndsWith("/C018_Kick Them While Down.png", StringComparison.Ordinal) == true));
            if (card is PetalShower shower)
                checks.Add(("C017 Petal Shower Block 6/8 and newly numbered art",
                    PetalShower.DesignId == "C017" && card.DynamicVars.Block.BaseValue == 5 &&
                    up.DynamicVars.Block.BaseValue == 7 &&
                    shower.CustomPortraitPath?.EndsWith("/C017_Petal Shower.png", StringComparison.Ordinal) == true));
            if (card is PetalEdge)
            {
                var damage = typeof(PetalEdge).GetMethod("AddDamageForPetals", BindingFlags.Instance | BindingFlags.NonPublic)!;
                decimal Damage(CardModel model, int consumed) => (decimal)damage.Invoke(model, [consumed])!;
                checks.Add(("U023 Petal Edge starts at 8/10 with its new art", PetalEdge.DesignId == "U023" &&
                    Damage(card, 0) == 8 && Damage(up, 0) == 10 &&
                    ((PetalEdge)card).CustomPortraitPath?.EndsWith("/U023_Petal Edge.tres", StringComparison.Ordinal) == true));
                checks.Add(("U023 Petal Edge increases damage by 3/4 per Petal for each card independently",
                    Damage(card, 2) == 14 && Damage(card, 0) == 14 && Damage(up, 0) == 10 &&
                    Damage(card, 1) == 17 && Damage(up, 2) == 18 && Damage(up, 0) == 18));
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
                checks.Add(("Petal Edge preview adds accumulated damage and all prospective Petal identities",
                    before == 18 && PreviewMultiplier(card) == 15 && PreviewMultiplier(up) == 16));
                checks.Add(("Petal Edge consumes Petals before calculating and executing its attack",
                    CommonBatchChecks.Before(typeof(PetalEdge), "OnPlay", "ConsumeAllPetalsInHand", "AddDamageForPetals") &&
                    CommonBatchChecks.Before(typeof(PetalEdge), "OnPlay", "AddDamageForPetals", "Execute")));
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

