using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace LadyAvalon.Relics;

[RegisterRelic(typeof(LadyAvalonRelicPool))]
public sealed class CrownOfThorns : AvalonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override string IconName => "relic_04";

    internal async Task AfterFallingFlower(PlayerChoiceContext choiceContext, int consumed)
    {
        var creature = Owner.Creature;
        if (consumed < 3 || !creature.IsAlive || CombatManager.Instance.IsOverOrEnding ||
            creature.CombatState is not { } combat) return;

        var enemies = combat.Enemies.Where(enemy => enemy.IsAlive).ToArray();
        if (enemies.Length == 0) return;

        Flash(enemies);
        await CreatureCmd.Damage(choiceContext, enemies, 7, ValueProp.Unpowered, creature);
    }
}
