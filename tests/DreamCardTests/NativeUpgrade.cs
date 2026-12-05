using System.Reflection;
using MegaCrit.Sts2.Core.Models;

internal static class NativeUpgrade
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    internal static void Apply(CardModel card)
    {
        // The standalone runner has no ModelDb. Mark the test instance mutable,
        // then use the same keyword, cost and dynamic-var upgrade path as the game.
        typeof(AbstractModel).GetField("<IsMutable>k__BackingField", Instance)!.SetValue(card, true);
        typeof(CardModel).GetMethod("UpgradeInternal", Instance)!.Invoke(card, [false]);
        typeof(CardModel).GetMethod("FinalizeUpgradeInternal", Instance)!.Invoke(card, null);
    }
}
