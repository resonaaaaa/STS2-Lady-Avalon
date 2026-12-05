using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon;

// Keep these cards in ModelDb for relics, saves and card previews, with no rollable entries.
[RegisterSharedCardPool]
public sealed class LadyAvalonRelicCardPool : TypeListCardPoolModel
{
    public override string Title => "Lady Avalon";
    public override string EnergyColorName => "ironclad";
    public override Color DeckEntryCardColor => new(0.72f, 0.58f, 0.85f);
    public override bool IsColorless => false;

    protected override IEnumerable<CardModel> FilterThroughEpochs(UnlockState unlockState,
        IEnumerable<CardModel> cards) => [];
}
