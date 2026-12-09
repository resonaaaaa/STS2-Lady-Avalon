using LadyAvalon.Mechanics.Nightmare;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Potions;

[RegisterPotion(typeof(LadyAvalonPotionPool))]
public sealed class NightmareDrink : ModPotionTemplate
{
    public const string DesignId = "P002";
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.AllEnemies;
    public override string? CustomImagePath => "res://LadyAvalon/images/potions/image/P002_Nightmare Drink.png";
    public override string? CustomOutlinePath => "res://LadyAvalon/images/potions/outline/P002_Nightmare Drink.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Nightmare", 15)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        if (Owner.Creature.CombatState is not { } combat) return;
        foreach (var enemy in combat.Enemies.Where(enemy => enemy.IsAlive).ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            await NightmareService.ApplyNightmare(choiceContext, enemy,
                (int)DynamicVars["Nightmare"].BaseValue, Owner.Creature);
        }
    }
}
