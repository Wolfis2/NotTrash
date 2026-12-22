using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AffixStars;

public static partial class AffixRules
{
    public readonly record struct Modifier(string Text, int Level);

    private static readonly HashSet<string> Gear = new(StringComparer.Ordinal)
    {
        "Body Armour", "Helmet", "Gloves", "Boots", "Belt", "Ring", "Amulet", "Shield", "Buckler"
    };

    [GeneratedRegex(@"^\+(\d+) to maximum Life$", RegexOptions.IgnoreCase)]
    private static partial Regex Life();

    [GeneratedRegex(@"^\+(\d+)% to (Fire|Cold|Lightning|Chaos) Resistance$", RegexOptions.IgnoreCase)]
    private static partial Regex Resistance();

    [GeneratedRegex(@"^\+(\d+)% to all Elemental Resistances$", RegexOptions.IgnoreCase)]
    private static partial Regex AllResistance();

    [GeneratedRegex(@"^\+(\d+) to Spirit$", RegexOptions.IgnoreCase)]
    private static partial Regex Spirit();

    [GeneratedRegex(@"^\+(\d+) to Level of all (Melee|Minion|Projectile|Spell|Trap) Skills$", RegexOptions.IgnoreCase)]
    private static partial Regex Skills();

    [GeneratedRegex(@"^(\d+)% increased Movement Speed$", RegexOptions.IgnoreCase)]
    private static partial Regex Movement();

    [GeneratedRegex(@"^(\d+)% increased Physical Damage$", RegexOptions.IgnoreCase)]
    private static partial Regex Physical();

    [GeneratedRegex(@"^Adds (\d+) to (\d+) Physical Damage$", RegexOptions.IgnoreCase)]
    private static partial Regex FlatPhysical();

    [GeneratedRegex(@"^(\d+)% increased Attack Speed$", RegexOptions.IgnoreCase)]
    private static partial Regex AttackSpeed();

    [GeneratedRegex(@"^Adds (\d+) to (\d+) Physical Damage to Attacks$", RegexOptions.IgnoreCase)]
    private static partial Regex FlatAttackPhysical();

    [GeneratedRegex(@"^(\d+)% increased Damage with Bow Skills$", RegexOptions.IgnoreCase)]
    private static partial Regex BowDamage();

    [GeneratedRegex(@"^Bow Attacks have \+(\d+)% Surpassing chance to fire an additional Projectile$", RegexOptions.IgnoreCase)]
    private static partial Regex ExtraProjectile();

    [GeneratedRegex(@"^\+(\d+)% of Armour also applies to Elemental Damage$", RegexOptions.IgnoreCase)]
    private static partial Regex ArmourElemental();

    [GeneratedRegex(@"\[([^\[\]|]+)(?:\|([^\[\]]+))?\]")]
    private static partial Regex StatLink();

    private static string Normalize(string text) =>
        StatLink().Replace(text, match => match.Groups[2].Success ? match.Groups[2].Value : match.Groups[1].Value).Trim();

    public static string Match(string itemClass, string text, int modLevel)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = Normalize(text);
        if (Gear.Contains(itemClass))
        {
            var life = Life().Match(text);
            var (lifeMin, lifeMax, lifeLevel) = itemClass switch
            {
                "Body Armour" => (225, 250, 80),
                "Helmet" or "Belt" => (160, 179, 65),
                "Gloves" or "Boots" or "Amulet" => (140, 159, 60),
                "Ring" => (120, 139, 54),
                "Shield" or "Buckler" => (180, 199, 70),
                _ => (0, 0, 0)
            };
            if (life.Success && Number(life) >= lifeMin && Number(life) <= lifeMax && modLevel == lifeLevel)
                return "T1 maximum life";

            var resist = Resistance().Match(text);
            if (resist.Success)
            {
                var chaos = resist.Groups[2].Value.Equals("Chaos", StringComparison.OrdinalIgnoreCase);
                if (chaos ? Number(resist) is >= 24 and <= 27 && modLevel == 81
                          : Number(resist) is >= 41 and <= 45 && modLevel == 82)
                    return $"T1 {resist.Groups[2].Value.ToLowerInvariant()} resistance";
            }

            var all = AllResistance().Match(text);
            if (all.Success && ((itemClass == "Amulet" && Number(all) is >= 17 and <= 18 && modLevel == 80) ||
                                (itemClass == "Ring" && Number(all) is >= 15 and <= 16 && modLevel == 68)))
                return "T1 all elemental resistances";

            var spirit = Spirit().Match(text);
            if (spirit.Success && ((itemClass == "Body Armour" && Number(spirit) is >= 57 and <= 61 && modLevel == 78) ||
                                   (itemClass == "Amulet" && Number(spirit) is >= 47 and <= 50 && modLevel == 54)))
                return "T1 spirit";

            var movement = Movement().Match(text);
            if (itemClass == "Boots" && movement.Success && Number(movement) == 35 && modLevel == 82)
                return "T1 movement speed";

            var elementalArmour = ArmourElemental().Match(text);
            if (elementalArmour.Success && ((itemClass == "Body Armour" && Number(elementalArmour) is >= 44 and <= 50 && modLevel == 81) ||
                                            (itemClass is "Helmet" or "Boots" && Number(elementalArmour) is >= 38 and <= 43 && modLevel == 66)))
                return "T1 armour applies to elemental damage";

            var skills = Skills().Match(text);
            if (itemClass == "Amulet" && skills.Success)
            {
                var kind = skills.Groups[2].Value.ToLowerInvariant();
                var value = Number(skills);
                if ((value == 3 && modLevel == 75) || (kind == "spell" && ((value == 1 && modLevel == 10) || (value == 2 && modLevel == 41))))
                    return $"+{value} {kind} skills" + (value == 3 ? " (T1)" : "");
            }
        }

        if (itemClass is "Two Hand Sword" or "Bow" or "Crossbow" or "Dagger")
        {
            var skills = Skills().Match(text);
            if (skills.Success && modLevel == 81)
            {
                var kind = skills.Groups[2].Value.ToLowerInvariant();
                if ((kind == "melee" && ((itemClass == "Two Hand Sword" && Number(skills) == 5) ||
                                         (itemClass == "Dagger" && Number(skills) == 4))) ||
                    (kind == "projectile" && ((itemClass == "Bow" && Number(skills) == 4) ||
                                              (itemClass == "Crossbow" && Number(skills) == 5))))
                    return $"T1 {kind} skills";
            }
            var physical = Physical().Match(text);
            if (physical.Success && Number(physical) is >= 170 and <= 179 && modLevel == 82)
                return "T1 increased physical damage";
            var flat = FlatPhysical().Match(text);
            bool largeWeapon = itemClass is "Two Hand Sword" or "Crossbow";
            if (flat.Success && modLevel == 75 &&
                (largeWeapon ? Number(flat) is >= 34 and <= 51 && int.Parse(flat.Groups[2].Value) is >= 58 and <= 86
                             : Number(flat) is >= 26 and <= 39 && int.Parse(flat.Groups[2].Value) is >= 44 and <= 66))
                return "T1 added physical damage";
            var speed = AttackSpeed().Match(text);
            if (speed.Success && ((itemClass is "Two Hand Sword" or "Dagger" && Number(speed) is >= 26 and <= 28 && modLevel == 77) ||
                                  (itemClass is "Bow" or "Crossbow" && Number(speed) is >= 17 and <= 19 && modLevel == 37)))
                return "T1 attack speed";
        }
        if (itemClass is "Quiver" or "Gloves" or "Ring")
        {
            var flat = FlatAttackPhysical().Match(text);
            if (flat.Success && Number(flat) is >= 12 and <= 19 && int.Parse(flat.Groups[2].Value) is >= 22 and <= 32 && modLevel == 75)
                return "T1 added physical damage to attacks";
            var speed = AttackSpeed().Match(text);
            if (itemClass is "Quiver" or "Gloves" && speed.Success && Number(speed) is >= 14 and <= 16 && modLevel == 60)
                return "T1 attack speed";
        }
        if (itemClass == "Quiver")
        {
            var skills = Skills().Match(text);
            if (skills.Success && skills.Groups[2].Value.Equals("Projectile", StringComparison.OrdinalIgnoreCase) && Number(skills) == 1 && modLevel == 5)
                return "T1 projectile skills";
            var damage = BowDamage().Match(text);
            if (damage.Success && Number(damage) is >= 41 and <= 45 && modLevel == 81)
                return "T1 bow damage";
        }
        if (itemClass is "Bow" or "Quiver")
        {
            var extra = ExtraProjectile().Match(text);
            if (extra.Success && ((itemClass == "Bow" && Number(extra) is >= 175 and <= 200 && modLevel == 82) ||
                                  (itemClass == "Quiver" && Number(extra) is >= 41 and <= 60 && modLevel == 80)))
                return "T1 additional projectile chance";
        }
        if (itemClass == "Crossbow" && modLevel == 81 &&
            text.Equals("Grenade Skills have +3 Cooldown Uses", StringComparison.OrdinalIgnoreCase))
            return "T1 grenade cooldown uses";
        return null;
    }

    public static int Score(string itemClass, bool isMagic, IEnumerable<Modifier> mods)
    {
        var useful = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var premium = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool magicAnchor = false;
        bool topAmuletSkills = false;
        bool topSpirit = false;
        foreach (var mod in mods)
        {
            if (string.IsNullOrWhiteSpace(mod.Text)) continue;
            string text = Normalize(mod.Text);
            string match = Match(itemClass, text, mod.Level);
            string key = SupportKey(itemClass, text);
            if (itemClass == "Amulet" && match != null && Skills().IsMatch(text))
                key = "amulet skills";
            if (key == null && match != null) key = match;
            if (key == null) continue;

            useful.Add(key);
            if (match == null) continue;
            premium.Add(key);
            if (key is "life" or "movement" || (itemClass == "Amulet" && match.Contains("skills", StringComparison.OrdinalIgnoreCase)))
                magicAnchor = true;
            if (itemClass == "Amulet" && match.EndsWith("skills (T1)", StringComparison.OrdinalIgnoreCase))
                topAmuletSkills = true;
            if (match == "T1 spirit") topSpirit = true;
        }

        if (premium.Count == 0) return 0;
        if (isMagic)
            return magicAnchor || useful.Count >= 2 ? Math.Min(premium.Count, 2) : 0;
        if (topAmuletSkills && topSpirit && useful.Count == 2) return 1;
        if (useful.Count < 3 || (itemClass == "Boots" && !useful.Contains("movement")))
            return 0;
        if (itemClass == "Boots" && useful.Count < 4) return 1;
        return Math.Min(premium.Count, 3);
    }

    private static string SupportKey(string itemClass, string text)
    {
        if (!Gear.Contains(itemClass)) return null;
        var life = Life().Match(text);
        int lifeMin = itemClass switch
        {
            "Body Armour" => 160,
            "Helmet" or "Belt" => 120,
            "Gloves" or "Boots" or "Amulet" => 100,
            "Ring" => 80,
            "Shield" or "Buckler" => 130,
            _ => int.MaxValue
        };
        if (life.Success && Number(life) >= lifeMin) return "life";

        var resist = Resistance().Match(text);
        if (resist.Success && Number(resist) >= (resist.Groups[2].Value.Equals("Chaos", StringComparison.OrdinalIgnoreCase) ? 16 : 31))
            return $"{resist.Groups[2].Value} resistance";
        var all = AllResistance().Match(text);
        if (itemClass is "Amulet" or "Ring" && all.Success && Number(all) >= 12)
            return "all elemental resistances";
        var movement = Movement().Match(text);
        if (itemClass == "Boots" && movement.Success && Number(movement) >= 30)
            return "movement";
        return null;
    }

    private static int Number(Match match) => int.Parse(match.Groups[1].Value);
}
