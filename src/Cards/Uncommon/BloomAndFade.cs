using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class BloomAndFade : ModCardTemplate
{
    public const string DesignId = "U012";
    public BloomAndFade() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U012_Bloom and Fade.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Petals", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        await PowerCmd.Apply<BloomAndFadePower>(choiceContext, Owner.Creature,
            DynamicVars["Petals"].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["Petals"].UpgradeValueBy(1);
}
