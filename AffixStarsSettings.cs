using ExileCore2.Shared.Attributes;
using ExileCore2.Shared.Interfaces;
using ExileCore2.Shared.Nodes;

namespace AffixStars;

public sealed class AffixStarsSettings : ISettings
{
    public ToggleNode Enable { get; set; } = new(true);

    [Menu("Show stars", "Also toggled by the small button next to the inventory while the ExCore menu is open.")]
    public ToggleNode ShowStars { get; set; } = new(true);

    [Menu("Show in stash")]
    public ToggleNode ShowStash { get; set; } = new(true);

    [Menu("Star size (%)")]
    public RangeNode<int> StarScale { get; set; } = new(100, 70, 160);
}
