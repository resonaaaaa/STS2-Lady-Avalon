using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class WhisperingNightmaresPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S007_Nightmare Whisper.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S007_Nightmare Whisper.png";

    public override async Task AfterSideTurnStart(CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Amount <= 0 ||
            CombatManager.Instance.IsOverOrEnding) return;

        var candidates = combatState.Enemies.Where(enemy => enemy.IsAlive).ToArray();
        if (candidates.Length == 0) return;
        var target = candidates.Length == 1 ? candidates[0] : combatState.RunState.Rng.CombatTargets.NextItem(candidates);
        if (target is not null)
            await NightmareService.ApplyNightmare(new ThrowingPlayerChoiceContext(), target, Amount, Owner);
    }
}
