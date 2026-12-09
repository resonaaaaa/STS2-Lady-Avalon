using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class InAFlash : ModCardTemplate, IDreamApplyingCard
{
    public const string DesignId = "R023";
    public InAFlash() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R023_In a Flash.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("DreamLayers", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<InAFlashPower>(choiceContext, Owner.Creature, 1, Owner.Creature, this);
        if (CombatManager.Instance.IsOverOrEnding) return;
        var selected = await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), DreamService.CanEnterDream, this);
        if (selected.SingleOrDefault() is { } card && PileType.Hand.GetPile(Owner).Cards.Contains(card))
            await DreamService.ApplyDream(card, (int)DynamicVars["DreamLayers"].BaseValue, choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars["DreamLayers"].UpgradeValueBy(1);
}

[RegisterPower]
public sealed class InAFlashPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S005_In a Flash.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S005_In a Flash.png";

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
            await PowerCmd.Remove(this);
    }
}
