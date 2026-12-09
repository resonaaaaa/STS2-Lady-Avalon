using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class SleeplessNight : ModCardTemplate
{
    public const string DesignId = "U001";
    public SleeplessNight() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U001_Sleepless Night.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Nightmare", 24)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Sleepless Night requires an enemy target.");
        await NightmareService.ApplyNightmare(choiceContext, target, (int)DynamicVars["Nightmare"].BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars["Nightmare"].UpgradeValueBy(6);
}
