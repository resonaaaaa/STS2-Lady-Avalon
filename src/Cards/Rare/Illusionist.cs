using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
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
public sealed class Illusionist : ModCardTemplate
{
    public const string DesignId = "R016";
    public Illusionist() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R016_Illusionist.png";

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<IllusionistPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

[RegisterPower]
public sealed class IllusionistPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S021_Illusionist.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S021_Illusionist.png";

    private int _lastTriggeredTurn = -1;

    internal async Task BeforeDreamApplied(CardModel card, DreamState? before)
    {
        var player = Owner.Player;
        var combat = player?.PlayerCombatState;
        if (before is { RemainingLayers: > 0 } || player is null || combat is null ||
            _lastTriggeredTurn == combat.TurnNumber ||
            Owner.CombatState?.CurrentSide != CombatSide.Player || CombatManager.Instance.IsOverOrEnding) return;

        _lastTriggeredTurn = combat.TurnNumber;
        var hand = PileType.Hand.GetPile(player);
        var count = Amount;
        for (var i = 0; i < count && hand.Cards.Count < CardPile.MaxCardsInHand &&
             !CombatManager.Instance.IsOverOrEnding; i++)
        {
            var copy = card.CreateClone();
            if (before is null) DreamService.ClearState(copy);
            else DreamService.SetState(copy, before);
            if (!copy.Keywords.Contains(CardKeyword.Ethereal)) CardCmd.ApplyKeyword(copy, CardKeyword.Ethereal);
            if (!copy.Keywords.Contains(CardKeyword.Exhaust)) CardCmd.ApplyKeyword(copy, CardKeyword.Exhaust);
            await PetalService.AddGeneratedCopyToHand(copy, player, this);
        }
    }
}
