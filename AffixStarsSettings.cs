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

    [Menu("Automatic levelling screening", "Use levelling rules through character level 80 when the Endgame profile is selected.")]
    public ToggleNode AutoLevelling { get; set; } = new(true);

    [Menu("Show stars", "Also toggles crafting markers; use the star button above the inventory grid.")]
    public ToggleNode ShowStars { get; set; } = new(true);

    [Menu("Show in stash")]
    public ToggleNode ShowStash { get; set; } = new(true);

    [Menu("Item frames", "Draw static frames around starred items and crafting opportunities.")]
    public ToggleNode ShowItemFrames { get; set; } = new(true);

    [Menu("Highlight supported unique rolls", "A small curated set only; a star is not a price.")]
    public ToggleNode ShowUniques { get; set; } = new(true);

    [Menu("Show hints and warnings", "Item and crafting hints, limited comparisons and resistance checks; not a price or upgrade guarantee.")]
    public ToggleNode ShowHints { get; set; } = new(true);

    [Menu("Alt-hover gear comparison", "Hold Alt over identified gear to view limited comparisons, including unstarred items. Requires hints and stars to be enabled.")]
    public ToggleNode AltCompare { get; set; } = new(true);

    [Menu("Star size (%)")]
    public RangeNode<int> StarScale { get; set; } = new(100, 70, 160);

    [Menu("Panel text size (%)", "Scales all NotTrash comparison, item and crafting panels.")]
    public RangeNode<int> PanelScale { get; set; } = new(100, 80, 160);
}
