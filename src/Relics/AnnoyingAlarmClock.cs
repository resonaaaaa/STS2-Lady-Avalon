using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace LadyAvalon.Relics;

[RegisterRelic(typeof(LadyAvalonRelicPool))]
public sealed class AnnoyingAlarmClock : AvalonRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override string IconName => "relic_06";

    internal async Task AfterActiveAwakening()
    {
        var creature = Owner.Creature;
        if (!creature.IsAlive || creature.CombatState?.CurrentSide != CombatSide.Player ||
            CombatManager.Instance.IsOverOrEnding) return;

        Flash();
        await CreatureCmd.GainBlock(creature, 5, ValueProp.Unpowered, null, false);
    }
}
