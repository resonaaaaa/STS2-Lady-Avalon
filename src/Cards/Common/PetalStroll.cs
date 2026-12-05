using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class PetalStroll : ModCardTemplate
{
    public const string DesignId = "C009";
    public PetalStroll() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C009_Petal Stroll.tres";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Petals", 2), new DynamicVar("StrollDraw", 1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, (int)DynamicVars["StrollDraw"].BaseValue, Owner);
        if (!CombatManager.Instance.IsOverOrEnding)
            await PetalService.AddPetalsToHand(Owner, (int)DynamicVars["Petals"].BaseValue, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["StrollDraw"].UpgradeValueBy(1);
        DynamicVars["Petals"].UpgradeValueBy(1);
    }
}
