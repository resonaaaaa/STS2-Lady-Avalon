namespace LadyAvalon.Mechanics.Dream;

public sealed class DreamState
{
    public bool HasDreamState { get; set; }
    public int RemainingLayers { get; set; }
    public long PendingDamageBonus { get; set; }
    public long PendingBlockBonus { get; set; }
    public long LastTickedTurnId { get; set; } = -1;

    public DreamState Clone() => new()
    {
        HasDreamState = HasDreamState,
        RemainingLayers = RemainingLayers,
        PendingDamageBonus = PendingDamageBonus,
        PendingBlockBonus = PendingBlockBonus,
        LastTickedTurnId = LastTickedTurnId
    };
}
