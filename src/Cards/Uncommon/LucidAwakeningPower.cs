using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Utils;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class LucidAwakeningPower : ModPowerTemplate
{
    private static readonly SavedAttachedState<PowerModel, int> LastTriggeredTurn =
        new("LadyAvalonLucidAwakeningTurn", () => -1);

    internal static void Initialize() => _ = LastTriggeredTurn;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S013_Lucid Dream.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S013_Lucid Dream.png";

    // Resolve the first drawn card before reactive draws can reach the next one.
    public override async Task AfterCardDrawnEarly(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        var player = Owner.Player;
        if (player?.PlayerCombatState is not { } combat || !ReferenceEquals(card.Owner, player) ||
            Amount <= 0 || CombatManager.Instance.IsOverOrEnding || LastTriggeredTurn.GetValueOrDefault(this, -1) == combat.TurnNumber ||
            !DreamService.IsAsleep(card))
            return;

        LastTriggeredTurn.Set(this, combat.TurnNumber);
        Owner.Powers.OfType<LucidDreamPower>().FirstOrDefault()?.RecordSleepingDraw(card);
        await DreamService.ReduceDream(card, Amount, isActive: false);
    }
}
