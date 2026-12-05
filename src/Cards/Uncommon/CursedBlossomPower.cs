using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class CursedBlossomPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.InstancedPerApplier;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S017_Cursed Blossom.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S017_Cursed Blossom.png";

    internal async Task AfterPetalGeneration(Creature generator, int generatedCount)
    {
        if (!ReferenceEquals(generator, Applier) || !generator.IsAlive) return;

        var choiceContext = new ThrowingPlayerChoiceContext();
        var layers = Amount;
        for (var petal = 0; petal < generatedCount; petal++)
        {
            if (!Owner.IsAlive || CombatManager.Instance.IsOverOrEnding) return;
            await NightmareService.ApplyNightmare(choiceContext, Owner, layers, generator);
        }
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && (Applier is not { IsAlive: true } || participants.Contains(Applier)))
            await PowerCmd.Remove(this);
    }
}
