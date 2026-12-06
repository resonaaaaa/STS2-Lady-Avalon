using LadyAvalon.Cards.Tokens;
using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Nourish : ModCardTemplate
{
    public const string DesignId = "U026";
    public Nourish() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U026_Nourish.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("NextTurnEnergy", 3)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hand = PileType.Hand.GetPile(Owner);
        var targets = hand.Cards.Where(card => card.Type != CardType.Skill && card is not Petal).ToArray();
        foreach (var card in targets)
        {
            if (CombatManager.Instance.IsOverOrEnding) return;
            await PetalService.TransformHandCardToPetal(Owner, card, this);
        }

        if (!CombatManager.Instance.IsOverOrEnding)
            await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature,
                DynamicVars["NextTurnEnergy"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["NextTurnEnergy"].UpgradeValueBy(1);
}
