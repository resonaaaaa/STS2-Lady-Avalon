using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Potions;

[RegisterPotion(typeof(LadyAvalonPotionPool))]
public sealed class BloomPotion : ModPotionTemplate
{
    public const string DesignId = "P001";
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;
    public override string? CustomImagePath => "res://LadyAvalon/images/potions/image/P001_Bloom Potion.png";
    public override string? CustomOutlinePath => "res://LadyAvalon/images/potions/outline/P001_Bloom Potion.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Petals", 3)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target) =>
        await PetalService.AddPetalsToHand(Owner, (int)DynamicVars["Petals"].BaseValue, this);
}
