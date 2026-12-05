using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class RousingBlow : ModCardTemplate
{
    public const string DesignId = "U007";

    public RousingBlow() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U007_Rousing Blow.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(15, ValueProp.Move)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var enemy = cardPlay.Target ?? throw new InvalidOperationException("Rousing Blow requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(enemy)
            .WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (CombatManager.Instance.IsOverOrEnding || !PileType.Hand.GetPile(Owner).Cards.Any(DreamService.IsAsleep)) return;

        var selection = await CardSelectCmd.FromHand(choiceContext, Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 1), DreamService.IsAsleep, this);
        var target = selection.SingleOrDefault();
        if (target is not null && PileType.Hand.GetPile(Owner).Cards.Contains(target) &&
            DreamService.TryGetState(target, out var dream) && dream is { RemainingLayers: > 0 })
            await DreamService.ReduceDream(target, dream.RemainingLayers);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
