using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AffixStars;

public static partial class AffixRules
{
    public readonly record struct ResistanceReading(string Name, int? Current, int? Maximum, int? Uncapped = null);
    public readonly record struct Attributes(int Strength, int Dexterity, int Intelligence);
    public readonly record struct GearRequirement(string Slot, string Label, Attributes Required);
    public readonly record struct SkillBarKinds(bool Spell, bool Attack);
    public enum InsightTone { Normal, Heading, Gain, Loss, Warning, Note, Fire, Cold, Lightning, Chaos }
    public readonly record struct InsightLine(string Text, InsightTone Tone = InsightTone.Normal, bool SameLine = false);
    public readonly record struct ResistanceProjection(string Name, int? Effective, int? Uncapped);
    public enum CraftAffix { Prefix, Suffix }

    [GeneratedRegex(@"^(\d+)% increased bonuses gained from (left|right) Equipped Ring$", RegexOptions.IgnoreCase)]
    private static partial Regex RingBonus();

    [GeneratedRegex(@"^Gain (\d+)% of Damage as Extra Chaos Damage$", RegexOptions.IgnoreCase)]
    private static partial Regex ExtraChaos();

    [GeneratedRegex(@"^Gain (\d+)% of maximum Life as Extra maximum Energy Shield$", RegexOptions.IgnoreCase)]
    private static partial Regex LifeAsShield();

    [GeneratedRegex(@"^\+([1-3]) to Level of all ([A-Za-z][A-Za-z'\u2019 -]+) Skills$", RegexOptions.IgnoreCase)]
    private static partial Regex PrismSkill();

    [GeneratedRegex(@"^([+-]\d+) to (all Attributes|Strength|Dexterity|Intelligence)(?: and (Strength|Dexterity|Intelligence))?$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapAttribute();

    [GeneratedRegex(@"^([+-]\d+)% to (all Elemental Resistances|(Fire|Cold|Lightning|Chaos) Resistance|(Fire|Cold|Lightning) and (Fire|Cold|Lightning) Resistances)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapResistance();

    [GeneratedRegex(@"^(\d+)% (increased|reduced) (Spell Damage|Physical Damage|Fire Damage|Cold Damage|Lightning Damage|Chaos Damage|Elemental Damage|Damage with Bow Skills|Attack Speed|Cast Speed|Accuracy Rating|Critical Hit Chance|Critical Damage Bonus|maximum Life|maximum Mana|Mana Regeneration Rate|Life Regeneration Rate|Rarity of Items found)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapIncreased();

    [GeneratedRegex(@"^([+-]\d+) to Accuracy Rating$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapAccuracy();

    [GeneratedRegex(@"^(\d+)% (increased|reduced) Movement Speed$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapMovement();

    [GeneratedRegex(@"^Minions have (\d+)% (increased|reduced) (Attack and Cast Speed|Attack Speed|Cast Speed|Damage)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapMinionIncreased();

    [GeneratedRegex(@"^Adds (\d+) to (\d+) (Physical|Fire|Cold|Lightning|Chaos) Damage to Attacks$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapAttackDamage();

    [GeneratedRegex(@"^([+-]\d+) to (Armour|Evasion Rating|maximum Energy Shield|Stun Threshold)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapDefence();

    [GeneratedRegex(@"^(\d+)% (increased|reduced) (Armour|Evasion(?: Rating)?|Energy Shield|Armour and Evasion|Armour and Energy Shield|Evasion and Energy Shield|Armour, Evasion and Energy Shield)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapDefencePercent();

    public static Evaluation EvaluateUnique(string name, string itemClass, IEnumerable<Modifier> mods)
    {
        var lines = mods.Where(m => !string.IsNullOrWhiteSpace(m.Text))
            .SelectMany(m => Normalize(m.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries))
            .Select(x => x.Trim()).ToArray();
        name = name?.Replace('\u2019', '\'') ?? "";
        var reasons = new List<string>();
        if (name.Equals("Ingenuity", StringComparison.OrdinalIgnoreCase) && itemClass == "Belt")
        {
            var bonuses = lines.Select(x => RingBonus().Match(x)).Where(x => x.Success)
                .GroupBy(x => x.Groups[2].Value, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => Number(g.First()), StringComparer.OrdinalIgnoreCase);
            if (bonuses.TryGetValue("left", out int left) && bonuses.TryGetValue("right", out int right) &&
                left is >= 28 and <= 30 && right is >= 28 and <= 30)
            {
                reasons.Add($"High ring bonuses: left {left}%, right {right}% (20-30% each).");
                reasons.Add("Can suit many builds with strong rings; compare both rolls when price-checking.");
            }
        }
        else if (name.Equals("Ming's Heart", StringComparison.OrdinalIgnoreCase) && itemClass == "Ring")
        {
            var chaos = lines.Select(x => ExtraChaos().Match(x)).FirstOrDefault(x => x.Success);
            if (chaos != null && Number(chaos) is >= 38 and <= 40)
            {
                reasons.Add($"High extra chaos damage: {Number(chaos)}% (30-40%).");
                reasons.Add("For builds using extra chaos damage; it also reduces life and defences.");
            }
        }
        else if (name.Equals("Ghostwrithe", StringComparison.OrdinalIgnoreCase) && itemClass == "Body Armour")
        {
            var resistance = lines.Select(x => Resistance().Match(x))
                .FirstOrDefault(x => x.Success && x.Groups[2].Value.Equals("Chaos", StringComparison.OrdinalIgnoreCase));
            if (resistance != null && Number(resistance) is >= 36 and <= 37)
            {
                reasons.Add($"High chaos resistance: {Number(resistance)}% (29-37%).");
                reasons.Add("Can suit energy-shield builds; converts part of maximum life to energy shield.");
            }
        }
        else if (name.Equals("Atziri's Disdain", StringComparison.OrdinalIgnoreCase) && itemClass == "Helmet")
        {
            var shield = lines.Select(x => LifeAsShield().Match(x)).FirstOrDefault(x => x.Success);
            if (shield != null && Number(shield) is >= 14 and <= 15)
            {
                reasons.Add($"High life as extra energy shield: {Number(shield)}% (10-15%).");
                reasons.Add("Build-defining for some Lich energy-shield builds; damage can bypass energy shield.");
            }
        }
        else if (name.Equals("Prism of Belief", StringComparison.OrdinalIgnoreCase) && itemClass == "Jewel")
        {
            var skill = lines.Select(x => PrismSkill().Match(x)).FirstOrDefault(x => x.Success && Number(x) == 3);
            if (skill != null)
            {
                reasons.Add($"+3 to {skill.Groups[2].Value} skills (maximum roll).");
                reasons.Add("Build-specific jewel: price-check this exact skill and roll; demand varies.");
            }
        }
        else
        {
            string note = (itemClass, name.ToLowerInvariant()) switch
            {
                ("Belt", "mageblood") => "Price-check the legacies, duplicates, charm slots and corruption.",
                ("Belt", "headhunter") => "Price-check charm slots and corruption; special modifiers can matter.",
                ("Body Armour", "temporalis") => "Price-check cooldown, other rolls and corruption.",
                ("Body Armour", "pragmatism") => "Price-check armour, resistances and corruption.",
                ("Ring", "kalandra's touch") => "Reflects the other ring; its effect depends on that ring.",
                ("Jewel", "voices") => "Price-check the number of Sinister Jewel sockets; variants differ.",
                ("Jewel", "pale sovereign's demand") => "Price-check the exact affinities, especially any Greater Affinity.",
                ("Jewel", "against the darkness") => "Price-check both passive modifiers, radius and legacy version.",
                ("Jewel", "grand spectrum") => "Price-check the exact jewel base and corruption; variants differ.",
                ("Body Armour", "morior invictus") => "Price-check the base, socket count and modifiers; variants differ.",
                ("Body Armour", "the fallen formation") => "Price-check the base, rolls and corruption.",
                ("Body Armour", "tabula rasa") => "Price-check the version and corruption.",
                ("Helmet", "the vertex") => "Price-check the base, defence rolls and corruption.",
                ("Gloves", "sine aequo") => "Price-check the base, defence and damage rolls, and corruption.",
                ("Gloves", "the master's reach") => "Price-check the rolls, version and corruption.",
                ("Belt", "the gnashing sash") => "Price-check charm slots, flask modifiers and legacy version.",
                ("Dagger", "belmund's bane") => "Price-check physical damage, critical chance and corruption.",
                ("Wand", "runeseeker's call") => "Price-check the version, socketed runes and corruption.",
                ("Two Hand Sword", "makoto") => "Price-check physical damage, attack speed and corruption; check its drawbacks before use.",
                _ => null
            };
            if (note != null)
            {
                reasons.Add("Notable unique in the 1.0 league snapshot; flagged regardless of roll.");
                reasons.Add(note);
            }
        }
        if (reasons.Count == 0) return new Evaluation(0, []);
        reasons.Add("A star is not a price: check the current league, rolls and corruption.");
        return new Evaluation(1, reasons);
    }

    private static Dictionary<string, int> SwapTotals(IEnumerable<Modifier> mods) => SwapTotals(mods, out _);

    private static Dictionary<string, int> SwapTotals(IEnumerable<Modifier> mods, out IReadOnlyList<string> unrecognized)
    {
        var totals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var unknown = new List<string>();
        void Add(string name, int value) => totals[name] = totals.GetValueOrDefault(name) + value;
        var source = mods.ToArray();
        foreach (var mod in source)
            if (string.IsNullOrWhiteSpace(mod.Text)) unknown.Add("(unreadable modifier)");
        foreach (var entry in source.Where(m => !string.IsNullOrWhiteSpace(m.Text))
                     .SelectMany(m => Normalize(m.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                         .Select(text => (Line: text.Trim(), m.WeaponLocal))))
        {
            string line = entry.Line;
            var localIncreased = SwapIncreased().Match(line);
            if (entry.WeaponLocal &&
                ((localIncreased.Success && new[] { "Physical Damage", "Attack Speed", "Critical Hit Chance" }
                    .Contains(localIncreased.Groups[3].Value, StringComparer.OrdinalIgnoreCase)) ||
                 SwapAccuracy().IsMatch(line)))
            {
                unknown.Add($"{line} (local weapon mod)");
                continue;
            }
            var attribute = SwapAttribute().Match(line);
            if (attribute.Success)
            {
                int value = int.Parse(attribute.Groups[1].Value);
                if (attribute.Groups[2].Value.Equals("all Attributes", StringComparison.OrdinalIgnoreCase))
                {
                    Add("Strength", value); Add("Dexterity", value); Add("Intelligence", value);
                }
                else
                {
                    Add(attribute.Groups[2].Value, value);
                    if (attribute.Groups[3].Success) Add(attribute.Groups[3].Value, value);
                }
                continue;
            }
            var life = Life().Match(line);
            var mana = Mana().Match(line);
            var spirit = Spirit().Match(line);
            var movement = SwapMovement().Match(line);
            var skills = Skills().Match(line);
            var attackSkills = AttackSkills().Match(line);
            if (life.Success) { Add("maximum Life", Number(life)); continue; }
            if (mana.Success) { Add("maximum Mana", Number(mana)); continue; }
            if (spirit.Success) { Add("Spirit", Number(spirit)); continue; }
            if (movement.Success)
            {
                Add("Movement Speed", Number(movement) * (movement.Groups[2].Value.Equals("reduced", StringComparison.OrdinalIgnoreCase) ? -1 : 1));
                continue;
            }
            if (skills.Success) { Add($"{skills.Groups[2].Value} Skills", Number(skills)); continue; }
            if (attackSkills.Success) { Add("Attack Skills", Number(attackSkills)); continue; }
            var increased = SwapIncreased().Match(line);
            if (increased.Success)
            {
                int amount = Number(increased) * (increased.Groups[2].Value.Equals("reduced", StringComparison.OrdinalIgnoreCase) ? -1 : 1);
                Add($"inc. {increased.Groups[3].Value}", amount);
                continue;
            }
            var accuracy = SwapAccuracy().Match(line);
            if (accuracy.Success) { Add("Accuracy Rating", Number(accuracy)); continue; }
            var defence = SwapDefence().Match(line);
            if (defence.Success)
            {
                string kind = defence.Groups[2].Value;
                if (kind.Equals("maximum Energy Shield", StringComparison.OrdinalIgnoreCase)) kind = "Energy Shield";
                Add($"{kind} (item mod)", int.Parse(defence.Groups[1].Value));
                continue;
            }
            var defencePercent = SwapDefencePercent().Match(line);
            if (defencePercent.Success)
            {
                int amount = Number(defencePercent) * (defencePercent.Groups[2].Value.Equals("reduced", StringComparison.OrdinalIgnoreCase) ? -1 : 1);
                string kind = defencePercent.Groups[3].Value;
                if (kind.Contains("Armour", StringComparison.OrdinalIgnoreCase)) Add("inc. Armour (item mod)", amount);
                if (kind.Contains("Evasion", StringComparison.OrdinalIgnoreCase)) Add("inc. Evasion (item mod)", amount);
                if (kind.Contains("Energy Shield", StringComparison.OrdinalIgnoreCase)) Add("inc. Energy Shield (item mod)", amount);
                continue;
            }
            var minion = SwapMinionIncreased().Match(line);
            if (minion.Success)
            {
                int amount = Number(minion) * (minion.Groups[2].Value.Equals("reduced", StringComparison.OrdinalIgnoreCase) ? -1 : 1);
                string kind = minion.Groups[3].Value;
                if (kind.Equals("Attack and Cast Speed", StringComparison.OrdinalIgnoreCase))
                {
                    Add("inc. Minion Attack Speed", amount);
                    Add("inc. Minion Cast Speed", amount);
                }
                else Add($"inc. Minion {kind}", amount);
                continue;
            }
            var attackDamage = SwapAttackDamage().Match(line);
            if (attackDamage.Success)
            {
                int minimum = Number(attackDamage);
                int maximum = int.Parse(attackDamage.Groups[2].Value);
                if (minimum > maximum) { unknown.Add(line); continue; }
                string kind = attackDamage.Groups[3].Value;
                Add($"{kind} Attack Min", minimum);
                Add($"{kind} Attack Max", maximum);
                continue;
            }
            var resistance = SwapResistance().Match(line);
            if (!resistance.Success) { unknown.Add(line); continue; }
            int resistanceAmount = int.Parse(resistance.Groups[1].Value);
            if (resistance.Groups[2].Value.Equals("all Elemental Resistances", StringComparison.OrdinalIgnoreCase))
            {
                Add("Fire", resistanceAmount); Add("Cold", resistanceAmount); Add("Lightning", resistanceAmount);
            }
            else if (resistance.Groups[3].Success)
                Add(resistance.Groups[3].Value, resistanceAmount);
            else
            {
                Add(resistance.Groups[4].Value, resistanceAmount);
                Add(resistance.Groups[5].Value, resistanceAmount);
            }
        }
        unrecognized = unknown;
        return totals;
    }

    public static IReadOnlyList<string> SwapChanges(IEnumerable<Modifier> equipped,
        IEnumerable<Modifier> candidate, bool gains)
    {
        var oldTotals = SwapTotals(equipped);
        var newTotals = SwapTotals(candidate);
        var differences = new[] { "maximum Life", "maximum Mana", "Spirit", "Movement Speed",
                "Fire", "Cold", "Lightning", "Chaos", "Strength", "Dexterity", "Intelligence",
                "Melee Skills", "Minion Skills", "Projectile Skills", "Spell Skills", "Trap Skills", "Attack Skills",
                "Accuracy Rating", "inc. maximum Life", "inc. maximum Mana", "inc. Spell Damage",
                "inc. Physical Damage", "inc. Fire Damage", "inc. Cold Damage", "inc. Lightning Damage",
                "inc. Chaos Damage", "inc. Elemental Damage", "inc. Damage with Bow Skills", "inc. Attack Speed", "inc. Cast Speed",
                "inc. Accuracy Rating", "inc. Critical Hit Chance", "inc. Critical Damage Bonus",
                "inc. Mana Regeneration Rate", "inc. Life Regeneration Rate", "inc. Rarity of Items found",
                "inc. Minion Damage", "inc. Minion Attack Speed", "inc. Minion Cast Speed",
                "Armour (item mod)", "Evasion Rating (item mod)", "Energy Shield (item mod)", "Stun Threshold (item mod)",
                "inc. Armour (item mod)", "inc. Evasion (item mod)", "inc. Energy Shield (item mod)" }
            .Select(name => (Name: name, Difference: newTotals.GetValueOrDefault(name) - oldTotals.GetValueOrDefault(name)))
            .Where(x => gains ? x.Difference > 0 : x.Difference < 0)
            .Select(x => $"{(x.Difference > 0 ? "+" : "")}{x.Difference}" +
                $"{(x.Name is "Fire" or "Cold" or "Lightning" or "Chaos" or "Movement Speed" || x.Name.StartsWith("inc. ", StringComparison.Ordinal) ? "%" : "")} {x.Name}")
            .ToList();
        foreach (string kind in new[] { "Physical", "Fire", "Cold", "Lightning", "Chaos" })
        {
            int minimum = newTotals.GetValueOrDefault($"{kind} Attack Min") - oldTotals.GetValueOrDefault($"{kind} Attack Min");
            int maximum = newTotals.GetValueOrDefault($"{kind} Attack Max") - oldTotals.GetValueOrDefault($"{kind} Attack Max");
            var parts = new List<string>();
            if (gains ? minimum > 0 : minimum < 0) parts.Add($"{minimum:+#;-#} min");
            if (gains ? maximum > 0 : maximum < 0) parts.Add($"{maximum:+#;-#} max");
            if (parts.Count > 0) differences.Add($"{string.Join(" / ", parts)} {kind} attack damage");
        }
        return differences;
    }

    public static IReadOnlyList<string> LevelRequirementWarnings(int? current, int? required) =>
        current is > 0 and <= 100 && required is > 0 and <= 100 && required > current
            ? [$"New item requires level {required}; your character is level {current}."]
            : [];

    public static string RingComparisonUnavailable(bool? candidateReflects, bool? leftReflects, bool? rightReflects)
    {
        if (candidateReflects == true || leftReflects == true || rightReflects == true)
            return "Comparison unavailable: the reflected ring's stats are not modeled. Check your character sheet.";
        if (!candidateReflects.HasValue || !leftReflects.HasValue || !rightReflects.HasValue)
            return "Ring comparison unavailable: a ring's identity or slot is unreadable.";
        return null;
    }

    public static string IngenuityComparisonUnavailable(string itemClass, bool? candidateIngenuity, bool? wornIngenuity)
    {
        if (itemClass is not ("Ring" or "Belt")) return null;
        if (wornIngenuity == true || (itemClass == "Belt" && candidateIngenuity == true))
            return "Comparison unavailable: Ingenuity changes equipped ring bonuses, which are not modeled.";
        if (!wornIngenuity.HasValue || (itemClass == "Belt" && !candidateIngenuity.HasValue))
            return "Comparison unavailable: a belt's identity or slot is unreadable.";
        return null;
    }

    public static IReadOnlyList<string> CraftAffixOverview(bool magic, IEnumerable<CraftAffix?> affixes)
    {
        var sides = affixes?.ToArray();
        int limit = magic ? 1 : 3;
        if (sides == null || sides.Length == 0 || sides.Any(x => !x.HasValue) ||
            sides.Count(x => x == CraftAffix.Prefix) > limit || sides.Count(x => x == CraftAffix.Suffix) > limit)
            return ["Crafting: affix count unavailable; check the in-game advanced description."];
        int prefixes = sides.Count(x => x == CraftAffix.Prefix);
        int suffixes = sides.Count(x => x == CraftAffix.Suffix);
        return [$"Crafting: {prefixes} recognized prefix(es), {suffixes} suffix(es). Verify hidden or special affixes in game before spending."];
    }

    public static IReadOnlyList<string> SpiritSwapWarnings(string slot, int? unreserved,
        IEnumerable<Modifier> equipped, IEnumerable<Modifier> candidate)
    {
        int loss = SwapTotals(equipped).GetValueOrDefault("Spirit") - SwapTotals(candidate).GetValueOrDefault("Spirit");
        if (loss <= 0) return [];
        if (unreserved is not (>= 0 and < 10000))
            return [$"{slot}: unreserved Spirit unavailable; check whether losing {loss} Spirit affects reserved skills."];
        return loss > unreserved
            ? [$"{slot}: losing {loss} Spirit exceeds {unreserved} currently unreserved; reserved skills may be affected."]
            : [];
    }

    public static IReadOnlyList<string> SkillBarHints(IEnumerable<Modifier> mods, SkillBarKinds? skills)
    {
        if (!skills.HasValue) return [];
        var totals = SwapTotals(mods);
        var matches = new List<string>();
        if (skills.Value.Spell && totals.GetValueOrDefault("Spell Skills") > 0) matches.Add("spell");
        if (skills.Value.Attack && totals.GetValueOrDefault("Attack Skills") > 0) matches.Add("attack");
        return matches.Count == 0 ? [] :
            [$"Skill bar includes {string.Join(" and ", matches)} skills; check whether this bonus helps your main skill."];
    }

    public static IReadOnlyList<string> SkillBarGainHints(IEnumerable<Modifier> equipped,
        IEnumerable<Modifier> candidate, SkillBarKinds? skills)
    {
        if (!skills.HasValue) return [];
        var oldTotals = SwapTotals(equipped);
        var newTotals = SwapTotals(candidate);
        var matches = new List<string>();
        if (skills.Value.Spell && newTotals.GetValueOrDefault("Spell Skills") > oldTotals.GetValueOrDefault("Spell Skills"))
            matches.Add("spell");
        if (skills.Value.Attack && newTotals.GetValueOrDefault("Attack Skills") > oldTotals.GetValueOrDefault("Attack Skills"))
            matches.Add("attack");
        return matches.Count == 0 ? [] :
            [$"Skill bar includes {string.Join(" and ", matches)} skills; check the skill and weapon set."];
    }

    public static IReadOnlyList<string> EmptyGearHints(IEnumerable<(string Name, long? ItemCount)> slots)
    {
        var groups = slots.Where(slot => !string.IsNullOrWhiteSpace(slot.Name))
            .GroupBy(slot => slot.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => (Name: group.Key, Entries: group.ToArray())).ToArray();
        var names = groups.Where(group => group.Entries.Length == 1 && group.Entries[0].ItemCount == 0)
            .Select(group => group.Name).ToArray();
        var hints = new List<string>();
        if (names.Length > 0)
            hints.Add($"Empty gear: {string.Join(", ", names)}. Fill if your build uses these slots.");
        if (groups.Any(group => group.Entries.Length != 1 || group.Entries[0].ItemCount is not (0 or 1)))
            hints.Add("Some gear slots are unavailable.");
        return hints;
    }

    public static IReadOnlyList<string> PrismSkillBarHints(IEnumerable<Modifier> mods, IEnumerable<string> skillNames)
    {
        if (skillNames == null) return [];
        var names = skillNames.Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim().Replace('\u2019', '\''))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var line in mods.Where(m => !string.IsNullOrWhiteSpace(m.Text))
                     .SelectMany(m => Normalize(m.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries)))
        {
            var skill = PrismSkill().Match(line.Trim());
            if (skill.Success && names.Contains(skill.Groups[2].Value.Replace('\u2019', '\'')))
                return [$"Skill bar includes {skill.Groups[2].Value}, named on this jewel; verify the skill, weapon set and jewel socket."];
        }
        return [];
    }

    public static IReadOnlyList<string> AttributeRequirementWarnings(string slot, string slotId, Attributes current,
        IEnumerable<Modifier> equipped, IEnumerable<Modifier> candidate, IEnumerable<GearRequirement> requirements)
    {
        var oldTotals = SwapTotals(equipped);
        var newTotals = SwapTotals(candidate);
        var remaining = requirements.Where(r => r.Slot != slotId).ToArray();
        var warnings = new List<string>();
        foreach (var (name, value, select) in new (string Name, int Value, Func<Attributes, int> Select)[]
                 {
                     ("Strength", current.Strength, a => a.Strength),
                     ("Dexterity", current.Dexterity, a => a.Dexterity),
                     ("Intelligence", current.Intelligence, a => a.Intelligence)
                 })
        {
            var newItem = remaining.FirstOrDefault(r => r.Slot == "<candidate>");
            bool candidateAboveCurrent = newItem.Label != null && select(newItem.Required) > value;
            if (candidateAboveCurrent)
                warnings.Add($"new item needs {select(newItem.Required)} {name} (current {value})");
            int loss = oldTotals.GetValueOrDefault(name) - newTotals.GetValueOrDefault(name);
            if (loss <= 0) continue;
            int estimated = value - loss;
            var highest = remaining.OrderByDescending(r => select(r.Required)).FirstOrDefault();
            if (highest.Label != null && select(highest.Required) > estimated &&
                !(highest.Slot == "<candidate>" && candidateAboveCurrent))
                warnings.Add($"estimated {name} {estimated}; {highest.Label} needs {select(highest.Required)}");
        }
        return warnings.Count == 0 ? [] : [$"{slot}: {string.Join(", ", warnings)}."];
    }

    public static IReadOnlyList<ResistanceProjection> ProjectResistances(IEnumerable<ResistanceReading> readings,
        IEnumerable<Modifier> equipped, IEnumerable<Modifier> candidate)
    {
        var oldMods = equipped.ToArray();
        var newMods = candidate.ToArray();
        var oldTotals = SwapTotals(oldMods);
        var newTotals = SwapTotals(newMods);
        bool changesMaximum = oldMods.Concat(newMods).Any(m =>
            m.Text != null && m.Text.Contains("maximum", StringComparison.OrdinalIgnoreCase) &&
            m.Text.Contains("resistance", StringComparison.OrdinalIgnoreCase));
        var uncertain = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string line in oldMods.Concat(newMods).Where(m => !string.IsNullOrWhiteSpace(m.Text))
                     .SelectMany(m => Normalize(m.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries))
                     .Select(text => text.Trim()))
        {
            if (!line.Contains("resistance", StringComparison.OrdinalIgnoreCase) || SwapResistance().IsMatch(line))
                continue;
            bool all = line.Contains("all resistances", StringComparison.OrdinalIgnoreCase) ||
                       line.Contains("all maximum resistances", StringComparison.OrdinalIgnoreCase);
            bool elemental = line.Contains("elemental", StringComparison.OrdinalIgnoreCase);
            string[] named = new[] { "Fire", "Cold", "Lightning", "Chaos" }
                .Where(name => line.Contains(name, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (all || (!elemental && named.Length == 0))
                uncertain.UnionWith(["Fire", "Cold", "Lightning", "Chaos"]);
            else
            {
                if (elemental) uncertain.UnionWith(["Fire", "Cold", "Lightning"]);
                uncertain.UnionWith(named);
            }
        }
        var known = readings.ToArray();
        return new[] { "Fire", "Cold", "Lightning", "Chaos" }.Select(name =>
        {
            var matches = known.Where(r => r.Name == name).ToArray();
            if (uncertain.Contains(name) || matches.Length != 1 || matches[0].Uncapped is not (>= -400 and <= 1000))
                return new ResistanceProjection(name, null, null);
            var r = matches[0];
            int change = newTotals.GetValueOrDefault(name) - oldTotals.GetValueOrDefault(name);
            int projected = r.Uncapped.Value + change;
            int? current = r.Current is >= -200 and <= 100 ? r.Current : null;
            int? maximum = r.Maximum is > 0 and <= 100 ? r.Maximum : null;
            bool inconsistent = maximum.HasValue && current.HasValue &&
                current != Math.Clamp(r.Uncapped.Value, -200, maximum.Value);
            if (!maximum.HasValue && current is > 0 && r.Uncapped > current)
                maximum = current;
            int? effective = null;
            if (!changesMaximum && !inconsistent)
            {
                if (maximum.HasValue)
                    effective = Math.Clamp(projected, -200, maximum.Value);
                else if (current.HasValue && change == 0)
                    effective = current;
                else if (current == r.Uncapped && change < 0)
                    effective = Math.Max(-200, projected);
            }
            return new ResistanceProjection(name, effective, projected);
        }).ToArray();
    }

    public static IReadOnlyList<InsightLine> SwapSection(string label, string slotId,
        IEnumerable<Modifier> equipped, IEnumerable<Modifier> candidate, IEnumerable<ResistanceReading> resistances,
        int? unreservedSpirit, Attributes? attributes, IEnumerable<GearRequirement> requirements,
        bool showResistances = true, bool emptySlot = false)
    {
        if (emptySlot) label += " (empty)";
        var oldMods = equipped.ToArray();
        var newMods = candidate.ToArray();
        var gains = SwapChanges(oldMods, newMods, true);
        var losses = SwapChanges(oldMods, newMods, false);
        SwapTotals(oldMods, out var oldUnknown);
        SwapTotals(newMods, out var newUnknown);
        var lines = new List<InsightLine>
        {
            new(label, InsightTone.Heading),
            new($"Gains: {(gains.Count > 0 ? string.Join(", ", gains) : "none recognized")}",
                gains.Count > 0 ? InsightTone.Gain : InsightTone.Normal),
            new($"Losses: {(losses.Count > 0 ? string.Join(", ", losses) : "none recognized")}",
                losses.Count > 0 ? InsightTone.Loss : InsightTone.Normal)
        };
        if (showResistances)
        {
            lines.Add(new("Resistances after swap:"));
            var projected = ProjectResistances(resistances, oldMods, newMods);
            string Format(ResistanceProjection r) =>
                r.Uncapped.HasValue ? $"{r.Name} {r.Uncapped}%" : $"{r.Name} ?";
            lines.Add(new(Format(projected[0]), InsightTone.Fire));
            lines.Add(new(Format(projected[1]), InsightTone.Cold, true));
            lines.Add(new(Format(projected[2]), InsightTone.Lightning));
            lines.Add(new(Format(projected[3]), InsightTone.Chaos, true));
        }
        var removed = oldUnknown.ToList();
        var added = new List<string>();
        foreach (string text in newUnknown)
        {
            int match = removed.FindIndex(old => string.Equals(old, text, StringComparison.OrdinalIgnoreCase));
            if (match >= 0) removed.RemoveAt(match);
            else added.Add(text);
        }
        if (added.Count > 0) lines.Add(new($"Added (not evaluated): {string.Join("; ", added)}"));
        if (removed.Count > 0) lines.Add(new($"Removed (not evaluated): {string.Join("; ", removed)}"));
        foreach (var warning in SpiritSwapWarnings(label, unreservedSpirit, oldMods, newMods))
            lines.Add(new(warning[(label.Length + 2)..], InsightTone.Warning));
        if (attributes is { } current)
            foreach (var warning in AttributeRequirementWarnings(label, slotId, current, oldMods, newMods, requirements))
                lines.Add(new(warning[(label.Length + 2)..], InsightTone.Warning));
        return lines;
    }

    public static bool HasResistanceModifier(IEnumerable<Modifier> equipped, IEnumerable<Modifier> candidate) =>
        equipped.Concat(candidate).Any(mod => mod.Text != null &&
            mod.Text.Contains("resistance", StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<string> ResistanceGuidance(IEnumerable<ResistanceReading> readings)
    {
        var stats = readings.Select(r =>
        {
            int? current = r.Current is >= -400 and <= 100 ? r.Current : null;
            int? uncapped = r.Uncapped is >= -400 and <= 1000 ? r.Uncapped : null;
            int? maximum = r.Maximum is > 0 and <= 100 ? r.Maximum : null;
            bool inferred = !maximum.HasValue && current is > 0 && uncapped > current;
            if (inferred) maximum = current;
            return (r.Name, Current: current, Maximum: maximum, Uncapped: uncapped, Inferred: inferred);
        }).ToArray();
        if (!stats.Any(r => r.Current.HasValue || r.Uncapped.HasValue))
            return ["Resistances unavailable; check your character sheet."];

        var result = new List<string> { "Current resistances (may change with buffs):" };
        foreach (var r in stats)
        {
            string current = r.Current.HasValue ? $"{r.Current}%" : "?";
            string maximum = r.Maximum.HasValue ? $"{r.Maximum}%{(r.Inferred ? " inferred" : "")}" : "?";
            string uncapped = r.Uncapped.HasValue ? $"{r.Uncapped}%" : "?";
            string over = r.Uncapped.HasValue && r.Maximum.HasValue && r.Uncapped > r.Maximum
                ? $"; +{r.Uncapped.Value - r.Maximum.Value}% over cap" : "";
            result.Add($"{r.Name}: {current} (uncapped {uncapped}; cap {maximum}{over})");
        }
        var gap = stats.Where(r => r.Name is "Fire" or "Cold" or "Lightning" &&
                                   r.Current.HasValue && r.Maximum.HasValue && r.Current < r.Maximum)
            .OrderByDescending(r => r.Maximum.Value - r.Current.Value).FirstOrDefault();
        if (gap.Name != null)
            result.Add($"Next defence check: +{gap.Maximum.Value - gap.Current.Value}% {gap.Name} resistance to reach the displayed cap.");
        else
        {
            var elemental = stats.Where(r => r.Name is "Fire" or "Cold" or "Lightning").ToArray();
            if (elemental.Length == 3 && elemental.Select(r => r.Name).Distinct().Count() == 3 &&
                elemental.All(r => r.Current.HasValue && r.Maximum.HasValue && r.Uncapped.HasValue &&
                                   r.Current == r.Maximum && r.Uncapped >= r.Maximum))
            {
                var lowest = elemental.OrderBy(r => r.Uncapped.Value - r.Maximum.Value).First();
                result.Add($"Lowest elemental buffer: {lowest.Name} +{lowest.Uncapped.Value - lowest.Maximum.Value}% over cap; penalties can reduce it.");
            }
        }
        if (stats.Any(r => !r.Current.HasValue || !r.Maximum.HasValue || !r.Uncapped.HasValue))
            result.Add("? means unavailable, not zero; verify values on your character sheet.");
        result.Add("Check your build and character sheet before changing gear.");
        return result;
    }

    public static IReadOnlyList<string> ItemHints(string itemClass, bool magic, IEnumerable<Modifier> mods,
        bool? canCraft, int? itemLevel = null)
    {
        itemClass = NormalizeItemClass(itemClass);
        var lines = mods.Where(m => !string.IsNullOrWhiteSpace(m.Text))
            .SelectMany(m => Normalize(m.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries))
            .Select(x => x.Trim()).ToArray();
        bool Has(string text) => lines.Any(x => x.Contains(text, StringComparison.OrdinalIgnoreCase));
        var hints = new List<string>();
        if (itemClass == "Amulet")
        {
            if (Has("to Level of all Melee Skills")) hints.Add("Builds: melee, including Eviscerate.");
            else if (Has("to Level of all Minion Skills")) hints.Add("Builds: minion skills, including Minion Army.");
            else if (Has("to Level of all Spell Skills")) hints.Add("Builds: spellcasters, including Essence Drain.");
            else if (Has("to Level of all Projectile Skills")) hints.Add("Builds: projectile skills; check the skill's tags.");
            else if (Has("to Level of all Trap Skills")) hints.Add("Builds: trap skills.");
        }
        else if (itemClass == "Two Hand Sword" &&
                 (lines.Any(x => Physical().IsMatch(x)) || Has("to Level of all Melee Skills") || Has("to Level of all Attack Skills")))
            hints.Add("Builds: physical sword attacks, including Eviscerate.");
        if (hints.Count == 0 && Gear.Contains(itemClass) && lines.Any(x => Life().IsMatch(x) || Resistance().IsMatch(x)))
            hints.Add("Builds: life and resistances are useful to many builds.");
        if (itemClass == "Two Hand Sword" && magic && canCraft == true &&
            lines.Any(x => Physical().Match(x) is { Success: true } match && Number(match) >= 140))
        {
            if (!lines.Any(x => AttackSpeed().IsMatch(x)))
                hints.Add("Craft: Greater Essence of Haste adds attack speed to an eligible magic sword. Check the suffix, mod group and cost first.");
            else
                hints.Add("Craft: check compatible essences, available affixes and cost before upgrading this magic sword.");
            hints.Add("Further crafting is random; check the base and price before spending.");
        }
        if (itemClass == "Boots" && magic && canCraft == true && itemLevel >= 46 &&
            lines.Any(x => Movement().Match(x) is { Success: true } match && Number(match) >= 30) &&
            !Has("maximum Life"))
        {
            hints.Add("Craft option: Greater Essence of the Body adds 100-119 life to eligible magic boots when making them rare. Check modifier groups and cost first.");
            hints.Add("Further crafting is random; check the base and price before spending.");
        }
        if (canCraft == false)
            hints.Add("Crafting warning: corrupted or mirrored; normal crafting is restricted.");
        else if (canCraft == null && itemClass == "Two Hand Sword" && magic)
            hints.Add("Crafting status unreadable; check corruption and mirrored status.");
        return hints;
    }
}
