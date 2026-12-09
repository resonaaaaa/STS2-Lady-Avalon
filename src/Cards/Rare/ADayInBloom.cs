using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Rare;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class ADayInBloom : ModCardTemplate
{
    public const string DesignId = "R022";
    public ADayInBloom() : base(1, CardType.Power, CardRarity.Rare, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/R022_A Day in Bloom.png";

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("ExtraPetals", 2)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var current = Owner.Creature.Powers.OfType<ADayInBloomPower>().FirstOrDefault();
        var amount = DynamicVars["ExtraPetals"].BaseValue;
        var extra = amount - (current?.Amount ?? 0);
        if (extra > 0)
            await PowerCmd.Apply<ADayInBloomPower>(choiceContext, Owner.Creature, extra, Owner.Creature, this);
    }

    protected override void OnUpgrade() => DynamicVars["ExtraPetals"].UpgradeValueBy(1);
}

[RegisterPower]
public sealed class ADayInBloomPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S024_A Day in Bloom.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S024_A Day in Bloom.png";
}
