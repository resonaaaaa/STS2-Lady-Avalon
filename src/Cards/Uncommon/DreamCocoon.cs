using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class DreamCocoon : ModCardTemplate
{
    public const string DesignId = "U024";
    public DreamCocoon() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U024_Dream Cocoon.png";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("CocoonBlock", 5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        await PowerCmd.Apply<DreamCocoonPower>(choiceContext, Owner.Creature, DynamicVars["CocoonBlock"].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["CocoonBlock"].UpgradeValueBy(2);
}
