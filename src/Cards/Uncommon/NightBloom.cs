using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class NightBloom : ModCardTemplate
{
    public const string DesignId = "U021";
    public NightBloom() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U021_Night Bloom.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        if (!CombatManager.Instance.IsOverOrEnding)
            await PowerCmd.Apply<PetalGenerationBlockedPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars.Energy.UpgradeValueBy(1);
}
