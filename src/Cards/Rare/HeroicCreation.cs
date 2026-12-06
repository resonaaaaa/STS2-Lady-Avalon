using LadyAvalon.Mechanics.Shaping;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class HeroicCreation : ModCardTemplate
{
    public const string DesignId = "R006";
    public HeroicCreation() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R006_Heroic Creation.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Shaping", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        await ShapingService.GainPermanentShaping(Owner, (int)DynamicVars["Shaping"].BaseValue);

    protected override void OnUpgrade() => DynamicVars["Shaping"].UpgradeValueBy(1);
}
