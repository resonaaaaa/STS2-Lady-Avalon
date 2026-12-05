using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Relics;

public abstract class AvalonRelic : ModRelicTemplate
{
    protected abstract string IconName { get; }
    public override string? CustomIconPath =>
        $"res://LadyAvalon/images/relics/small/{IconName}.png";
    public override string? CustomIconOutlinePath =>
        $"res://LadyAvalon/images/relics/outline/{IconName}.png";
    public override string? CustomBigIconPath =>
        $"res://LadyAvalon/images/relics/large/{IconName}.png";
}
