using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace AffixStars;

public static partial class AffixRules
{
    public readonly record struct ResistanceReading(string Name, int? Current, int? Maximum, int? Uncapped = null);
    public readonly record struct Attributes(int Strength, int Dexterity, int Intelligence);
    public readonly record struct GearRequirement(string Slot, string Label, Attributes Required);
    public readonly record struct SkillBarKinds(bool Spell, bool Attack);
    public readonly record struct SkillBarEntry(string Name, bool Spell, bool Attack);
    public enum InsightTone { Normal, Heading, Highlight, Gain, Loss, Warning, Note, Fire, Cold, Lightning, Chaos }
    public readonly record struct InsightLine(string Text, InsightTone Tone = InsightTone.Normal, bool SameLine = false);
    public readonly record struct ResistanceProjection(string Name, int? Effective, int? Uncapped);
    public readonly record struct AttributeProjection(string Name, int Current, int? DirectChange);
    public enum CraftAffix { Prefix, Suffix }

    public static PointF? InsightPanelPosition(RectangleF item, RectangleF? gameTooltip, SizeF panel, SizeF screen)
    {
        if (panel.Width <= 0 || panel.Height <= 0 || panel.Width > screen.Width || panel.Height > screen.Height)
            return null;

        const float gap = 8;
        var xs = new List<float> { item.Right + gap, item.Left - panel.Width - gap, item.Left, item.Right - panel.Width };
        var ys = new List<float> { item.Top, item.Bottom + gap, item.Top - panel.Height - gap, item.Bottom - panel.Height };
        if (gameTooltip is { } tip)
        {
            xs.AddRange([tip.Right + gap, tip.Left - panel.Width - gap, tip.Left, tip.Right - panel.Width]);
            ys.AddRange([tip.Bottom + gap, tip.Top - panel.Height - gap, tip.Top, tip.Bottom - panel.Height]);
        }
        xs.AddRange([0, screen.Width - panel.Width]);
        ys.AddRange([0, screen.Height - panel.Height]);

        PointF? best = null;
        float bestDistance = float.PositiveInfinity;
        foreach (float x in xs)
        foreach (float y in ys)
        {
            var bounds = new RectangleF(Math.Clamp(x, 0, screen.Width - panel.Width),
                Math.Clamp(y, 0, screen.Height - panel.Height), panel.Width, panel.Height);
            if (bounds.IntersectsWith(item) || (gameTooltip is { } obstacle && bounds.IntersectsWith(obstacle))) continue;
            float dx = Math.Max(0, Math.Max(item.Left - bounds.Right, bounds.Left - item.Right));
            float dy = Math.Max(0, Math.Max(item.Top - bounds.Bottom, bounds.Top - item.Bottom));
            float distance = dx * dx + dy * dy;
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            best = bounds.Location;
        }
        return best;
    }

    public static bool IsSocketedSkillGemPath(string path)
    {
        const string prefix = "Metadata/Items/Gems/SkillGem";
        if (path == null || !path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
        string kind = path[prefix.Length..];
        return kind.Length > 0 && !kind.StartsWith("Uncut", StringComparison.OrdinalIgnoreCase) &&
               !kind.StartsWith("Unusable", StringComparison.OrdinalIgnoreCase) &&
               !kind.StartsWith("PlayerDefault", StringComparison.OrdinalIgnoreCase);
    }

    public static InsightLine ItemVerdict(int stars, bool unique, bool uniqueStarsEnabled,
        bool craftOpportunity, bool modifiersReadable)
    {
        if (unique && !uniqueStarsEnabled)
            return new("Screening: unique stars are disabled; no verdict.", InsightTone.Note);
        if (!modifiersReadable)
            return new("Screening incomplete: some modifiers could not be read; check the item in game.",
                InsightTone.Warning);
        if (craftOpportunity)
            return new("Next: price-check and review the crafting risks before spending currency.", InsightTone.Highlight);
        return stars > 0
            ? new("Next: price-check the item; compare it before equipping.", InsightTone.Highlight)
            : new("No supported screening rule flagged this item. This is not a sell or upgrade verdict.", InsightTone.Note);
    }

    public static InsightLine StyleItemReason(string reason)
    {
        var tone = reason.StartsWith("Profile:", StringComparison.OrdinalIgnoreCase) ? InsightTone.Note :
            reason.Contains("price-check", StringComparison.OrdinalIgnoreCase) ||
            reason.Contains("check the base", StringComparison.OrdinalIgnoreCase) ||
            reason.Contains("unavailable", StringComparison.OrdinalIgnoreCase) ||
            reason.Contains("corrupted or mirrored", StringComparison.OrdinalIgnoreCase) ? InsightTone.Warning :
            reason.Contains("(T1)", StringComparison.OrdinalIgnoreCase) ||
            reason.Contains("(supporting roll)", StringComparison.OrdinalIgnoreCase) ||
            reason.Contains("(T1 ", StringComparison.OrdinalIgnoreCase) ||
            reason.Contains("(maximum roll)", StringComparison.OrdinalIgnoreCase) ||
            reason.StartsWith("About ", StringComparison.OrdinalIgnoreCase) ||
            reason.StartsWith("Strong ", StringComparison.OrdinalIgnoreCase) ||
            reason.StartsWith("High ", StringComparison.OrdinalIgnoreCase) ||
            reason.StartsWith("Crafting base:", StringComparison.OrdinalIgnoreCase) ? InsightTone.Highlight :
            InsightTone.Normal;
        return new(reason, tone);
    }

    public static IReadOnlyList<ResistanceReading> ResolveResistanceZeros(IEnumerable<ResistanceReading> readings)
    {
        var source = readings.ToArray();
        bool complete = source.Length == 4 &&
            source.Select(r => r.Name).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(["Fire", "Cold", "Lightning", "Chaos"]) &&
            source.Count(r => r.Uncapped is >= -400 and <= 1000) >= 2 &&
            source.All(r => (!r.Current.HasValue || r.Current is >= -200 and <= 100) &&
                            (!r.Uncapped.HasValue || r.Uncapped is >= -400 and <= 1000));
        if (!complete) return source;
        return source.Select(r => r.Uncapped == null && (r.Current == null || r.Current == 0)
            ? r with { Current = r.Current ?? 0, Uncapped = 0 } : r).ToArray();
    }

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

    [GeneratedRegex(@"^(\d+)% increased (Strength|Dexterity|Intelligence)$", RegexOptions.IgnoreCase)]
    private static partial Regex IncreasedAttribute();

    [GeneratedRegex(@"^([+-]\d+)% to (all Elemental Resistances|(Fire|Cold|Lightning|Chaos) Resistance|(Fire|Cold|Lightning) and (Fire|Cold|Lightning) Resistances)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapResistance();

    [GeneratedRegex(@"^\+(\d+) to Level of all (?:(Fire|Cold|Lightning|Chaos|Physical) )?Spell Skills$", RegexOptions.IgnoreCase)]
    private static partial Regex WandSpellSkills();

    [GeneratedRegex(@"^(\d+)% (increased|reduced) (Spell Damage|Physical Damage|Global Physical Damage|Fire Damage|Cold Damage|Lightning Damage|Chaos Damage|Elemental Damage|Damage with Bow Skills|Damage with Swords|Damage with Maces|Damage with Daggers|Damage with Quarterstaves|Damage with Spears|Damage with Bows|Damage with Crossbows|Attack Damage|Melee Damage|Projectile Damage|Magnitude of Bleeding you inflict|Magnitude of Poison you inflict|Attack Speed|Cast Speed|Skill Speed|Accuracy Rating|Critical Hit Chance|Critical Damage Bonus|Critical Hit Chance for Spells|Critical Spell Damage Bonus|maximum Life|maximum Mana|maximum Energy Shield|Mana Regeneration Rate|Life Regeneration Rate|Rarity of Items found)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapIncreased();

    [GeneratedRegex(@"^([+-]\d+) to Accuracy Rating$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapAccuracy();

    [GeneratedRegex(@"^(\d+)% (increased|reduced) Movement Speed$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapMovement();

    [GeneratedRegex(@"^Minions (?:have|deal) (\d+)% (increased|reduced) (Attack and Cast Speed|Attack Speed|Cast Speed|Damage)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapMinionIncreased();

    [GeneratedRegex(@"^Adds (\d+) to (\d+) (Physical|Fire|Cold|Lightning|Chaos) Damage to Attacks$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapAttackDamage();

    [GeneratedRegex(@"^([+-]\d+) to (Armour|Evasion Rating|maximum Energy Shield|Stun Threshold)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapDefence();

    [GeneratedRegex(@"^(\d+)% (increased|reduced) (Armour|Evasion(?: Rating)?|Energy Shield|Armour and Evasion|Armour and Energy Shield|Evasion and Energy Shield|Armour, Evasion and Energy Shield)$", RegexOptions.IgnoreCase)]
    private static partial Regex SwapDefencePercent();

    public static Evaluation EvaluateUnique(string name, string itemClass, IEnumerable<Modifier> mods)
    {
        itemClass = NormalizeItemClass(itemClass);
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
        else if (name.Equals("Black Sun Crest", StringComparison.OrdinalIgnoreCase) && itemClass == "Helmet")
        {
            var high = lines.Select(line => IncreasedAttribute().Match(line)).Where(match => match.Success)
                .GroupBy(match => match.Groups[2].Value, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() == 1 && int.TryParse(group.First().Groups[1].Value, out int value) &&
                                value is >= 14 and <= 15)
                .Select(group => group.First().Value).ToArray();
            if (high.Length > 0)
            {
                reasons.Add($"High attribute roll: {string.Join(", ", high)} (5-15% each).");
                reasons.Add("Check which attributes your build uses, the other rolls and corruption before price-checking.");
            }
        }
        else if (name.Equals("Hand of Wisdom and Action", StringComparison.OrdinalIgnoreCase) && itemClass == "Gloves")
        {
            var attributes = lines.Select(line => SwapAttribute().Match(line))
                .Where(match => match.Success && !match.Groups[3].Success)
                .GroupBy(match => match.Groups[2].Value, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() == 1 && int.TryParse(group.First().Groups[1].Value, out _))
                .ToDictionary(group => group.Key, group => int.Parse(group.First().Groups[1].Value),
                    StringComparer.OrdinalIgnoreCase);
            if (attributes.TryGetValue("Dexterity", out int dexterity) && dexterity is >= 24 and <= 25 &&
                attributes.TryGetValue("Intelligence", out int intelligence) && intelligence is >= 24 and <= 25)
            {
                reasons.Add($"High attributes: +{dexterity} Dexterity and +{intelligence} Intelligence (15-25 each).");
                reasons.Add("Check the version and whether your attack build benefits from its attribute scaling.");
            }
        }
        else if (name.Equals("Aegis Aurora", StringComparison.OrdinalIgnoreCase) && itemClass == "Shield")
        {
            var defence = lines.Select(line => SwapDefencePercent().Match(line))
                .Where(match => match.Success && match.Groups[2].Value.Equals("increased", StringComparison.OrdinalIgnoreCase) &&
                                match.Groups[3].Value.Equals("Armour and Energy Shield", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            var resistances = lines.Select(line => AllResistance().Match(line)).Where(match => match.Success).ToArray();
            if (defence.Length == 1 && resistances.Length == 1 &&
                Number(defence[0]) is >= 290 and <= 300 && Number(resistances[0]) is >= 24 and <= 25)
            {
                reasons.Add($"High defence and resistance: {Number(defence[0])}% increased Armour and Energy Shield " +
                    $"(200-300%), +{Number(resistances[0])}% to all Elemental Resistances (15-25%).");
                reasons.Add("Check the base, corruption and whether your build uses its block and armour effects.");
            }
        }
        else if (name.Equals("Greentusk", StringComparison.OrdinalIgnoreCase) && itemClass == "One Hand Sword")
        {
            var speeds = lines.Select(line => AttackSpeed().Match(line)).Where(match => match.Success).ToArray();
            var dexterity = lines.Select(line => SwapAttribute().Match(line))
                .Where(match => match.Success && !match.Groups[3].Success &&
                                match.Groups[2].Value.Equals("Dexterity", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (speeds.Length == 1 && dexterity.Length == 1 &&
                Number(speeds[0]) is >= 14 and <= 15 && Number(dexterity[0]) is >= 19 and <= 20)
            {
                reasons.Add($"High rolls: {Number(speeds[0])}% attack speed (10-15%) and " +
                    $"+{Number(dexterity[0])} Dexterity (10-20).");
                reasons.Add("Check physical damage, corruption and whether your build uses its parry effects.");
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
                ((localIncreased.Success && new[] { "Physical Damage", "Attack Speed", "Critical Hit Chance", "Accuracy Rating" }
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
            var wandSkills = WandSpellSkills().Match(line);
            if (wandSkills.Success && wandSkills.Groups[2].Success)
            {
                Add($"{wandSkills.Groups[2].Value} Spell Skills", Number(wandSkills));
                continue;
            }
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
                "Fire Spell Skills", "Cold Spell Skills", "Lightning Spell Skills", "Chaos Spell Skills", "Physical Spell Skills",
                "Accuracy Rating", "inc. maximum Life", "inc. maximum Mana", "inc. Spell Damage",
                "inc. Physical Damage", "inc. Fire Damage", "inc. Cold Damage", "inc. Lightning Damage",
                "inc. Chaos Damage", "inc. Elemental Damage", "inc. Damage with Bow Skills", "inc. Attack Speed", "inc. Cast Speed", "inc. Skill Speed",
                "inc. Global Physical Damage", "inc. Damage with Swords", "inc. Damage with Maces", "inc. Damage with Daggers",
                "inc. Damage with Quarterstaves", "inc. Damage with Spears", "inc. Damage with Bows", "inc. Damage with Crossbows",
                "inc. Attack Damage", "inc. Melee Damage", "inc. Projectile Damage", "inc. Magnitude of Bleeding you inflict",
                "inc. Magnitude of Poison you inflict", "inc. maximum Energy Shield",
                "inc. Accuracy Rating", "inc. Critical Hit Chance", "inc. Critical Damage Bonus",
                "inc. Critical Hit Chance for Spells", "inc. Critical Spell Damage Bonus",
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
        string rarity = magic ? "magic" : "rare";
        string reminder = magic ? "Rare limits differ; verify special or hidden affixes." : "Verify special or hidden affixes.";
        return [$"Current {rarity}: {prefixes} recognized prefix(es), {suffixes} suffix(es); up to {limit - prefixes} prefix and {limit - suffixes} suffix spaces under ordinary limits. {reminder}"];
    }

    public static IReadOnlyList<string> SpiritSwapWarnings(string slot, int? unreserved,
        IEnumerable<Modifier> equipped, IEnumerable<Modifier> candidate)
    {
        var oldMods = equipped.ToArray();
        var newMods = candidate.ToArray();
        bool uncertain = oldMods.Concat(newMods).Any(mod => string.IsNullOrWhiteSpace(mod.Text) ||
            Normalize(mod.Text).Contains("<unknown", StringComparison.OrdinalIgnoreCase) ||
            Normalize(mod.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Any(line => line.Contains("Spirit", StringComparison.OrdinalIgnoreCase) && !Spirit().IsMatch(line.Trim())));
        if (uncertain)
            return [$"{slot}: Spirit impact unavailable; check reserved skills."];
        int loss = SwapTotals(oldMods).GetValueOrDefault("Spirit") - SwapTotals(newMods).GetValueOrDefault("Spirit");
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
        if (skills.Value.Spell && SpellBarStats.Any(stat => totals.GetValueOrDefault(stat) > 0)) matches.Add("spell");
        if (skills.Value.Attack && AttackBarStats.Any(stat => totals.GetValueOrDefault(stat) > 0)) matches.Add("attack");
        return matches.Count == 0 ? [] :
            [$"Skill bar includes {string.Join(" and ", matches)} skills; check whether this bonus helps your main skill."];
    }

    public static IReadOnlyList<string> SkillBarGainHints(IEnumerable<Modifier> equipped,
        IEnumerable<Modifier> candidate, SkillBarKinds? skills, IReadOnlyList<SkillBarEntry> entries = null)
    {
        if (!skills.HasValue) return [];
        var oldTotals = SwapTotals(equipped);
        var newTotals = SwapTotals(candidate);
        var matches = new List<string>();
        if (skills.Value.Spell && SpellBarStats.Any(stat => newTotals.GetValueOrDefault(stat) > oldTotals.GetValueOrDefault(stat)))
            matches.Add("spell");
        if (skills.Value.Attack && AttackBarStats.Any(stat => newTotals.GetValueOrDefault(stat) > oldTotals.GetValueOrDefault(stat)))
            matches.Add("attack");
        if (matches.Count == 0) return [];
        var examples = entries?.Where(entry => !string.IsNullOrWhiteSpace(entry.Name) &&
                ((entry.Spell && matches.Contains("spell")) || (entry.Attack && matches.Contains("attack"))))
            .Select(entry => entry.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Take(3).ToArray() ?? [];
        string named = examples.Length > 0 ? $" (examples: {string.Join(", ", examples)})" : "";
        return [$"Skill bar includes {string.Join(" and ", matches)} skills{named}; check the skill and weapon set."];
    }

    private static readonly string[] SpellBarStats =
        ["Spell Skills", "inc. Spell Damage", "inc. Cast Speed", "inc. Skill Speed", "inc. Critical Hit Chance for Spells", "inc. Critical Spell Damage Bonus"];
    private static readonly string[] AttackBarStats =
        ["Attack Skills", "inc. Attack Damage", "inc. Attack Speed", "inc. Skill Speed", "Accuracy Rating", "inc. Accuracy Rating"];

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

    public static IReadOnlyList<string> AttributeBufferHints(Attributes? current, IEnumerable<GearRequirement> requirements)
    {
        if (current is not { } attributes) return [];
        var candidates = requirements.SelectMany(requirement => new[]
        {
            (requirement.Label, Name: "Strength", Current: attributes.Strength, Required: requirement.Required.Strength),
            (requirement.Label, Name: "Dexterity", Current: attributes.Dexterity, Required: requirement.Required.Dexterity),
            (requirement.Label, Name: "Intelligence", Current: attributes.Intelligence, Required: requirement.Required.Intelligence)
        }).Where(candidate => !string.IsNullOrWhiteSpace(candidate.Label) && candidate.Required > 0)
            .OrderBy(candidate => candidate.Current - candidate.Required).ToArray();
        if (candidates.Length == 0) return [];
        var lowest = candidates[0];
        int buffer = lowest.Current - lowest.Required;
        if (buffer > 10) return [];
        string amount = buffer < 0 ? $"estimated shortfall {-buffer}" : $"estimated buffer {buffer}";
        return [$"Gear attribute check: {lowest.Label} needs {lowest.Required} {lowest.Name}; " +
            $"current {lowest.Current}, {amount}. Check skill requirements and temporary effects too."];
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

    public static IReadOnlyList<AttributeProjection> ProjectAttributes(Attributes current,
        IEnumerable<Modifier> equipped, IEnumerable<Modifier> candidate)
    {
        var oldMods = equipped.ToArray();
        var newMods = candidate.ToArray();
        var oldTotals = SwapTotals(oldMods);
        var newTotals = SwapTotals(newMods);
        var names = new[] { "Strength", "Dexterity", "Intelligence" };
        var uncertain = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var mod in oldMods.Concat(newMods))
        {
            if (string.IsNullOrWhiteSpace(mod.Text) ||
                Normalize(mod.Text).Contains("<unknown", StringComparison.OrdinalIgnoreCase))
            {
                uncertain.UnionWith(names);
                continue;
            }
            foreach (var text in Normalize(mod.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string line = text.Trim();
                if (SwapAttribute().IsMatch(line)) continue;
                if (line.Contains("attribute", StringComparison.OrdinalIgnoreCase))
                    uncertain.UnionWith(names);
                foreach (string name in names)
                    if (line.Contains(name, StringComparison.OrdinalIgnoreCase)) uncertain.Add(name);
            }
        }
        return new[]
        {
            new AttributeProjection("Strength", current.Strength, Change("Strength")),
            new AttributeProjection("Dexterity", current.Dexterity, Change("Dexterity")),
            new AttributeProjection("Intelligence", current.Intelligence, Change("Intelligence"))
        };

        int? Change(string name) => uncertain.Contains(name)
            ? null : newTotals.GetValueOrDefault(name) - oldTotals.GetValueOrDefault(name);
    }

    public static IReadOnlyList<string> AttributeRequirementWarnings(string slot, string slotId, Attributes current,
        IEnumerable<Modifier> equipped, IEnumerable<Modifier> candidate, IEnumerable<GearRequirement> requirements)
    {
        var projected = ProjectAttributes(current, equipped, candidate);
        var remaining = requirements.Where(r => r.Slot != slotId).ToArray();
        var warnings = new List<string>();
        foreach (var (projection, select) in new (AttributeProjection Projection, Func<Attributes, int> Select)[]
                 {
                     (projected[0], a => a.Strength),
                     (projected[1], a => a.Dexterity),
                     (projected[2], a => a.Intelligence)
                 })
        {
            string name = projection.Name;
            int value = projection.Current;
            var newItem = remaining.FirstOrDefault(r => r.Slot == "<candidate>");
            bool candidateAboveCurrent = newItem.Label != null && select(newItem.Required) > value;
            if (candidateAboveCurrent)
                warnings.Add($"new item needs {select(newItem.Required)} {name} (current {value})");
            if (projection.DirectChange is not < 0) continue;
            int estimated = value + projection.DirectChange.Value;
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
        if (oldMods.Concat(newMods).Any(m => string.IsNullOrWhiteSpace(m.Text) ||
            Normalize(m.Text).Contains("<unknown", StringComparison.OrdinalIgnoreCase)))
            uncertain.UnionWith(["Fire", "Cold", "Lightning", "Chaos"]);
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
            var readings = resistances.ToArray();
            var projected = ProjectResistances(readings, oldMods, newMods);
            string Format(ResistanceProjection r) =>
                r.Uncapped.HasValue ? $"{r.Name} {r.Uncapped}%" : $"{r.Name} unavailable";
            lines.Add(new(Format(projected[0]), InsightTone.Fire));
            lines.Add(new(Format(projected[1]), InsightTone.Cold, true));
            lines.Add(new(Format(projected[2]), InsightTone.Lightning));
            lines.Add(new(Format(projected[3]), InsightTone.Chaos, true));
            var oldTotals = SwapTotals(oldMods);
            var newTotals = SwapTotals(newMods);
            foreach (var projection in projected)
            {
                var matching = readings.Where(r => r.Name == projection.Name).ToArray();
                if (matching.Length == 1 && matching[0].Current is >= -200 and <= 100 and int currentResistance &&
                    projection.Effective is int effective && effective < currentResistance &&
                    newTotals.GetValueOrDefault(projection.Name) < oldTotals.GetValueOrDefault(projection.Name))
                    lines.Add(new($"Resistance risk: {projection.Name} {currentResistance}% to {effective}% (estimated).",
                        InsightTone.Warning));
                if (matching.Length == 1 && matching[0].Current is >= -200 and <= 100 and int currentDefence &&
                    matching[0].Maximum is > 0 and <= 100 and int maximum && currentDefence < maximum &&
                    projection.Effective is int improved && improved > currentDefence &&
                    newTotals.GetValueOrDefault(projection.Name) > oldTotals.GetValueOrDefault(projection.Name))
                    lines.Add(new($"Defence opportunity: {projection.Name} {currentDefence}% to {improved}% estimated; " +
                        $"{maximum - improved}% below cap.", InsightTone.Gain));
            }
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
        {
            var projected = ProjectAttributes(current, oldMods, newMods);
            if (projected.Any(p => p.DirectChange != 0))
            {
                string FormatAttribute(AttributeProjection p) => p.DirectChange is int change
                    ? $"{p.Name} {p.Current + change}" : $"{p.Name} unavailable";
                lines.Add(new($"Estimated attributes (direct modifiers only): {string.Join(", ", projected.Select(FormatAttribute))}.",
                    InsightTone.Note));
                lines.Add(new("Check gear and skill requirements; scaling and some requirements are not evaluated.", InsightTone.Warning));
            }
            foreach (var warning in AttributeRequirementWarnings(label, slotId, current, oldMods, newMods, requirements))
                lines.Add(new(warning[(label.Length + 2)..], InsightTone.Warning));
        }
        return lines;
    }

    public static bool HasResistanceModifier(IEnumerable<Modifier> equipped, IEnumerable<Modifier> candidate) =>
        equipped.Concat(candidate).Any(mod => string.IsNullOrWhiteSpace(mod.Text) ||
            mod.Text.Contains("resistance", StringComparison.OrdinalIgnoreCase) ||
            Normalize(mod.Text).Contains("<unknown", StringComparison.OrdinalIgnoreCase));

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
            string current = r.Current.HasValue ? $"{r.Current}%" : "unavailable";
            string maximum = r.Maximum.HasValue ? $"{r.Maximum}%{(r.Inferred ? " inferred" : "")}" : "unavailable";
            string uncapped = r.Uncapped.HasValue ? $"{r.Uncapped}%" : "unavailable";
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
            result.Add("Unavailable values cannot be estimated; verify them on your character sheet.");
        result.Add("Check your build and character sheet before changing gear.");
        return result;
    }

    public static IReadOnlyList<string> ItemHints(string itemClass, IEnumerable<Modifier> mods)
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
        return hints;
    }

    public static IReadOnlyList<string> PriceCheckHints(string itemClass, IEnumerable<Modifier> mods)
    {
        var filters = mods.Where(mod => !string.IsNullOrWhiteSpace(mod.Text) &&
                !mod.Text.Contains("<unknown", StringComparison.OrdinalIgnoreCase) &&
                Match(itemClass, mod.Text, mod.Level) != null)
            .Select(mod => Normalize(mod.Text).Replace('\r', ' ').Replace('\n', ' ').Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToArray();
        return filters.Length == 0 ? [] :
            [$"Trade search: try these minimum rolls: {string.Join("; ", filters)}. Compare base and item level too."];
    }

    public sealed record CraftingAdvice(bool Opportunity, IReadOnlyList<InsightLine> Lines);

    public static bool IsPhysicalCraftWeapon(string itemClass) =>
        itemClass is "Two Hand Sword" or "Two Hand Axe" or "Two Hand Mace" or "Warstaff" or "Talisman";

    private static bool IsLevellingPhysicalWeapon(string itemClass) =>
        itemClass is "One Hand Sword" or "One Hand Axe" or "One Hand Mace" or "Spear" or "Dagger" or "Flail" or
            "Two Hand Sword" or "Two Hand Axe" or "Two Hand Mace" or "Warstaff" or "Talisman" or "Bow" or "Crossbow";

    private static bool IsTopLevellingPhysical(Modifier mod, int? itemLevel)
    {
        if (itemLevel is not >= 1 or >= 82 || string.IsNullOrWhiteSpace(mod.Text)) return false;
        int tierLevel = itemLevel >= 75 ? 75 : itemLevel >= 60 ? 60 : itemLevel >= 46 ? 46 :
            itemLevel >= 33 ? 33 : itemLevel >= 16 ? 16 : itemLevel >= 8 ? 8 : 1;
        var (min, max) = tierLevel switch
        {
            75 => (155, 169), 60 => (135, 154), 46 => (110, 134), 33 => (85, 109),
            16 => (65, 84), 8 => (50, 64), _ => (40, 49)
        };
        if (mod.Level != tierLevel) return false;
        var match = Physical().Match(Normalize(mod.Text));
        return match.Success && Number(match) >= min && Number(match) <= max;
    }

    private static bool IsTopLevellingWandSkill(Modifier mod, int? itemLevel)
    {
        if (itemLevel is not >= 1 or >= 80 || string.IsNullOrWhiteSpace(mod.Text)) return false;
        var match = WandSpellSkills().Match(Normalize(mod.Text));
        if (!match.Success) return false;
        bool specific = match.Groups[2].Success;
        int tier = specific
            ? itemLevel >= 75 ? 75 : itemLevel >= 48 ? 48 : itemLevel >= 24 ? 24 : itemLevel >= 2 ? 2 : 0
            : itemLevel >= 60 ? 60 : itemLevel >= 35 ? 35 : itemLevel >= 5 ? 5 : 0;
        int levels = specific
            ? tier == 75 ? 4 : tier == 48 ? 3 : tier == 24 ? 2 : 1
            : tier == 60 ? 3 : tier == 35 ? 2 : 1;
        return tier > 0 && mod.Level == tier && Number(match) == levels;
    }

    public static int? BestBootMovementSpeed(int? itemLevel) => itemLevel switch
    {
        >= 82 => 35,
        >= 65 => 30,
        >= 46 => 25,
        >= 33 => 20,
        >= 16 => 15,
        >= 1 => 10,
        _ => null
    };

    public static CraftingAdvice CraftingHints(string itemClass, bool magic, IReadOnlyList<Modifier> mods,
        IReadOnlyList<CraftAffix?> sides, bool? canCraft, int? itemLevel, BaseStats? baseStats = null,
        IReadOnlyCollection<string> baseTags = null)
    {
        itemClass = NormalizeItemClass(itemClass);
        if (mods == null || itemLevel is not >= 1) return new(false, []);
        var lines = mods.Where(m => !string.IsNullOrWhiteSpace(m.Text))
            .SelectMany(m => Normalize(m.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries))
            .Select(x => x.Trim()).ToArray();
        bool physicalWeapon = IsPhysicalCraftWeapon(itemClass) && itemLevel >= 82 &&
            lines.Any(x => Physical().Match(x) is { Success: true } match && Number(match) >= 140);
        bool levellingPhysical = IsLevellingPhysicalWeapon(itemClass) && mods.Any(m => IsTopLevellingPhysical(m, itemLevel));
        bool levellingWand = itemClass == "Wand" && mods.Any(m => IsTopLevellingWandSkill(m, itemLevel));
        bool IsStrongWandSkill(string line) =>
            WandSpellSkills().Match(line) is { Success: true } match &&
            (match.Groups[2].Success ? Number(match) == 4 : Number(match) == 3);
        bool wand = magic && itemClass == "Wand" && itemLevel >= 80 &&
            lines.Any(IsStrongWandSkill);
        int bestBootSpeed = BestBootMovementSpeed(itemLevel) ?? 0;
        bool supportedBootSpeed = itemClass == "Boots" && bestBootSpeed > 0 &&
            lines.Any(x => Movement().Match(x) is { Success: true } match &&
                Number(match) <= bestBootSpeed && (Number(match) == bestBootSpeed || Number(match) >= 30));
        bool fastBoots = magic && supportedBootSpeed &&
            !lines.Any(x => x.Contains("maximum Life", StringComparison.OrdinalIgnoreCase));
        bool skillAmulet = magic && itemClass == "Amulet" && itemLevel >= 82 &&
            lines.Any(x => Skills().Match(x) is { Success: true } match && Number(match) >= 3) &&
            !lines.Any(x => x.Contains("maximum Life", StringComparison.OrdinalIgnoreCase));
        bool IsSupportedResistance(string line)
        {
            var match = Resistance().Match(line);
            if (!match.Success || match.Groups[2].Value.Equals("Chaos", StringComparison.OrdinalIgnoreCase))
                return false;
            if (itemLevel >= 82) return Number(match) >= 36;
            var tier = BestElementalResistanceTier(match.Groups[2].Value, itemLevel);
            return tier.HasValue && Number(match) >= tier.Value.Minimum && Number(match) <= tier.Value.Maximum;
        }
        bool resistanceBase = itemClass is "Body Armour" or "Helmet" or "Gloves" or "Belt" or "Shield" or "Buckler" ||
            (itemLevel < 82 && itemClass is "Amulet" or "Ring");
        bool hasSupportedResistance = resistanceBase && lines.Any(IsSupportedResistance);
        bool resistanceGear = magic && hasSupportedResistance &&
            !lines.Any(x => x.Contains("maximum Life", StringComparison.OrdinalIgnoreCase));
        bool rareWeapon = !magic && physicalWeapon &&
            lines.Any(x => FlatPhysical().IsMatch(x)) &&
            !lines.Any(x => AttackSkills().IsMatch(x));
        bool missingWeaponSpeed = !lines.Any(x => AttackSpeed().IsMatch(x));
        bool missingWeaponFlat = !lines.Any(x => FlatPhysical().IsMatch(x));
        bool magicWeapon = magic && physicalWeapon && (missingWeaponSpeed || missingWeaponFlat);
        bool missingSpellDamage = !lines.Any(x => x.Contains("Spell Damage", StringComparison.OrdinalIgnoreCase));
        bool missingCastSpeed = !lines.Any(x => x.Contains("Cast Speed", StringComparison.OrdinalIgnoreCase));
        wand &= missingSpellDamage || missingCastSpeed;
        bool rareLifeGear = !magic && lines.Any(x => Life().IsMatch(x)) &&
            (supportedBootSpeed ||
             (itemClass == "Amulet" && itemLevel >= 82 &&
              lines.Any(x => Skills().Match(x) is { Success: true } match && Number(match) >= 3)) ||
             hasSupportedResistance);
        bool rareWand = !magic && itemClass == "Wand" && itemLevel >= 80 &&
            lines.Any(IsStrongWandSkill) && (!missingSpellDamage || !missingCastSpeed);
        bool rareEarlyBoots = !magic && supportedBootSpeed && itemLevel < 65;
        bool rareEarlyResistance = !magic && itemLevel < 82 && hasSupportedResistance;
        bool rareEarlyWeapon = !magic && (levellingPhysical || levellingWand);
        bool rarePhysicalFollowup = !magic && physicalWeapon && !rareWeapon &&
            (!missingWeaponSpeed || !missingWeaponFlat);
        bool rareFollowup = rareLifeGear || rareEarlyBoots || rareEarlyResistance || rareEarlyWeapon || rareWand || rarePhysicalFollowup;
        if (!fastBoots && !skillAmulet && !resistanceGear && !rareWeapon && !magicWeapon && !wand &&
            !(magic && (levellingPhysical || levellingWand)) && !rareFollowup)
            return new(false, []);
        CraftingAdvice Unavailable(string text) => new(false, [new(text, InsightTone.Warning)]);
        if (canCraft == false) return Unavailable("Crafting restricted: item is corrupted or mirrored.");
        if (!canCraft.HasValue) return Unavailable("Crafting status unavailable; check corruption and mirrored status.");
        if ((rareWeapon || magicWeapon || rarePhysicalFollowup) && !IsStrongPhysicalBase(baseStats))
            return Unavailable("Crafting base unavailable or too weak; check the weapon's base damage.");
        int limit = magic ? 1 : 3;
        if (sides == null || sides.Count != mods.Count || sides.Count == 0 ||
            sides.Any(x => !x.HasValue) || mods.Any(m => string.IsNullOrWhiteSpace(m.Text) ||
                m.Text.Contains("<unknown", StringComparison.OrdinalIgnoreCase)) ||
            sides.Count(x => x == CraftAffix.Prefix) > limit || sides.Count(x => x == CraftAffix.Suffix) > limit)
            return Unavailable("Crafting details unavailable; verify all affixes in the advanced description.");
        bool HasSide(Regex expression, CraftAffix side, int minimum) =>
            mods.Select((mod, i) => (mod, i)).Any(x => sides[x.i] == side &&
                Normalize(x.mod.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Any(line => expression.Match(line.Trim()) is { Success: true } match && Number(match) >= minimum));
        bool HasElementalResistanceSuffix() =>
            mods.Select((mod, i) => (mod, i)).Any(x => sides[x.i] == CraftAffix.Suffix &&
                Normalize(x.mod.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Any(line => IsSupportedResistance(line.Trim())));
        bool HasWandSkillPrefix() =>
            mods.Select((mod, i) => (mod, i)).Any(x => sides[x.i] == CraftAffix.Prefix &&
                Normalize(x.mod.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Any(line => IsStrongWandSkill(line.Trim())));
        bool HasLevellingPrefix(Func<Modifier, int?, bool> predicate) =>
            mods.Select((mod, i) => (mod, i)).Any(x => sides[x.i] == CraftAffix.Prefix && predicate(x.mod, itemLevel));
        if ((fastBoots && !HasSide(Movement(), CraftAffix.Prefix, Math.Min(bestBootSpeed, 30))) ||
            (skillAmulet && !HasSide(Skills(), CraftAffix.Suffix, 3)) ||
            (resistanceGear && !HasElementalResistanceSuffix()) ||
            (wand && !HasWandSkillPrefix()) ||
            ((rareWeapon || magicWeapon) && !HasSide(Physical(), CraftAffix.Prefix, 140)) ||
            (rareWeapon && !HasSide(FlatPhysical(), CraftAffix.Prefix, 1)) ||
            (rarePhysicalFollowup && !HasSide(Physical(), CraftAffix.Prefix, 140)) ||
            (rareWand && !HasWandSkillPrefix()) ||
            (levellingPhysical && !HasLevellingPrefix(IsTopLevellingPhysical)) ||
            (levellingWand && !HasLevellingPrefix(IsTopLevellingWandSkill)) ||
            (rareEarlyBoots && !HasSide(Movement(), CraftAffix.Prefix, Math.Min(bestBootSpeed, 30))) ||
            (rareEarlyResistance && !HasElementalResistanceSuffix()) ||
            (rareLifeGear && (!HasSide(Life(), CraftAffix.Prefix, 1) ||
                (itemClass == "Boots" && !HasSide(Movement(), CraftAffix.Prefix, Math.Min(bestBootSpeed, 30))) ||
                (itemClass == "Amulet" && !hasSupportedResistance && !HasSide(Skills(), CraftAffix.Suffix, 3)) ||
                (itemClass != "Boots" && hasSupportedResistance && !HasElementalResistanceSuffix()))))
            return Unavailable("Crafting details unavailable; verify affix types in the advanced description.");

        var result = new List<InsightLine>();
        if ((fastBoots || resistanceGear) && itemLevel < 82)
        {
            result.Add(new(fastBoots
                ? $"Movement speed is at or near the supported top roll for item level {itemLevel}; compare the base and your current boots."
                : $"An elemental resistance is in the top ordinary tier for item level {itemLevel}; compare this item with your current gear.", InsightTone.Heading));
            if (sides.Count == 1)
                result.Add(new("Optional: an Orb of Augmentation adds one random modifier to this one-mod magic item.", InsightTone.Note));
            result.Add(new("Optional: a Regal Orb makes it rare and adds a random modifier; existing modifiers remain.", InsightTone.Heading));
            bool jewellery = itemClass is "Amulet" or "Ring";
            bool smallerLife = jewellery || itemClass is "Boots" or "Gloves";
            if (itemClass != "Ring" && itemLevel >= (smallerLife ? 36 : 43))
                result.Add(new($"Alternative: Greater Essence of the Body adds {(smallerLife ? "100-119" : "120-139")} life; check eligibility, resulting level requirement and cost.", InsightTone.Note));
            else if (itemLevel >= (smallerLife ? 30 : 36))
                result.Add(new($"Alternative: Essence of the Body adds {(smallerLife ? "80-99" : "100-119")} life; check eligibility, resulting level requirement and cost.", InsightTone.Note));
            else if (itemLevel >= (jewellery ? 4 : 12))
                result.Add(new($"Alternative: Lesser Essence of the Body adds {(jewellery ? "20-29" : "30-39")} life; check eligibility, resulting level requirement and cost.", InsightTone.Note));
            result.Add(new("After upgrading, recheck the rolls and any open affixes before spending more.", InsightTone.Warning));
        }
        else if (magic && (levellingPhysical || levellingWand))
        {
            result.Add(new(levellingWand
                ? "This wand has a top available spell-skill level roll; check that it applies to your skills."
                : "This weapon has a top available physical-damage tier; compare its base damage and speed with your current weapon.", InsightTone.Heading));
            if (sides.Count == 1)
                result.Add(new("Optional: an Orb of Augmentation adds one random modifier to this one-mod magic item.", InsightTone.Note));
            result.Add(new("Optional: a Regal Orb makes it rare and adds a random modifier; existing modifiers remain.", InsightTone.Heading));
            if (levellingWand && missingSpellDamage && itemLevel >= 6)
                result.Add(new("Alternative: Lesser Essence of Sorcery adds 24-26% more spell damage; check eligibility, resulting level requirement and cost.", InsightTone.Note));
            if (levellingWand && missingCastSpeed && itemLevel >= 12)
                result.Add(new("Alternative: Lesser Essence of Alacrity adds 13-15% cast speed; check eligibility, resulting level requirement and cost.", InsightTone.Note));
            if (levellingPhysical && missingWeaponFlat && itemLevel >= 6)
            {
                bool twoHanded = itemClass is "Two Hand Sword" or "Two Hand Axe" or "Two Hand Mace" or "Warstaff" or "Talisman" or "Crossbow";
                result.Add(new($"Alternative: Lesser Essence of Abrasion adds {(twoHanded ? "5-8 to 9-14" : "4-6 to 7-11")} physical damage; check eligibility, resulting level requirement and cost.", InsightTone.Note));
            }
            if (levellingPhysical && missingWeaponSpeed && itemLevel >= (itemClass is "Bow" or "Crossbow" ? 8 : 17))
                result.Add(new($"Alternative: Lesser Essence of Haste adds {(itemClass is "Bow" or "Crossbow" ? "8-10%" : "11-13%")} attack speed; check eligibility, resulting level requirement and cost.", InsightTone.Note));
            result.Add(new("Choose at most one essence; recheck the rare item before spending more.", InsightTone.Warning));
        }
        else if (fastBoots || skillAmulet || resistanceGear)
        {
            string life = itemClass == "Gloves" || fastBoots || skillAmulet ? "100-119" : "120-139";
            result.Add(new($"Step 1: Greater Essence of the Body adds {life} life when upgrading an eligible magic item to rare.", InsightTone.Heading));
            result.Add(new("Step 2: Recheck the rare item; if ordinary affix space remains, an Exalted Orb can add a random modifier.", InsightTone.Note));
        }
        else if (magicWeapon)
        {
            if (missingWeaponFlat)
                result.Add(new("Greater Essence of Abrasion: adds 21-32 to 36-54 physical damage on an eligible magic weapon.", InsightTone.Heading));
            if (missingWeaponSpeed)
                result.Add(new("Greater Essence of Haste: 23-25% attack speed when upgrading an eligible magic weapon to rare.", InsightTone.Heading));
            result.Add(new("Choose one essence: a crafted modifier can prevent a later Perfect Essence; verify the item first.", InsightTone.Warning));
        }
        else if (wand)
        {
            if (missingSpellDamage)
                result.Add(new("Greater Essence of Sorcery: 42-46% more spell damage on an eligible magic wand.", InsightTone.Heading));
            if (missingCastSpeed)
                result.Add(new("Greater Essence of Alacrity: 22-24% cast speed on an eligible magic wand.", InsightTone.Heading));
            result.Add(new("Choose one essence; verify the spell type, modifier groups and later crafting plans.", InsightTone.Warning));
        }
        else if (rareWeapon)
        {
            result.Add(new("Perfect Essence of Battle: +3 attack skills; removes a random modifier.", InsightTone.Loss));
            if (sides.Any(x => x == CraftAffix.Suffix))
                result.Add(new("Omen of Dextral Crystallisation limits removal to a suffix, protecting the recognized physical prefixes; a valuable suffix can still be lost.", InsightTone.Warning));
            result.Add(new("Abyss bones can remove a modifier on a full item; verify desecration eligibility.", InsightTone.Loss));
            result.Add(new("Homogenising Exaltation uses an existing modifier type, not a chosen result; check tags and eligibility.", InsightTone.Note));
        }
        else if (rareFollowup)
        {
            int prefixes = sides.Count(x => x == CraftAffix.Prefix);
            int suffixes = sides.Count(x => x == CraftAffix.Suffix);
            result.Add(new("Possible next stage: this rare item matches a supported starting combination; its craft history is unknown.", InsightTone.Heading));
            result.Add(new("First check the current rolls, item value and your budget before spending more.", InsightTone.Note));
            if (prefixes < 3 || suffixes < 3)
            {
                string available = prefixes == 3 ? "Only ordinary suffix slots appear open."
                    : suffixes == 3 ? "Only ordinary prefix slots appear open."
                    : "Ordinary prefix and suffix slots appear open.";
                result.Add(new($"Optional next step: an Exalted Orb adds a random modifier. {available}", InsightTone.Heading));
                result.Add(new("The modifier and tier are random; do not assume a desired resistance or other result. Recheck after each use.", InsightTone.Warning));
                result.Add(new("Active Omens can change the outcome; check them and item eligibility before using currency.", InsightTone.Warning));
            }
            else
            {
                result.Add(new("Ordinary affix slots appear full; an Exalted Orb cannot add another modifier.", InsightTone.Note));
                result.Add(new("An Orb of Annulment removes a random modifier, including a valuable one; stopping or selling may be safer.", InsightTone.Loss));
            }
        }
        if (!rareFollowup)
            result.Add(new("Check for an existing crafted modifier; it can prevent an essence from being used.", InsightTone.Warning));
        if (ArmourBaseDefences(baseTags) is { } defences)
            result.Add(new($"Base defences: {defences}. Random defensive rolls depend on the base and modifier groups.", InsightTone.Note));
        result.AddRange(CraftAffixOverview(magic, sides).Select(text => new InsightLine(text, InsightTone.Note)));
        result.Add(new("Check affix groups, special mods, equip requirements, base value and currency cost first; no profit is guaranteed.", InsightTone.Warning));
        return new(true, result);
    }
}
