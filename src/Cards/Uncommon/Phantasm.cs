using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Phantasm : ModCardTemplate
{
    public const string DesignId = "U009";

    public Phantasm() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U009_Phantasm.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("NextTurnEnergy", 1)];

    private static bool IsAttack(CardModel card) => card.Type == CardType.Attack;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hand = PileType.Hand.GetPile(Owner);
        if (!hand.Cards.Any(IsAttack)) return;

        var selection = await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), IsAttack, this);
        if (selection.SingleOrDefault() is not { } attack || !hand.Cards.Contains(attack) ||
            CombatManager.Instance.IsOverOrEnding) return;

        if (await CardCmd.Exhaust(choiceContext, attack) is { success: true } &&
            !CombatManager.Instance.IsOverOrEnding)
        {
            await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature,
                DynamicVars["NextTurnEnergy"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["NextTurnEnergy"].UpgradeValueBy(1);
}
