using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class WakeUpService : ModCardTemplate
{
    public const string DesignId = "R020";
    public WakeUpService() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R020_Wake-Up Service.png";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<WakeUpServicePower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

[RegisterPower]
public sealed class WakeUpServicePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S023_Wake-Up Service.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S023_Wake-Up Service.png";

    protected override string SmartDescriptionLocKey =>
        $"{Id.Entry}.{(Amount > 1 ? "descriptionPlural" : "description")}";

    private int _turn = -1;
    private int _used;

    internal void AfterActiveAwakening(CardModel card)
    {
        if (Owner.Player?.PlayerCombatState is not { } combat ||
            Owner.CombatState?.CurrentSide != CombatSide.Player) return;
        if (_turn != combat.TurnNumber)
        {
            _turn = combat.TurnNumber;
            _used = 0;
        }
        if (_used >= Amount) return;
        _used++;
        card.EnergyCost.SetUntilPlayed(0, reduceOnly: true);
        if (!card.HasStarCostX && card.CurrentStarCost > 0) card.SetStarCostUntilPlayed(0);
        card.InvokeEnergyCostChanged();
    }
}
