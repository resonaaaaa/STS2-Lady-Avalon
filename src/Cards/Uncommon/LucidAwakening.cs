using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class LucidAwakening : ModCardTemplate
{
    public const string DesignId = "R020";
    public LucidAwakening() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R020_Lucid Dream.png";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<LucidAwakeningPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        LucidAwakeningPower.Refresh(Owner);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
