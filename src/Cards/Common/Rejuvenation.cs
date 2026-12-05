using LadyAvalon.Mechanics.Petals;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace LadyAvalon.Cards.Common;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Rejuvenation : ModCardTemplate, IFallingFlowerCard
{
    public const string DesignId = "C010";
    public Rejuvenation() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, true) { }
    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/C010_Rejuvenation.tres";
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var consumed = await FallingFlowerService.ConsumeAllPetalsInHand(Owner, choiceContext, this);
        if (CombatManager.Instance.IsOverOrEnding) return;
        var generated = await PetalService.AddPetalsToHand(Owner, 4, this);
        ModEntry.Logger.Info($"Rejuvenation resolved: consumed={consumed}, generated={generated}.");
    }
}
