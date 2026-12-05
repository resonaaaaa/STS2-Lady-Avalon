using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class WhisperingNightmares : ModCardTemplate
{
    public const string DesignId = "U005";
    internal const int BaseNightmare = 6;
    internal const int UpgradedNightmare = 9;

    public WhisperingNightmares() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U005_Nightmare Whisper.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Nightmare", BaseNightmare)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = Owner.Creature;
        await PowerCmd.Apply<WhisperingNightmaresPower>(choiceContext, creature,
            DynamicVars["Nightmare"].BaseValue, creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Nightmare"].UpgradeValueBy(UpgradedNightmare - BaseNightmare);
}
