using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Dreamshield : ModCardTemplate
{
    public const string DesignId = "U008";

    public Dreamshield() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U008_Dreamshield.png";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay, false);
        if (!CombatManager.Instance.IsOverOrEnding && PileType.Hand.GetPile(Owner).Cards.Any(DreamService.IsAsleep))
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay, false);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}
