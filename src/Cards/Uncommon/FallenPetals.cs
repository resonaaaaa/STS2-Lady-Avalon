using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class FallenPetals : ModCardTemplate
{
    public const string DesignId = "U016";
    internal const int BaseDamage = 7;
    internal const int UpgradedDamage = 10;

    public FallenPetals() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U016_Fallen Petals.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("PetalDamage", BaseDamage)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var owner = Owner.Creature;
        if (IsUpgraded)
            await PowerCmd.Apply<FallenPetalsPlusPower>(choiceContext, owner, 1, owner, this);
        else
            await PowerCmd.Apply<FallenPetalsPower>(choiceContext, owner, 1, owner, this);
    }

    protected override void OnUpgrade() => DynamicVars["PetalDamage"].UpgradeValueBy(UpgradedDamage - BaseDamage);
}
