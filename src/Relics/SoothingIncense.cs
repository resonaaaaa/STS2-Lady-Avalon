using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace LadyAvalon.Relics;

[RegisterRelic(typeof(LadyAvalonRelicPool))]
public sealed class SoothingIncense : AvalonRelic
{
    private bool _triggered;
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override string IconName => "relic_03";

    public override Task BeforeCombatStart()
    {
        _triggered = false;
        return Task.CompletedTask;
    }

    internal async Task AfterDreamApplied()
    {
        if (_triggered || !Owner.Creature.IsAlive || CombatManager.Instance.IsOverOrEnding) return;

        _triggered = true;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, 6, ValueProp.Unpowered, null, false);
    }
}
