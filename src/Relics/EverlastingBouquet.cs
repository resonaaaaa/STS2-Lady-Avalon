using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using STS2RitsuLib.Interop.AutoRegistration;

namespace LadyAvalon.Relics;

[RegisterRelic(typeof(LadyAvalonRelicPool))]
public sealed class EverlastingBouquet : AvalonRelic
{
    private bool _triggered;
    public override RelicRarity Rarity => RelicRarity.Shop;
    protected override string IconName => "everlasting_bouquet";

    public override Task BeforeCombatStart()
    {
        _triggered = false;
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (_triggered || !ReferenceEquals(player, Owner) || !player.Creature.IsAlive ||
            CombatManager.Instance.IsOverOrEnding) return;

        _triggered = true;
        Flash();
        await PetalService.AddPetalArrowsToHand(player, 2, this);
    }
}
