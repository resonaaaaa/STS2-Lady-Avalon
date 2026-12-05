using LadyAvalon.Mechanics.Dream;
using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Omen : ModCardTemplate
{
    public const string DesignId = "U029";
    public Omen() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U029_Omen.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Nightmare", 8)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Omen requires an enemy target.");
        await NightmareService.ApplyNightmare(choiceContext, target, (int)DynamicVars["Nightmare"].BaseValue, Owner.Creature, this);
        if (CombatManager.Instance.IsOverOrEnding) return;

        var discard = PileType.Discard.GetPile(Owner);
        if (discard.Cards.Count == 0) return;
        var selected = await CardSelectCmd.FromCombatPile(choiceContext, discard, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1));
        if (CombatManager.Instance.IsOverOrEnding || selected.SingleOrDefault() is not { } card ||
            !discard.Cards.Contains(card)) return;

        var moved = await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Top, this);
        if (moved.success && PileType.Draw.GetPile(Owner).Cards.Contains(card) &&
            DreamService.IsAsleep(card) && !CombatManager.Instance.IsOverOrEnding)
            await PowerCmd.Apply<EnergyNextTurnPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["Nightmare"].UpgradeValueBy(3);
}
