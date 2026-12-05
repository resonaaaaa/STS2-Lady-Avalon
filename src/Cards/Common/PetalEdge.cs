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

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class PetalEdge : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "C018";
    public PetalEdge() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C018_Petal Edge.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CalculationBaseVar(7),
        new ExtraDamageVar(3),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(static (card, _) =>
            !card.IsMutable || card.Owner?.PlayerCombatState is null
                ? 0
                : PileType.Hand.GetPile(card.Owner).Cards.Count(PetalIdentity.IsPetal))
    ];

    internal decimal DamageForPetals(int consumed) =>
        DynamicVars["CalculationBase"].BaseValue + DynamicVars["ExtraDamage"].BaseValue * consumed;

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
        var consumed = await FallingFlowerService.ConsumeAllPetalsInHand(Owner, choiceContext, this);
        if (CombatManager.Instance.IsOverOrEnding || !target.IsAlive) return;
        await DamageCmd.Attack(DamageForPetals(consumed)).FromCard(this, cardPlay)
            .Targeting(target).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
    }
    protected override void OnUpgrade()
    {
        DynamicVars["CalculationBase"].UpgradeValueBy(2);
        DynamicVars["ExtraDamage"].UpgradeValueBy(1);
    }
}
