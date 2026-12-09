using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class PetalStroll : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "C009";
    public PetalStroll() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C009_Petal Stroll.tres";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, 1, Owner);
        if (CombatManager.Instance.IsOverOrEnding) return;

        var consumed = await FallingFlowerService.ResolveForCard(Owner, choiceContext, this, cardPlay);
        var additionalDraw = consumed / 2;
        if (additionalDraw > 0 && !CombatManager.Instance.IsOverOrEnding)
            await CardPileCmd.Draw(choiceContext, additionalDraw, Owner);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
