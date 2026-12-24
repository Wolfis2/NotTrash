using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AffixStars;

public static partial class AffixRules
{
    public readonly record struct SocketedJewel(int TreeIndex, string BaseName, IReadOnlyList<Modifier> Mods);

    public static bool IsRegularJewelBase(string baseName) =>
        baseName is "Ruby" or "Emerald" or "Sapphire" or "Diamond";

    public static int SelectJewelIndex(int count, int cycle)
    {
        if (count <= 0) return -1;
        int index = cycle % count;
        return index < 0 ? index + count : index;
    }

    public static IReadOnlyList<InsightLine> JewelSwapSection(SocketedJewel equipped, IReadOnlyList<Modifier> candidate)
    {
        var result = SwapSection($"Passive jewel ({equipped.BaseName}, index {equipped.TreeIndex})",
            "PassiveJewels1", equipped.Mods, candidate, [], null, null, [], showResistances: false).ToList();
        result.Add(new("Item modifiers only; socket, passive and build interactions are not evaluated.", InsightTone.Warning));
        return result;
    }

    [Flags]
    private enum JewelBuild
    {
        Sword = 1, Mace = 2, Dagger = 4, Quarterstaff = 8, Spear = 16,
        Bow = 32, Crossbow = 64, Spell = 128, Minion = 256,
        Melee = Sword | Mace | Dagger | Quarterstaff | Spear,
        Projectile = Spear | Bow | Crossbow,
        Attack = Melee | Projectile,
        Player = Attack | Spell,
        All = Player | Minion
    }

    [Flags]
    private enum JewelDamage
    {
        Physical = 1, Fire = 2, Cold = 4, Lightning = 8, Chaos = 16,
        Elemental = Fire | Cold | Lightning,
        All = Physical | Elemental | Chaos
    }

    private readonly record struct JewelRoll(string Key, string Reason, JewelBuild Builds, JewelDamage Damage, bool Anchor);

    [GeneratedRegex(@"^(\d+)% increased (.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex JewelIncreased();

    [GeneratedRegex(@"^Minions (?:deal|have) (\d+)% increased (Damage|Attack and Cast Speed|Critical Damage Bonus)$", RegexOptions.IgnoreCase)]
    private static partial Regex JewelMinion();

    [GeneratedRegex(@"^Damage Penetrates (\d+)% (Fire|Cold|Lightning) Resistance$", RegexOptions.IgnoreCase)]
    private static partial Regex JewelPenetration();

    [GeneratedRegex(@"^\+1% to Maximum (Fire|Cold|Lightning) Resistance$", RegexOptions.IgnoreCase)]
    private static partial Regex JewelMaximumResistance();

    [GeneratedRegex(@"^\+(\d+)% to (Fire|Cold|Lightning|Chaos) Resistance$", RegexOptions.IgnoreCase)]
    private static partial Regex JewelResistance();

    [GeneratedRegex(@"^(\d+)% increased Effect of (Notable|Small) Passive Skills in Radius$", RegexOptions.IgnoreCase)]
    private static partial Regex JewelRadiusEffect();

    private static Evaluation EvaluateJewel(bool timeLost, bool isMagic, IEnumerable<Modifier> mods, Profile profile)
    {
        if (timeLost) return EvaluateTimeLostJewel(mods, profile);

        var rolls = new Dictionary<string, JewelRoll>(StringComparer.OrdinalIgnoreCase);
        foreach (var mod in mods)
        {
            if (string.IsNullOrWhiteSpace(mod.Text)) continue;
            string text = Normalize(mod.Text);
            var roll = MatchJewelRoll(text);
            if (roll.HasValue) rolls.TryAdd(roll.Value.Key, roll.Value);
        }

        var qualifyingRolls = rolls.Values.Where(r =>
            r.Key is not "amount of life leeched" and not "life regeneration rate").ToArray();
        bool ignoredSituationalRoll = qualifyingRolls.Length != rolls.Count;
        JewelRoll[] best = [];
        foreach (JewelBuild build in new[] { JewelBuild.Sword, JewelBuild.Mace, JewelBuild.Dagger, JewelBuild.Quarterstaff,
                     JewelBuild.Spear, JewelBuild.Bow, JewelBuild.Crossbow, JewelBuild.Spell, JewelBuild.Minion })
        foreach (JewelDamage damage in new[] { JewelDamage.Physical, JewelDamage.Fire, JewelDamage.Cold, JewelDamage.Lightning, JewelDamage.Chaos })
        {
            var compatible = qualifyingRolls.Where(r => (r.Builds & build) != 0 && (r.Damage & damage) != 0).ToArray();
            if (compatible.Any(r => r.Anchor) && compatible.Length > best.Length)
                best = compatible;
        }

        int minimum = profile == Profile.UberEndgame ? 3 : 2;
        if (best.Length < minimum)
        {
            string why = qualifyingRolls.Length == 0 ? "No qualifying jewel modifiers were recognized." :
                !qualifyingRolls.Any(roll => roll.Anchor) ? "No supported anchor modifier was recognized for this jewel." :
                $"Only {best.Length} compatible supported jewel modifier(s) including an anchor; this profile needs {minimum}.";
            if (ignoredSituationalRoll)
                why += " Life leech amount and life regeneration rate do not count towards jewel stars.";
            return new Evaluation(0, [], why);
        }
        int stars = isMagic ? 1 : Math.Min(3, best.Length - 1);
        var reasons = new List<string> { "Compatible jewel modifiers for the same build; not a price or sale guarantee." };
        reasons.AddRange(best.Select(r => r.Reason));
        if (best.Any(r => r.Key == "minion damage"))
            reasons.Add("Builds: minions, including Minion Army.");
        else if (best.Any(r => r.Key == "damage with swords"))
            reasons.Add("Builds: sword attacks, including Eviscerate.");
        else if (best.Any(r => r.Key == "damage with bows"))
            reasons.Add("Builds: bow attacks, including Deadeye.");
        else if (best.Any(r => r.Key == "spell damage" || r.Key == "cast speed"))
            reasons.Add("Builds: spellcasters; check damage types and skill tags.");
        return new Evaluation(stars, reasons);
    }

    private static JewelRoll? MatchJewelRoll(string text)
    {
        if (text.Equals("Gain 1 Rage on Melee Hit", StringComparison.OrdinalIgnoreCase))
            return new("rage", text, JewelBuild.Melee, JewelDamage.All, false);

        var maximumResistance = JewelMaximumResistance().Match(text);
        if (maximumResistance.Success)
            return new("maximum " + maximumResistance.Groups[1].Value.ToLowerInvariant() + " resistance",
                text, JewelBuild.All, JewelDamage.All, false);

        var resistance = JewelResistance().Match(text);
        if (resistance.Success)
        {
            string element = resistance.Groups[2].Value.ToLowerInvariant();
            int amount = Number(resistance);
            if (element == "chaos" ? amount is >= 3 and <= 7 : amount is >= 5 and <= 10)
                return new(element + " resistance", text, JewelBuild.All, JewelDamage.All, false);
        }

        var penetration = JewelPenetration().Match(text);
        if (penetration.Success && Number(penetration) is >= 6 and <= 9)
        {
            var element = penetration.Groups[2].Value.ToLowerInvariant();
            var kind = element switch { "fire" => JewelDamage.Fire, "cold" => JewelDamage.Cold, _ => JewelDamage.Lightning };
            return new(element + " penetration", text, JewelBuild.Player, kind, true);
        }

        var minion = JewelMinion().Match(text);
        if (minion.Success)
        {
            int value = Number(minion);
            string stat = minion.Groups[2].Value.ToLowerInvariant();
            int minimum = stat == "damage" ? 8 : stat == "attack and cast speed" ? 2 : 16;
            int maximum = stat == "damage" ? 12 : stat == "attack and cast speed" ? 4 : 24;
            if (value >= minimum && value <= maximum)
                return new("minion " + stat, text, JewelBuild.Minion, JewelDamage.All, stat == "damage");
            return null;
        }

        var increased = JewelIncreased().Match(text);
        if (!increased.Success) return null;
        int n = Number(increased);
        string name = increased.Groups[2].Value.ToLowerInvariant();
        JewelBuild builds = JewelBuild.Player;
        JewelDamage damage = JewelDamage.All;
        bool anchor = true;
        int min = 8, max = 12;
        switch (name)
        {
            case "global physical damage": damage = JewelDamage.Physical; break;
            case "fire damage": damage = JewelDamage.Fire; break;
            case "cold damage": damage = JewelDamage.Cold; break;
            case "lightning damage": damage = JewelDamage.Lightning; break;
            case "chaos damage": damage = JewelDamage.Chaos; break;
            case "elemental damage": damage = JewelDamage.Elemental; break;
            case "magnitude of bleeding you inflict": builds = JewelBuild.Attack; damage = JewelDamage.Physical; break;
            case "magnitude of poison you inflict": builds = JewelBuild.Attack; damage = JewelDamage.Chaos; break;
            case "attack damage": builds = JewelBuild.Attack; break;
            case "melee damage": builds = JewelBuild.Melee; break;
            case "projectile damage": builds = JewelBuild.Projectile | JewelBuild.Spell; break;
            case "spell damage": builds = JewelBuild.Spell; break;
            case "damage with swords": builds = JewelBuild.Sword; min = 9; break;
            case "damage with maces": builds = JewelBuild.Mace; min = 9; break;
            case "damage with daggers": builds = JewelBuild.Dagger; min = 9; break;
            case "damage with quarterstaves": builds = JewelBuild.Quarterstaff; min = 9; break;
            case "damage with spears": builds = JewelBuild.Spear; min = 9; break;
            case "damage with bows": builds = JewelBuild.Bow; min = 9; break;
            case "damage with crossbows": builds = JewelBuild.Crossbow; min = 9; break;
            case "attack speed": builds = JewelBuild.Attack; min = 2; max = 4; anchor = false; break;
            case "cast speed": builds = JewelBuild.Spell; min = 2; max = 4; anchor = false; break;
            case "critical damage bonus": min = 12; max = 18; anchor = false; break;
            case "maximum energy shield": min = 12; max = 18; anchor = false; break;
            case "amount of life leeched":
                builds = JewelBuild.Attack; min = 8; max = 12; anchor = false; break;
            case "life regeneration rate":
                builds = JewelBuild.Player; min = 6; max = 9; anchor = false; break;
            default: return null;
        }
        return n >= min && n <= max ? new JewelRoll(name, text, builds, damage, anchor) : null;
    }

    private static Evaluation EvaluateTimeLostJewel(IEnumerable<Modifier> mods, Profile profile)
    {
        var reasons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var mod in mods)
        {
            if (string.IsNullOrWhiteSpace(mod.Text)) continue;
            foreach (string rawLine in Normalize(mod.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();
                if (line.Equals("Upgrades Radius to Medium", StringComparison.OrdinalIgnoreCase) ||
                    line.Equals("Upgrades Radius to Large", StringComparison.OrdinalIgnoreCase))
                    reasons.TryAdd("radius", line);
                var effect = JewelRadiusEffect().Match(line);
                if (effect.Success && Number(effect) is >= 16 and <= 24)
                    reasons.TryAdd(effect.Groups[2].Value, line);
            }
        }
        int minimum = profile == Profile.UberEndgame ? 3 : 2;
        if (!reasons.ContainsKey("radius") || reasons.Count < minimum)
            return new Evaluation(0, [], !reasons.ContainsKey("radius")
                ? "No supported radius upgrade was recognized; the Time-Lost rule needs one."
                : $"The Time-Lost rule needs {minimum - 1} supported passive-effect modifier(s) with the radius upgrade.");
        var explanation = new List<string> { "Time-Lost radius and passive effects: value depends on the socket and allocated passives." };
        explanation.AddRange(reasons.Values);
        return new Evaluation(Math.Min(2, reasons.Count - 1), explanation);
    }
}
