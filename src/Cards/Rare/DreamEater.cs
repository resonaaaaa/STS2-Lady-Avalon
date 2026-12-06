using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Content.Patches;
using STS2RitsuLib.Utils;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class DreamEater : ModCardTemplate
{
    public const string DesignId = "R025";
    private static readonly SavedAttachedState<CardModel, int> NightmareDamage =
        new("LadyAvalonDreamEaterNightmareDamage", () => 0);

    internal static void Initialize() => _ = NightmareDamage;

    public DreamEater() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R025_Dream Eater.png";
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(10),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => GetNightmareDamage(card))
    ];

    internal static int GetNightmareDamage(CardModel card) => NightmareDamage.GetValueOrDefault(card);

    internal void GainNightmareDamage(int layers) =>
        NightmareDamage.Set(this, checked(GetNightmareDamage(this) + layers));

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Dream Eater requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.CalculatedDamage).FromCard(this, cardPlay).Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (!target.IsAlive || CombatManager.Instance.IsOverOrEnding) return;

        var removed = IsUpgraded
            ? (await NightmareService.TriggerNightmare(target))?.RemovedLayers ?? 0
            : await NightmareService.RemoveNightmare(target);
        if (removed <= 0) return;

        GainNightmareDamage(removed);
        RuntimeAssetRefreshCoordinator.RequestCardsWhere(card => ReferenceEquals(card, this));
    }
}
