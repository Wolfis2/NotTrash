using System;
using System.Collections.Generic;
using System.Linq;

namespace AffixStars;

public static partial class AffixRules
{
    public readonly record struct WeaponHand(string ItemClass, IReadOnlyList<Modifier> Mods);
    public readonly record struct WeaponSwap(string Label, bool RemoveMain, bool RemoveOffhand, string Note = null);
    private const string GiantBloodRequirement = "Requires Giant's Blood or an equivalent effect; verify weapon attribute requirements.";

    public static IReadOnlyList<string> GiantBloodContext(bool? allocated) => allocated == true
        ? ["Passive tree includes Giant's Blood; check its weapon-set allocation and tripled martial-weapon attribute requirements."]
        : [];

    public static bool IsWeaponComparisonClass(string itemClass) =>
        WeaponClass(itemClass) != WeaponKind.Unknown;

    public static bool IsWeaponClass(string itemClass) =>
        WeaponClass(itemClass) is WeaponKind.OneHand or WeaponKind.DualWield or WeaponKind.TwoHand or WeaponKind.Giant or WeaponKind.Bow;

    private enum WeaponKind { Unknown, OneHand, DualWield, TwoHand, Giant, Bow, Offhand, Quiver }

    private static WeaponKind WeaponClass(string itemClass) => NormalizeItemClass(itemClass) switch
    {
        "Shield" or "Buckler" or "Focus" => WeaponKind.Offhand,
        "Quiver" => WeaponKind.Quiver,
        "Bow" => WeaponKind.Bow,
        "Wand" or "Sceptre" or "Spear" or "Flail" => WeaponKind.OneHand,
        "Dagger" or "Claw" or "One Hand Sword" or "One Hand Mace" or "One Hand Axe" => WeaponKind.DualWield,
        "Two Hand Sword" or "Two Hand Mace" or "Two Hand Axe" => WeaponKind.Giant,
        "Staff" or "Warstaff" or "Crossbow" or "Talisman" or "Trap" => WeaponKind.TwoHand,
        _ => WeaponKind.Unknown
    };

    private static string WeaponFamily(string itemClass) => itemClass switch
    {
        "One Hand Sword" or "Two Hand Sword" => "Sword",
        "One Hand Mace" or "Two Hand Mace" => "Mace",
        "One Hand Axe" or "Two Hand Axe" => "Axe",
        "Dagger" => "Dagger",
        "Claw" => "Claw",
        _ => null
    };

    private static bool CanDualWield(string first, string second) =>
        WeaponFamily(first) is { } family && family == WeaponFamily(second);

    public static IReadOnlyList<WeaponSwap> WeaponSwapPlans(string candidate, WeaponHand? main, WeaponHand? offhand)
    {
        var kind = WeaponClass(candidate);
        var plans = new List<WeaponSwap>();
        if (kind == WeaponKind.Unknown) return plans;
        if (!main.HasValue || !offhand.HasValue || main.Value.Mods == null || offhand.Value.Mods == null)
            return [new("Weapon set", false, false, "Weapon set data unavailable.")];

        string mainClass = main.Value.ItemClass;
        string offClass = offhand.Value.ItemClass;
        var mainKind = WeaponClass(mainClass);
        var offKind = WeaponClass(offClass);
        if ((mainClass != null && mainKind == WeaponKind.Unknown) ||
            (offClass != null && offKind == WeaponKind.Unknown))
            return [new("Weapon set", false, false, "Equipped weapon type unavailable.")];

        if (kind is WeaponKind.Offhand or WeaponKind.Quiver)
        {
            if (kind == WeaponKind.Quiver && mainKind != WeaponKind.Bow)
                return [new("Off-hand", false, false, "A quiver requires a bow in this set.")];
            if (kind == WeaponKind.Offhand && mainKind is WeaponKind.Bow or WeaponKind.TwoHand)
                return [new("Off-hand", false, false, "Incompatible with this two-handed weapon.")];
            string note = mainKind == WeaponKind.Giant ? GiantBloodRequirement : null;
            return [new("Off-hand", false, true, note)];
        }

        if (kind is WeaponKind.TwoHand or WeaponKind.Bow or WeaponKind.Giant)
        {
            bool removeOffhand = offClass != null && !(kind == WeaponKind.Bow && offKind == WeaponKind.Quiver);
            string label = kind == WeaponKind.Bow && offKind == WeaponKind.Quiver ? "Bow (keeps quiver)"
                : kind == WeaponKind.Giant && offClass != null ? "Both hands (without Giant's Blood)" : "Both hands";
            plans.Add(new(label,
                true, removeOffhand, removeOffhand ? "Also removes the off-hand." : null));
            if (kind == WeaponKind.Giant)
            {
                bool compatibleOffhand = offClass == null || offKind == WeaponKind.Offhand ||
                    (offKind is WeaponKind.DualWield or WeaponKind.Giant && CanDualWield(candidate, offClass));
                if (compatibleOffhand && offClass != null)
                    plans.Add(new("Main hand", true, false, GiantBloodRequirement));
                if (mainClass != null && CanDualWield(candidate, mainClass))
                    plans.Add(new("Off-hand", false, true, GiantBloodRequirement));
            }
            return plans;
        }

        bool keepOffhand = offClass == null || offKind == WeaponKind.Offhand ||
            (kind == WeaponKind.DualWield && offKind is WeaponKind.DualWield or WeaponKind.Giant &&
             CanDualWield(candidate, offClass));
        plans.Add(new("Main hand", true, !keepOffhand,
            keepOffhand ? null : "Also removes the incompatible off-hand."));
        if (kind == WeaponKind.DualWield)
        {
            if (mainClass != null && CanDualWield(candidate, mainClass))
                plans.Add(new("Off-hand", false, true,
                    mainKind == WeaponKind.Giant ? GiantBloodRequirement : null));
            else
                plans.Add(new("Off-hand", false, false, "Requires a compatible weapon in the main hand."));
        }
        return plans;
    }

    public static int SelectWeaponSet(IReadOnlyList<int> sets, int? active, int cycle)
    {
        if (sets.Count == 0) return -1;
        int start = active.HasValue ? Array.IndexOf(sets is int[] array ? array : new List<int>(sets).ToArray(), active.Value) : -1;
        int index = ((start < 0 ? 0 : start) + cycle) % sets.Count;
        return sets[index < 0 ? index + sets.Count : index];
    }

    public static int[] AvailableWeaponSets(IEnumerable<int> observed, int? active)
    {
        var sets = observed.Where(set => set is >= 0 and <= 2).ToHashSet();
        if (sets.Count == 0 && active is not (>= 0 and <= 2)) return [];
        sets.Add(0);
        sets.Add(1);
        if (active is >= 0 and <= 2) sets.Add(active.Value);
        return sets.Order().ToArray();
    }

    public static int WeaponWheelSteps(ref int remainder, int delta)
    {
        int total = remainder + delta;
        remainder = total % 120;
        return total / 120;
    }
}
