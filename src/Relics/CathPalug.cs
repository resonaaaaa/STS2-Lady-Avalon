using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace LadyAvalon.Relics;

[RegisterRelic(typeof(LadyAvalonRelicPool))]
public sealed class CathPalug : AvalonRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override string IconName => "relic_08";

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext,
        CombatSide side, IEnumerable<Creature> participants)
    {
        var creature = Owner.Creature;
        if (side != CombatSide.Player || !participants.Contains(creature) || !creature.IsAlive ||
            CombatManager.Instance.IsOverOrEnding || creature.CombatState is not { } combat) return;

        var enemies = combat.Enemies.Where(enemy => enemy.IsAlive).ToArray();
        if (enemies.Length == 0 || !enemies.All(enemy => NightmareService.GetNightmare(enemy) > 0)) return;

        Flash();
        await PowerCmd.Apply<DrawCardsNextTurnPower>(choiceContext, creature, 1, creature, null);
    }
}
