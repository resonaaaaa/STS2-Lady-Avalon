using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using LadyAvalon.Mechanics.Nightmare;
using LadyAvalon.Cards.Ancient;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Starter;

[RegisterCard(typeof(LadyAvalonCardPool))]
[RegisterArchaicToothTranscendence(typeof(ParadiseInvitation))]
public sealed class NightmareWhisper : ModCardTemplate
{
    public NightmareWhisper() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy, true) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/START-04_Nightmare Whisper.tres";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(8, ValueProp.Move), new DynamicVar("Nightmare", 5)];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new InvalidOperationException("Nightmare Whisper requires an enemy target.");
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash", null, null)
            .Execute(choiceContext);
        await NightmareService.ApplyNightmare(choiceContext, target,
            (int)DynamicVars["Nightmare"].BaseValue, Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Nightmare"].UpgradeValueBy(2);
    }
}

