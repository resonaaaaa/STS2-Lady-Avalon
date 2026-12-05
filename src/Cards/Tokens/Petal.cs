using MegaCrit.Sts2.Core.Entities.Cards;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using LadyAvalon.Mechanics.Petals;

namespace LadyAvalon.Cards.Tokens;

[RegisterCard(typeof(LadyAvalonCardPool))]
public sealed class Petal : ModCardTemplate, IPetalCard
{
    public const string DesignId = "TOKEN-01";

    public Petal() : base(-1, CardType.Status, CardRarity.Status, TargetType.None, false) { }

    public override string? CustomPortraitPath => "res://LadyAvalon/images/cards/TOKEN-01_Petal.tres";
    public override int MaxUpgradeLevel => 0;
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [CardKeyword.Unplayable, CardKeyword.Ethereal];
}



