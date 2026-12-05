using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Smirk : ModCardTemplate
{
    public const string DesignId = "U015";
    internal const int BaseBlock = 3;
    internal const int UpgradedBlock = 4;
    public Smirk() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U015_Smirk.png";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("SmirkBlock", BaseBlock)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var owner = Owner.Creature;
        if (IsUpgraded)
            await PowerCmd.Apply<SmirkPlusPower>(choiceContext, owner, 1, owner, this);
        else
            await PowerCmd.Apply<SmirkPower>(choiceContext, owner, 1, owner, this);
    }

    protected override void OnUpgrade() => DynamicVars["SmirkBlock"].UpgradeValueBy(UpgradedBlock - BaseBlock);
}
