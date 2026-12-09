using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using LadyAvalon.Mechanics.Petals;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class PetalShower : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "C017";

    public PetalShower() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C017_Petal Shower.png";

    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];

    // Each callback is one native Block gain; never combine the grants.
    public static async Task GrantBlockForEachPetal(int consumedCount, Func<int, Task> gainBlock)
    {
        if (consumedCount < 0) throw new ArgumentOutOfRangeException(nameof(consumedCount));
        ArgumentNullException.ThrowIfNull(gainBlock);

        for (var i = 0; i < consumedCount; i++)
            await gainBlock(i);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay, false);
        if (CombatManager.Instance.IsOverOrEnding) return;

        var consumed = await FallingFlowerService.ResolveForCard(
            Owner, choiceContext, this, cardPlay);
        if (CombatManager.Instance.IsOverOrEnding) return;

        await GrantBlockForEachPetal(consumed, async index =>
        {
            var gained = await CreatureCmd.GainBlock(
                Owner.Creature, DynamicVars.Block, cardPlay, false);
            ModEntry.Logger.Info(
                $"Petal Shower block grant {index + 1}/{consumed}: gained={gained}.");
        });

        ModEntry.Logger.Info($"Petal Shower resolved: consumed={consumed}, blockGrants={consumed}.");
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}
