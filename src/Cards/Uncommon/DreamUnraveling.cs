using LadyAvalon.Mechanics.Nightmare;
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
public sealed class DreamUnraveling : ModCardTemplate
{
    public const string DesignId = "U003";
    public DreamUnraveling() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U003_Dream Unraveling.png";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(9, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay, false);
        foreach (var enemy in Owner.Creature.CombatState!.Enemies.ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            var result = await NightmareService.TriggerNightmare(enemy);
            if (result is { } triggered && Owner.Creature.IsAlive)
                await CreatureCmd.GainBlock(Owner.Creature, triggered.RemovedLayers, ValueProp.Unpowered, cardPlay, false);
        }
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
