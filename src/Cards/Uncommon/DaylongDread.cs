using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class DaylongDread : ModCardTemplate
{
    public const string DesignId = "U028";
    public DaylongDread() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U028_Daylong Dread.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("ExtraNightmare", 4)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        await PowerCmd.Apply<DaylongDreadPower>(choiceContext, Owner.Creature,
            DynamicVars["ExtraNightmare"].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["ExtraNightmare"].UpgradeValueBy(2);
}
