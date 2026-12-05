using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class WitheringGaze : ModCardTemplate
{
    public const string DesignId = "R019";
    public WitheringGaze() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R019_Withering Gaze.png";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<WitheringGazePower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

[RegisterPower]
public sealed class WitheringGazePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S022_Withering Gaze.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S022_Withering Gaze.png";

    public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) ||
            Owner.CombatState is not { } combat) return;

        foreach (var enemy in combat.Enemies.Where(enemy => enemy.IsAlive).ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            if (enemy.IsAlive && NightmareService.GetNightmare(enemy) > 0)
                await PowerCmd.Apply<WeakPower>(choiceContext, enemy, Amount, Owner, null);
        }
    }
}
