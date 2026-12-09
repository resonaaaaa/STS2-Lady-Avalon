using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Catnap : ModCardTemplate, IDreamApplyingCard
{
    public const string DesignId = "C001";

    public Catnap() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C001_Catnap.tres";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay, false);

        if (!PileType.Hand.GetPile(Owner).Cards.Any(DreamService.CanEnterDream))
            return;

        var selection = await CardSelectCmd.FromHand(
            choiceContext, Owner, new CardSelectorPrefs(SelectionScreenPrompt, 1),
            DreamService.CanEnterDream, this);
        var target = selection.SingleOrDefault();
        if (target is not null)
            await DreamService.ApplyDream(target, 1, choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
