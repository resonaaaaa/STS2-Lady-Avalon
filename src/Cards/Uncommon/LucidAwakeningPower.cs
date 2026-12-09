using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Uncommon;

[RegisterPower]
public sealed class LucidAwakeningPower : ModPowerTemplate
{
    private int _usedTurn = -1;
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string? CustomIconPath => "res://LadyAvalon/images/powers/thumbnail/S013_Lucid Dream.png";
    public override string? CustomBigIconPath => "res://LadyAvalon/images/powers/large/S013_Lucid Dream.png";

    private bool IsFree(CardModel card, Player player) =>
        ReferenceEquals(player, Owner.Player) && ReferenceEquals(card.Owner, player) &&
        Owner.CombatState?.CurrentSide == CombatSide.Player &&
        player.PlayerCombatState is { } combat && _usedTurn != combat.TurnNumber &&
        !card.EnergyCost.CostsX && !card.HasStarCostX && DreamService.HasPendingAwakeningBonus(card);

    public override bool TryModifyEnergyCostInCombatLate(CardModel card, decimal originalCost, out decimal modifiedCost) =>
        TryMakeFree(card, originalCost, out modifiedCost);

    public override bool TryModifyStarCost(CardModel card, decimal originalCost, out decimal modifiedCost) =>
        TryMakeFree(card, originalCost, out modifiedCost);

    private bool TryMakeFree(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        var free = Owner.Player is { } player && IsFree(card, player);
        modifiedCost = free ? 0 : originalCost;
        return free && originalCost != 0;
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        var player = cardPlay.Player;
        if (cardPlay.PlayIndex == 0 && !cardPlay.IsAutoPlay &&
            cardPlay.Resources is { EnergySpent: 0, StarsSpent: 0 } &&
            IsFree(cardPlay.Card, player) && player.PlayerCombatState is { } combat)
        {
            _usedTurn = combat.TurnNumber;
            Refresh(player);
        }
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (ReferenceEquals(player, Owner.Player)) Refresh(player);
        return Task.CompletedTask;
    }

    internal static void Refresh(Player player)
    {
        if (player.PlayerCombatState is not { } combat) return;
        foreach (var card in combat.AllCards.Where(DreamService.HasPendingAwakeningBonus))
            card.InvokeEnergyCostChanged();
    }
}
