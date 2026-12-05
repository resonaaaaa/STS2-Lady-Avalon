using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Parasite : ModCardTemplate
{
    public const string DesignId = "R009";
    public Parasite() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R009_Parasite.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("ParasiteCount", 1)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CombatManager.Instance.IsOverOrEnding) return;

        var count = (int)DynamicVars["ParasiteCount"].BaseValue;
        var draw = PileType.Draw.GetPile(Owner);
        var selectionCount = Math.Min(count, draw.Cards.Count);
        if (selectionCount > 0)
        {
            var selected = await CardSelectCmd.FromCombatPile(choiceContext, draw, Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, selectionCount));
            foreach (var card in selected.ToArray())
            {
                if (CombatManager.Instance.IsOverOrEnding) return;
                if (draw.Cards.Contains(card))
                    await CardCmd.Exhaust(choiceContext, card);
            }
        }

        if (!CombatManager.Instance.IsOverOrEnding)
            await PetalService.AddPetalsToHand(Owner, count, this);
    }

    protected override void OnUpgrade() => DynamicVars["ParasiteCount"].UpgradeValueBy(1);
}
