using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Content.Patches;
using STS2RitsuLib.Utils;
namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Dreadmark : ModCardTemplate
{
    public const string DesignId = "U002";
    private static readonly SavedAttachedState<CardModel, bool> Enhanced = new("LadyAvalonDreadmarkAwakened", () => false);
    private static bool _registered;
    public static void Register()
    {
        if (_registered) return;
        _registered = true;
        DreamEvents.DreamAwakened += (card, _) =>
        {
            if (card is not Dreadmark) return;
            RecordAwakening(card);
            RuntimeAssetRefreshCoordinator.RequestCardsWhere(c => ReferenceEquals(c, card));
        };
    }
    public static int DebuffAmount(CardModel card) =>
        (int)card.DynamicVars[Enhanced.GetValueOrDefault(card) ? "AwakenedDebuff" : "Debuff"].BaseValue;
    internal static bool HasAwakeningBonus(CardModel card) => Enhanced.GetValueOrDefault(card);
    internal static void RecordAwakening(CardModel card) => Enhanced.Set(card, true);
    internal static void ConsumeAwakening(CardModel card)
    {
        if (!DreamService.RetainsAwakeningBonuses(card))
            Enhanced.Remove(card);
    }
    public Dreadmark() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U002_Dreadmark.png";
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(10, ValueProp.Move), new DynamicVar("Debuff", 1), new DynamicVar("AwakenedDebuff", 2)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Dreadmark requires an enemy target.");
        var amount = DebuffAmount(this);
        var hadNightmare = NightmareService.GetNightmare(target) > 0;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (hadNightmare && target.IsAlive && !CombatManager.Instance.IsOverOrEnding)
        {
            await PowerCmd.Apply<WeakPower>(choiceContext, target, amount, Owner.Creature, this);
            if (target.IsAlive) await PowerCmd.Apply<VulnerablePower>(choiceContext, target, amount, Owner.Creature, this);
        }
        ConsumeAwakening(this);
        RuntimeAssetRefreshCoordinator.RequestCardsWhere(c => ReferenceEquals(c, this));
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Debuff"].UpgradeValueBy(1);
        DynamicVars["AwakenedDebuff"].UpgradeValueBy(1);
    }
}
