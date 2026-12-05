using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class ImaginaryGarden : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "R001";
    public ImaginaryGarden() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R001_Imaginary Garden.png";
    private const int PetalsRequired = 3;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Copies", 1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var consumed = await FallingFlowerService.ConsumeAllPetalsInHand(Owner, choiceContext, this);
        if (consumed >= PetalsRequired && !CombatManager.Instance.IsOverOrEnding)
            await PowerCmd.Apply<ImaginaryGardenPower>(choiceContext, Owner.Creature, DynamicVars["Copies"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Copies"].UpgradeValueBy(1);
}
