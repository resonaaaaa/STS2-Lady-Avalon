using System.Text.RegularExpressions;
using LadyAvalon.Cards.Tokens;
using LadyAvalon.Mechanics.Dream;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models.Capabilities;

namespace LadyAvalon.Cards;

[RegisterModelCapability]
[RegisterDefaultModelCapability(typeof(CardModel))]
public sealed class AvalonKeywordHoverTips : ModelCapability, ICardHoverTipContributor
{
    private const string Dream = "DREAM";
    private static readonly Regex UpgradeText = new(@"\{IfUpgraded:show:([^{}|]*)\|([^{}]*)\}");

    internal enum PetalPreview { Petal, Arrow, UpgradedArrow, Shield, UpgradedShield }

    private static readonly (string Key, string[] Markers)[] Keywords =
    [
        ("AWAKENING", ["[purple][b]梦醒[/b][/purple]", "[purple][b]Awakening[/b][/purple]"]),
        ("FALLING_FLOWER", ["[blue][b]落花[/b][/blue]", "[blue][b]Falling Flower[/b][/blue]"]),
        ("NIGHTMARE", ["[purple]噩梦[/purple]", "[purple]Nightmare[/purple]"]),
        (Dream, ["[purple]梦境[/purple]", "[purple]Dream[/purple]",
            "[purple]dreaming[/purple]", "[purple]sleeping[/purple]"]),
        ("AWAKEN", ["[gold]唤醒[/gold]", "[gold]苏醒[/gold]", "[gold]awaken[/gold]",
            "[gold]awakens[/gold]", "[gold]awakened[/gold]", "[gold]awakening[/gold]"]),
        ("SHAPING", ["[gold]塑造[/gold]", "[gold]Shaping[/gold]"]),
    ];

    public IEnumerable<IHoverTip> GetHoverTips(CardModel card)
    {
        var description = card.GetType().Assembly == typeof(AvalonKeywordHoverTips).Assembly
            ? card.Description.GetRawText()
            : string.Empty;

        foreach (var keyword in FindKeywordKeys(description, DreamService.TryGetState(card, out _)))
        {
            var entry = $"LADY_AVALON_KEYWORD_{keyword}";
            yield return new HoverTip(new LocString("cards", entry + ".title"),
                new LocString("cards", entry + ".description"), null);
        }

        foreach (var preview in FindPetalPreviews(description, card.IsUpgraded))
        {
            yield return preview switch
            {
                PetalPreview.Arrow => HoverTipFactory.FromCard<PetalArrow>(false),
                PetalPreview.UpgradedArrow => HoverTipFactory.FromCard<PetalArrow>(true),
                PetalPreview.Shield => HoverTipFactory.FromCard<PetalShield>(false),
                PetalPreview.UpgradedShield => HoverTipFactory.FromCard<PetalShield>(true),
                _ => HoverTipFactory.FromCard<Petal>(false),
            };
        }
    }

    internal static IEnumerable<PetalPreview> FindPetalPreviews(string description, bool upgraded)
    {
        var visibleText = UpgradeText.Replace(description, match => match.Groups[upgraded ? 1 : 2].Value);
        bool Contains(string color, params string[] names) =>
            names.Any(name => visibleText.Contains($"[{color}]{name}[/{color}]", StringComparison.OrdinalIgnoreCase));

        if (Contains("gold", "花瓣", "Petal", "Petals", "Petal(s)"))
            yield return PetalPreview.Petal;
        if (Contains("gold", "花之矢", "Petal Arrow", "Petal Arrows"))
            yield return PetalPreview.Arrow;
        if (Contains("green", "花之矢", "花之矢+", "Petal Arrow", "Petal Arrow+", "Petal Arrows+"))
            yield return PetalPreview.UpgradedArrow;
        if (Contains("gold", "花之盾", "Petal Shield", "Petal Shields"))
            yield return PetalPreview.Shield;
        if (Contains("green", "花之盾+", "Petal Shield+", "Petal Shields+"))
            yield return PetalPreview.UpgradedShield;
    }

    internal static IEnumerable<string> FindKeywordKeys(string description, bool hasDream)
    {
        foreach (var (key, markers) in Keywords)
        {
            if ((hasDream && key == Dream) ||
                markers.Any(marker => description.Contains(marker, StringComparison.OrdinalIgnoreCase)))
            {
                yield return key;
            }
        }
    }
}
