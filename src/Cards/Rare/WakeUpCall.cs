using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class WakeUpCall : ModCardTemplate
{
    public const string DesignId = "R013";
    public WakeUpCall() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R013_Wake-Up Call.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("WakeDraw", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars["WakeDraw"].BaseValue, Owner);
        if (CombatManager.Instance.IsOverOrEnding) return;

        var hand = PileType.Hand.GetPile(Owner);
        foreach (var card in hand.Cards.Where(DreamService.IsAsleep).ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            if (!hand.Cards.Contains(card)) continue;
            if (await DreamService.AwakenDream(card) && card.Type == CardType.Attack && !card.EnergyCost.CostsX)
            {
                card.EnergyCost.SetThisCombat(0, reduceOnly: true);
                card.InvokeEnergyCostChanged();
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["WakeDraw"].UpgradeValueBy(1);
        AddKeyword(CardKeyword.Retain);
    }
}
