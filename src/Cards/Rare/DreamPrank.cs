using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class DreamPrank : ModCardTemplate
{
    public const string DesignId = "R017";
    public DreamPrank() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R017_Dream Prank.png";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Buffer", 1)];
    protected override bool IsPlayable => base.IsPlayable && IsMutable &&
        Owner?.PlayerCombatState is not null && PileType.Hand.GetPile(Owner).Cards.Any(DreamService.IsAsleep);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Owner.Creature.CombatState is not { } combat) return;
        var sleeping = PileType.Hand.GetPile(Owner).Cards.Where(DreamService.IsAsleep).ToArray();
        if (sleeping.Length == 0) return;

        var sacrifice = combat.RunState.Rng.CombatCardSelection.NextItem(sleeping);
        if (sacrifice is not null && await CardCmd.Exhaust(choiceContext, sacrifice) is { success: true } &&
            !CombatManager.Instance.IsOverOrEnding)
        {
            await PowerCmd.Apply<BufferPower>(choiceContext, Owner.Creature,
                DynamicVars["Buffer"].BaseValue, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Buffer"].UpgradeValueBy(1);
}
