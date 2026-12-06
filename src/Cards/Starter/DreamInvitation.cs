using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Cards;
using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Cards.Ancient;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Starter;

[RegisterCard(typeof(LadyAvalonCardPool))]
[RegisterArchaicToothTranscendence(typeof(ParadiseInvitation))]
public sealed class DreamInvitation : ModCardTemplate, IDreamApplyingCard
{
    public DreamInvitation() : base(0, CardType.Skill, CardRarity.Basic, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/START-01_Dream Invitation.tres";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move)];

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
            await DreamService.ApplyDream(target, 2);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}



