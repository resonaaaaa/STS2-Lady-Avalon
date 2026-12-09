using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class DazzlingBlossoms : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "R008";
    public DazzlingBlossoms() : base(0, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R008_Dazzling Blossoms.png";
    private const int PetalsRequired = 3;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("StrengthLoss", 8), new DynamicVar("PermanentLoss", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Dazzling Blossoms requires an enemy target.");
        await PowerCmd.Apply<DarkShacklesPower>(choiceContext, target, DynamicVars["StrengthLoss"].BaseValue, Owner.Creature, this);
        if (CombatManager.Instance.IsOverOrEnding) return;

        var consumed = await FallingFlowerService.ResolveForCard(Owner, choiceContext, this, cardPlay);
        if (consumed >= PetalsRequired && target.IsAlive && !CombatManager.Instance.IsOverOrEnding)
            await PowerCmd.Apply<StrengthPower>(choiceContext, target, -DynamicVars["PermanentLoss"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["StrengthLoss"].UpgradeValueBy(2);
        DynamicVars["PermanentLoss"].UpgradeValueBy(1);
    }
}
