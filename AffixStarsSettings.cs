using ExileCore2.Shared.Attributes;
using ExileCore2.Shared.Interfaces;
using ExileCore2.Shared.Nodes;

namespace AffixStars;

public sealed class AffixStarsSettings : ISettings
{
    public ToggleNode Enable { get; set; } = new(true);

    [Menu("Valuation profile", "Choose conservative heuristics for your stage; this does not query live prices.")]
    public ListNode ValuationProfile { get; set; } = new()
    {
        Values = ["League start", "Levelling", "Endgame", "Uber endgame"],
        Value = "Endgame"
    };

    [Menu("Show stars", "Also toggled by the star icon above the inventory grid.")]
    public ToggleNode ShowStars { get; set; } = new(true);

    [Menu("Show in stash")]
    public ToggleNode ShowStash { get; set; } = new(true);

    [Menu("Highlight supported unique rolls", "A small curated set only; a star is not a price.")]
    public ToggleNode ShowUniques { get; set; } = new(true);

    [Menu("Show hints and warnings", "Item hints, limited swap comparisons and a character resistance check; not a price or upgrade guarantee.")]
    public ToggleNode ShowHints { get; set; } = new(true);

    [Menu("Alt-hover gear comparison", "Hold Alt over identified gear to view limited comparisons, including unstarred items. Requires hints and stars to be enabled.")]
    public ToggleNode AltCompare { get; set; } = new(true);

    [Menu("Star size (%)")]
    public RangeNode<int> StarScale { get; set; } = new(100, 70, 160);
}
