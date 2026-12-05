using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Utils;

namespace LadyAvalon.Relics;

[RegisterRelic(typeof(LadyAvalonRelicPool))]
public sealed class TinyPottedPlant : AvalonRelic
{
    private const int PetalsPerEnergy = 10;
    private static readonly SavedAttachedState<RelicModel, int> PetalProgress =
        new("LadyAvalonTinyPottedPlantProgress", () => 0);

    internal static void Initialize() => _ = PetalProgress;
    public override RelicRarity Rarity => RelicRarity.Rare;
    public override bool ShowCounter => true;
    public override int DisplayAmount => PetalProgress.GetValueOrDefault(this);
    protected override string IconName => "relic_07";

    internal static (int Rewards, int Remainder) CountRewards(int progress, int generated)
    {
        var total = (long)progress + generated;
        return ((int)(total / PetalsPerEnergy), (int)(total % PetalsPerEnergy));
    }

    internal async Task AfterPetalGeneration(int generated)
    {
        if (generated <= 0) return;

        var (rewards, remainder) = CountRewards(DisplayAmount, generated);
        PetalProgress.Set(this, remainder);
        InvokeDisplayAmountChanged();
        for (var i = 0; i < rewards && Owner.Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding; i++)
        {
            Flash();
            await PlayerCmd.GainEnergy(1, Owner);
        }
    }
}
