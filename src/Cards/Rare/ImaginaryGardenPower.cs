using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterPower]
public sealed class ImaginaryGardenPower : ModPowerTemplate
{
    private CardPlay? _pendingPlay;
    private DreamState? _dreamBeforePlay;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S028_Imaginary Garden.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S028_Imaginary Garden.png";

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (_pendingPlay is null && cardPlay.PlayIndex == 0 && cardPlay.Card.Type == CardType.Skill &&
            ReferenceEquals(cardPlay.Player.Creature, Owner))
        {
            _pendingPlay = cardPlay;
            DreamService.TryGetState(cardPlay.Card, out _dreamBeforePlay);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!ReferenceEquals(cardPlay, _pendingPlay)) return;

        var player = cardPlay.Player;
        var source = cardPlay.Card;
        var snapshot = _dreamBeforePlay;
        var copies = Amount;
        _pendingPlay = null;
        _dreamBeforePlay = null;
        await PowerCmd.Remove(this);

        var hand = PileType.Hand.GetPile(player);
        for (var i = 0; i < copies && !CombatManager.Instance.IsOverOrEnding &&
            hand.Cards.Count < CardPile.MaxCardsInHand; i++)
        {
            var copy = source.CreateClone();
            if (snapshot is not null) DreamService.SetState(copy, snapshot);
            if (!copy.Keywords.Contains(CardKeyword.Retain))
                CardCmd.ApplyKeyword(copy, CardKeyword.Retain);
            await PetalService.AddGeneratedCopyToHand(copy, player, this);
        }
    }

}
