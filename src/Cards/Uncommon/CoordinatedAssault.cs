using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class CoordinatedAssault : ModCardTemplate
{
    public const string DesignId = "U020";
    public CoordinatedAssault() : base(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/U020_Coordinated Assault.png";
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];

    internal static int HitCount(int x, bool awakened) => x + (awakened ? 2 : 0);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Coordinated Assault requires an enemy target.");
        var awakened = AwakeningBonus.IsReady(this);
        var hits = HitCount(ResolveEnergyXValue(), awakened);
        if (hits > 0)
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
                .WithHitCount(hits).WithHitFx("vfx/vfx_attack_slash", null, null).Execute(choiceContext);
        if (awakened) AwakeningBonus.Consume(this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
