using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Phantasm : ModCardTemplate
{
    public const string DesignId = "U009";

    public Phantasm() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U009_Phantasm.png";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];

    private static bool IsAttack(CardModel card) => card.Type == CardType.Attack;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var hand = PileType.Hand.GetPile(Owner);
        if (hand.Cards.Any(IsAttack))
        {
            var selection = await CardSelectCmd.FromHand(choiceContext, Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 1), IsAttack, this);
            if (!CombatManager.Instance.IsOverOrEnding &&
                selection.SingleOrDefault() is { } attack && hand.Cards.Contains(attack))
                await CardCmd.Exhaust(choiceContext, attack);
        }

        if (!CombatManager.Instance.IsOverOrEnding)
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay, false);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
