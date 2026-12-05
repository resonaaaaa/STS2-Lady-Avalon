using MegaCrit.Sts2.Core.Entities.Players;
using STS2RitsuLib.Combat.SecondaryResources;

namespace LadyAvalon.Mechanics.Shaping;

public readonly record struct ShapingState(int Temporary, int Permanent)
{
    public long Total => (long)Temporary + Permanent;
}

public static class ShapingService
{
    private static SecondaryResourceDefinition? _temporary;
    private static SecondaryResourceDefinition? _permanent;

    public static string TemporaryResourceId => _temporary?.Id
        ?? throw new InvalidOperationException("Shaping has not been registered.");

    public static string PermanentResourceId => _permanent?.Id
        ?? throw new InvalidOperationException("Shaping has not been registered.");

    public static void Register()
    {
        var registry = ModSecondaryResourceRegistry.For(ModEntry.ModId);
        _temporary = registry.Register("shaping_temporary", new SecondaryResourceDefinition(
            hardMaxAmount: int.MaxValue,
            persistencePolicy: SecondaryResourcePersistencePolicy.Combat));
        _permanent = registry.Register("shaping_permanent", new SecondaryResourceDefinition(
            hardMaxAmount: int.MaxValue,
            persistencePolicy: SecondaryResourcePersistencePolicy.Combat));
    }

    public static ShapingState GetState(Player player) =>
        new(GetTemporaryShaping(player), GetPermanentShaping(player));

    public static long GetTotalShaping(Player player) => GetState(player).Total;
    public static int GetTemporaryShaping(Player player) =>
        SecondaryResourceCmd.Get(player, TemporaryResourceId);
    public static int GetPermanentShaping(Player player) =>
        SecondaryResourceCmd.Get(player, PermanentResourceId);

    public static async Task<int> GainTemporaryShaping(Player player, int amount)
    {
        RequirePositive(amount);
        var current = await SecondaryResourceCmd.Gain(player, TemporaryResourceId, amount);
        await ShapingBuffSync.Sync(player);
        return current;
    }

    public static async Task<int> GainPermanentShaping(Player player, int amount)
    {
        RequirePositive(amount);
        var current = await SecondaryResourceCmd.Gain(player, PermanentResourceId, amount);
        await ShapingBuffSync.Sync(player);
        return current;
    }

    public static async Task<int> ClearTemporaryShaping(Player player)
    {
        var current = await SecondaryResourceCmd.Set(player, TemporaryResourceId, 0);
        await ShapingBuffSync.Sync(player);
        return current;
    }

    public static async Task ClearCombatShaping(Player player)
    {
        await SecondaryResourceCmd.Set(player, TemporaryResourceId, 0);
        await SecondaryResourceCmd.Set(player, PermanentResourceId, 0);
    }

    private static void RequirePositive(int amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Shaping gain must be positive.");
    }
}
