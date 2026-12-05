using MegaCrit.Sts2.Core.Timeline;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Timeline.Scaffolding;

namespace LadyAvalon;

[RegisterEpoch]
[RegisterStoryEpoch(typeof(LadyAvalonStory))]
[AutoTimelineSlotAfterColumn(EpochEra.Seeds0)]
public sealed class LadyAvalonEpoch : ModEpochTemplate
{
    public override string Id => "LADY_AVALON_BEGINNING";
}