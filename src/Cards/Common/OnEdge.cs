using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class OnEdge : ModCardTemplate
{
    public const string DesignId = "C015";
    public OnEdge() : base(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C015_On Edge.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Nightmare", 11)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("On Edge requires an enemy target.");
        if (target.IsAlive && NightmareService.GetNightmare(target) > 0)
            await NightmareService.ApplyNightmare(choiceContext, target,
                (int)DynamicVars["Nightmare"].BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars["Nightmare"].UpgradeValueBy(3);
}
