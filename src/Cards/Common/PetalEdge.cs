using LadyAvalon.Mechanics.Petals;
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

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class PetalEdge : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "U023";
    private static readonly SavedAttachedState<CardModel, int> AddedDamage = new("LadyAvalonPetalEdgeAddedDamage", () => 0);

    internal static void Initialize() => _ = AddedDamage;

    public PetalEdge() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U023_Petal Edge.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(8),
        new ExtraDamageVar(1),
        new DynamicVar("DamagePerPetal", 3),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) => ((PetalEdge)card).PreviewBonusDamage())
    ];

    private int DamagePerPetal => (int)DynamicVars["DamagePerPetal"].BaseValue;

    private int PreviewBonusDamage()
    {
        var accumulated = AddedDamage.GetValueOrDefault(this);
        if (!IsMutable || Owner?.PlayerCombatState is null) return accumulated;

        var count = PileType.Hand.GetPile(Owner).Cards.Count(PetalIdentity.IsPetal);
        return checked(accumulated + count * DamagePerPetal);
    }

    internal decimal AddDamageForPetals(int consumed)
    {
        var accumulated = checked(AddedDamage.GetValueOrDefault(this) + consumed * DamagePerPetal);
        if (consumed > 0) AddedDamage.Set(this, accumulated);
        return DynamicVars["CalculationBase"].BaseValue + accumulated;
    }

    public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
    {
        if (ReferenceEquals(card.Owner, Owner) && PetalIdentity.IsPetal(card) &&
            (oldPileType == PileType.Hand || card.Pile?.Type == PileType.Hand))
        {
            RuntimeAssetRefreshCoordinator.RequestCardsWhere(candidate => ReferenceEquals(candidate, this));
        }
        return Task.CompletedTask;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Petal Edge requires an enemy target.");
        var consumed = await FallingFlowerService.ResolveForCard(Owner, choiceContext, this, cardPlay);
        var damage = AddDamageForPetals(consumed);
        if (consumed > 0)
            RuntimeAssetRefreshCoordinator.RequestCardsWhere(candidate => ReferenceEquals(candidate, this));
        if (CombatManager.Instance.IsOverOrEnding || !target.IsAlive) return;
        await DamageCmd.Attack(damage).FromCard(this, cardPlay)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
    }
    protected override void OnUpgrade()
    {
        DynamicVars["CalculationBase"].UpgradeValueBy(2);
        DynamicVars["DamagePerPetal"].UpgradeValueBy(1);
    }
}
