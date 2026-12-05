using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;
using LadyAvalon.Cards.Tokens;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon;

public sealed class LadyAvalonCardPool : TypeListCardPoolModel
{
    public override string Title => "Lady Avalon";
    public override string EnergyColorName => "ironclad";
    public override Color DeckEntryCardColor => new(0.72f, 0.58f, 0.85f);
    public override bool IsColorless => false;

    // Register Petal tokens for combat generation without offering them as rewards.
    protected override IEnumerable<CardModel> FilterThroughEpochs(
        UnlockState unlockState, IEnumerable<CardModel> cards) =>
        base.FilterThroughEpochs(unlockState, cards).Where(card => card is not Petal and not PetalArrow and not PetalShield);
}
