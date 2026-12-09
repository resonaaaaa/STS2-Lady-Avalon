using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class NightlongVigil : ModCardTemplate
{
    public const string DesignId = "R024";
    public NightlongVigil() : base(0, CardType.Skill, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R024_Nightlong Vigil.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hand = PileType.Hand.GetPile(Owner);
        foreach (var card in hand.Cards.Where(DreamService.IsAsleep).ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) return;
            if (hand.Cards.Contains(card)) await DreamService.AwakenDream(card, choiceContext);
        }
        if (!CombatManager.Instance.IsOverOrEnding &&
            !Owner.Creature.Powers.Any(power => power is NightlongVigilPower))
            await PowerCmd.Apply<NightlongVigilPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

[RegisterPower]
public sealed class NightlongVigilPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    // A numeric counter renders even at zero. The card only creates one instance.
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S006_Nightlong Vigil.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S006_Nightlong Vigil.png";

    internal const int PlayLimit = 2;
    private int _remaining = PlayLimit;
    public override int DisplayAmount => _remaining;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Remaining", PlayLimit)];

    public override bool ShouldPlay(CardModel card, AutoPlayType autoPlayType) =>
        _remaining > 0 || !ReferenceEquals(card.Owner?.Creature, Owner);

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.PlayIndex == 0 && ReferenceEquals(cardPlay.Player.Creature, Owner) && _remaining > 0)
        {
            _remaining--;
            DynamicVars["Remaining"].BaseValue = _remaining;
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
            await PowerCmd.Remove(this);
    }
}
