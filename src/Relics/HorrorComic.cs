using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Content.Patches;

namespace LadyAvalon.Relics;

[RegisterRelic(typeof(LadyAvalonRelicPool))]
public sealed class HorrorComic : AvalonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override string IconName => "relic_05";

    public override async Task AfterSideTurnStartLate(CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        var creature = Owner.Creature;
        if (side != CombatSide.Player || !participants.Contains(creature) || !creature.IsAlive ||
            CombatManager.Instance.IsOverOrEnding || !combatState.Enemies.Any(enemy =>
                enemy.IsAlive && NightmareService.GetNightmare(enemy) > 0)) return;

        Flash();
        await PowerCmd.Apply<HorrorComicStrengthPower>(new ThrowingPlayerChoiceContext(), creature, 2, creature, null);
    }
}

[RegisterPower]
public sealed class HorrorComicStrengthPower : TemporaryStrengthPower, IModPowerAssetOverrides
{
    public override AbstractModel OriginModel => ModelDb.Relic<HorrorComic>();
    protected override bool IsPositive => true;

    public string? CustomIconPath => ImageHelper.GetImagePath("atlases/power_atlas.sprites/strength_power.tres");
    public string? CustomBigIconPath => ImageHelper.GetImagePath("powers/strength_power.png");
    public PowerAssetProfile AssetProfile => new(CustomIconPath, CustomBigIconPath);
}
