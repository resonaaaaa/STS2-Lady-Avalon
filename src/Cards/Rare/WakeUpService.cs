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
    public const string DesignId = "U025";
    public WakeUpService() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U025_Wake-Up Service.png";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<WakeUpServicePower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);
}

[RegisterPower]
public sealed class WakeUpServicePower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S023_Wake-Up Service.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S023_Wake-Up Service.png";

    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

    internal async Task AfterActiveAwakening(PlayerChoiceContext choiceContext)
    {
        if (Owner.Player is not { } player || !Owner.IsAlive || CombatManager.Instance.IsOverOrEnding) return;
        Flash();
        await CardPileCmd.Draw(choiceContext, Amount, player);
    }
}
