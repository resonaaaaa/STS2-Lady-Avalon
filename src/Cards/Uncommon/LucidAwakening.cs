using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class LucidAwakening : ModCardTemplate
{
    public const string DesignId = "U025";
    public LucidAwakening() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U025_Lucid Dream.png";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DreamReduction", 1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
        await PowerCmd.Apply<LucidAwakeningPower>(choiceContext, Owner.Creature, DynamicVars["DreamReduction"].BaseValue, Owner.Creature, this);

    protected override void OnUpgrade() => DynamicVars["DreamReduction"].UpgradeValueBy(1);
}
