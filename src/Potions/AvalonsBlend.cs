using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Potions;

[RegisterPotion(typeof(LadyAvalonPotionPool))]
public sealed class AvalonsBlend : ModPotionTemplate
{
    public const string DesignId = "P003";
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override PotionUsage Usage => PotionUsage.AnyTime;
    public override TargetType TargetType => TargetType.Self;
    public override string? CustomImagePath => "res://LadyAvalon/images/potions/image/P003_Avalon's Blend.png";
    public override string? CustomOutlinePath => "res://LadyAvalon/images/potions/outline/P003_Avalon's Blend.png";
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Heal", 10)];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await CreatureCmd.Heal(Owner.Creature, DynamicVars["Heal"].BaseValue, playAnim: true);

        if (Owner.Creature.CombatState is null || !CombatManager.Instance.IsInProgress ||
            CombatManager.Instance.IsOverOrEnding) return;

        var hand = PileType.Hand.GetPile(Owner);
        foreach (var card in hand.Cards.Where(DreamService.IsAsleep).ToArray())
        {
            if (CombatManager.Instance.IsOverOrEnding) break;
            if (hand.Cards.Contains(card))
                await DreamService.AwakenDream(card, choiceContext);
        }
    }
}
