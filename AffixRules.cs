using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AffixStars;

public static partial class AffixRules
{
    public enum Profile { LeagueStart, Levelling, Endgame, UberEndgame }
    public readonly record struct Modifier(string Text, int Level, bool WeaponLocal = false);
    public readonly record struct BaseStats(int Armour, int DamageMin, int DamageMax, int AttackTime, int? Quality);
    public sealed record Evaluation(int Stars, IReadOnlyList<string> Reasons, string NotFlaggedReason = null);

    private static readonly HashSet<string> Gear = new(StringComparer.Ordinal)
    {
        "Body Armour", "Helmet", "Gloves", "Boots", "Belt", "Ring", "Amulet", "Shield", "Buckler"
    };

    public static string NormalizeItemClass(string itemClass) => itemClass switch
    {
        "TowerShield" or "CrestShield" or "Targe" => "Shield",
        _ => itemClass
    };

    public static Profile EffectiveProfile(Profile selected, int? characterLevel, bool autoLevelling) =>
        autoLevelling && selected == Profile.Endgame && characterLevel is >= 1 and <= 80
            ? Profile.Levelling : selected;

    public static (int Minimum, int Maximum)? BestElementalResistanceTier(string element, int? itemLevel)
    {
        if (itemLevel is not >= 1) return null;
        int first = element?.ToLowerInvariant() switch
        {
            "fire" => 12,
            "lightning" => 13,
            "cold" => 14,
            _ => 0
        };
        if (first == 0) return null;
        int tier = itemLevel >= 82 ? 7 : itemLevel >= 71 ? 6 : itemLevel >= 60 ? 5 :
            itemLevel >= first + 36 ? 4 : itemLevel >= first + 24 ? 3 :
            itemLevel >= first + 12 ? 2 : itemLevel >= first ? 1 : 0;
        return (6 + tier * 5, 10 + tier * 5);
    }

    private static string ArmourBaseTag(IReadOnlyCollection<string> tags)
    {
        if (tags == null) return null;
        var known = tags.Where(tag => tag is "str_armour" or "dex_armour" or "int_armour" or
            "str_dex_armour" or "str_int_armour" or "dex_int_armour" or "str_dex_int_armour")
            .Distinct(StringComparer.Ordinal).ToArray();
        return known.Length == 1 ? known[0] : null;
    }

    public static string ArmourBaseDefences(IReadOnlyCollection<string> tags) => ArmourBaseTag(tags) switch
    {
        "str_armour" => "Armour",
        "dex_armour" => "Evasion",
        "int_armour" => "Energy Shield",
        "str_dex_armour" => "Armour and Evasion",
        "str_int_armour" => "Armour and Energy Shield",
        "dex_int_armour" => "Evasion and Energy Shield",
        "str_dex_int_armour" => "Armour, Evasion and Energy Shield",
        _ => null
    };

    private static string LevellingDefencePrefix(string itemClass, IReadOnlyCollection<string> tags,
        int? itemLevel, IReadOnlyList<Modifier> mods)
    {
        if (itemClass is not ("Body Armour" or "Helmet" or "Gloves" or "Boots") || itemLevel is not >= 2)
            return null;
        string tag = ArmourBaseTag(tags);
        string expected = tag switch
        {
            "str_armour" => "Armour",
            "dex_armour" => "Evasion Rating",
            "int_armour" => "Energy Shield",
            "str_dex_armour" => "Armour and Evasion",
            "str_int_armour" => "Armour and Energy Shield",
            "dex_int_armour" => "Evasion and Energy Shield",
            "str_dex_int_armour" => "Armour, Evasion and Energy Shield",
            _ => null
        };
        if (expected == null) return null;
        int tierLevel = itemLevel >= 75 && itemClass == "Body Armour" ? 75 :
            itemLevel >= 65 ? 65 : itemLevel >= 60 ? 60 : itemLevel >= 54 ? 54 :
            itemLevel >= 46 ? 46 : itemLevel >= (tag == "str_armour" ? 35 : 33)
                ? (tag == "str_armour" ? 35 : 33) : itemLevel >= 16 ? 16 : 2;
        var (min, max) = tierLevel switch
        {
            75 => (101, 110), 65 => (92, 100), 60 => (80, 91), 54 => (68, 79),
            46 => (56, 67), 35 or 33 => (43, 55), 16 => (27, 42), _ => (15, 26)
        };
        foreach (var mod in mods)
        {
            if (mod.Level != tierLevel || string.IsNullOrWhiteSpace(mod.Text)) continue;
            string line = Normalize(mod.Text);
            var match = SwapDefencePercent().Match(line);
            if (match.Success && match.Groups[2].Value.Equals("increased", StringComparison.OrdinalIgnoreCase) &&
                match.Groups[3].Value.Equals(expected, StringComparison.OrdinalIgnoreCase) &&
                Number(match) >= min && Number(match) <= max)
                return line;
        }
        return null;
    }

    [GeneratedRegex(@"^Gain Deflection Rating equal to (\d+)% of Evasion Rating$", RegexOptions.IgnoreCase)]
    private static partial Regex EvasionDeflection();

    [GeneratedRegex(@"^(\d+)% increased Energy Shield Recharge Rate$", RegexOptions.IgnoreCase)]
    private static partial Regex EnergyShieldRecharge();

    private static string LevellingBootDefenceSuffix(IReadOnlyCollection<string> tags, int? itemLevel,
        IReadOnlyList<Modifier> mods)
    {
        string tag = ArmourBaseTag(tags);
        if (tag == null || itemLevel is not >= 1) return null;
        int tierLevel = itemLevel >= 66 ? 66 : itemLevel >= 48 ? 48 :
            itemLevel >= 36 ? 36 : itemLevel >= 16 ? 16 : 1;
        bool armour = tag is "str_armour" or "str_dex_armour" or "str_int_armour" or "str_dex_int_armour";
        bool evasion = tag is "dex_armour" or "str_dex_armour" or "dex_int_armour" or "str_dex_int_armour";
        bool energyShield = tag is "int_armour" or "str_int_armour" or "dex_int_armour" or "str_dex_int_armour";
        var (armourMin, armourMax) = tierLevel switch
        {
            66 => (38, 43), 48 => (32, 37), 36 => (26, 31), 16 => (20, 25), _ => (14, 19)
        };
        var (evasionMin, evasionMax) = tierLevel switch
        {
            66 => (21, 23), 48 => (18, 20), 36 => (15, 17), 16 => (12, 14), _ => (8, 11)
        };
        foreach (var mod in mods)
        {
            if (mod.Level != tierLevel || string.IsNullOrWhiteSpace(mod.Text)) continue;
            string line = Normalize(mod.Text);
            var a = ArmourElemental().Match(line);
            var e = EvasionDeflection().Match(line);
            var s = EnergyShieldRecharge().Match(line);
            if ((armour && a.Success && Number(a) >= armourMin && Number(a) <= armourMax) ||
                (evasion && e.Success && Number(e) >= evasionMin && Number(e) <= evasionMax) ||
                (energyShield && tierLevel >= 48 && s.Success &&
                 Number(s) >= (tierLevel == 66 ? 20 : 16) && Number(s) <= (tierLevel == 66 ? 23 : 19)))
                return line;
        }
        return null;
    }

    public static bool TryTranslateStatlessMod(string name, int? statCount, int? valueCount, out string text)
    {
        text = null;
        if (name != "BucklerImplicitDisplayParry1" || statCount != 0 || valueCount != 0)
            return false;
        text = "Grants Skill: Parry";
        return true;
    }

    public static bool TryTranslateKnownStat(string key, IReadOnlyList<int> values, out string text)
    {
        text = null;
        if (key is "base_life_leech_amount_+%" or "elemental_damage_+%" &&
            values is { Count: 1 } && values[0] is > 0 and <= 1000)
        {
            text = key == "base_life_leech_amount_+%"
                ? $"{values[0]}% increased amount of Life Leeched"
                : $"{values[0]}% increased Elemental Damage";
            return true;
        }
        if (key is not ("attack_skill_gem_level_+" or "armour_%_applies_to_fire_cold_lightning_damage" or
            "pinned_consumptions_+_vs_rare_or_unique_enemies" or "stun_threshold_+%" or
            "local_hit_damage_stun_multiplier_+%" or "charm_duration_+%" or "local_charm_slots" or
            "global_armour_evasion_energy_shield_+%" or "local_weapon_purifies_corpse_on_killing_blow_chance_%" or
            "local_physical_damage_+%" or "recover_%_maximum_life_on_kill" or
            "recover_%_maximum_mana_on_kill" or "local_unique_greentusk" or
            "flask_charges_gained_+%" or "skill_speed_+%" or
            "non_skill_base_all_damage_%_to_gain_as_fire_with_attacks" or
            "unique_goldshaper_apply_molten_gold_on_hit_if_heavy_stunned_an_enemy_in_past_10_seconds" or
            "slams_create_jagged_ground_chance_%"))
            return false;
        if (values is not { Count: 1 }) return true;
        string value = values[0] >= 0 ? $"+{values[0]}" : values[0].ToString();
        int amount = values[0];
        text = key switch
        {
            "attack_skill_gem_level_+" => $"{value} to Level of all Attack Skills",
            "armour_%_applies_to_fire_cold_lightning_damage" => $"{value}% of Armour also applies to Elemental Damage",
            "pinned_consumptions_+_vs_rare_or_unique_enemies" when amount == 1 =>
                "Pinned you inflict on Rare or Unique targets can be Consumed +1 time before being removed",
            "stun_threshold_+%" when amount is > 0 and <= 1000 => $"{amount}% increased Stun Threshold",
            "local_hit_damage_stun_multiplier_+%" when amount is > 0 and <= 1000 => $"Causes {amount}% increased Stun Buildup",
            "charm_duration_+%" when amount is > 0 and <= 1000 => $"{amount}% increased Charm Effect Duration",
            "local_charm_slots" when amount is 1 or 2 => $"Has {amount} Charm Slot{(amount == 1 ? "" : "s")}",
            "global_armour_evasion_energy_shield_+%" when amount is > 0 and <= 1000 =>
                $"{amount}% increased Global Armour, Evasion and Energy Shield",
            "local_weapon_purifies_corpse_on_killing_blow_chance_%" when amount == 100 => "Purifies on Killing Blow",
            "local_physical_damage_+%" when amount is > 0 and <= 1000 => $"{amount}% increased Physical Damage",
            "recover_%_maximum_life_on_kill" when amount == -1 => "Lose 1% of maximum Life on Kill",
            "recover_%_maximum_mana_on_kill" when amount == -1 => "Lose 1% of maximum Mana on Kill",
            "flask_charges_gained_+%" when amount == 27 => "27% increased Flask Charges gained",
            "skill_speed_+%" when amount == 10 => "10% increased Skill Speed",
            "local_unique_greentusk" when amount == 1 =>
                "Engage applies Parried on Hit while in Off-hand\n" +
                "Hits do not remove the Parried Debuff while in your Main Hand\n" +
                "All Hits count as Consuming the Parried Debuff while in your Main Hand",
            "non_skill_base_all_damage_%_to_gain_as_fire_with_attacks" when amount is >= 10 and <= 20 =>
                $"Attacks Gain {amount}% of Damage as Extra Fire Damage",
            "unique_goldshaper_apply_molten_gold_on_hit_if_heavy_stunned_an_enemy_in_past_10_seconds" when amount == 1 =>
                "Inflicts Molten Gold on Hit if you have Heavy Stunned a target in the past 10 seconds",
            "slams_create_jagged_ground_chance_%" when amount == 25 =>
                "25% chance for Slam Skills to create Jagged Ground",
            _ => null
        };
        return true;
    }

    [GeneratedRegex(@"^\+(\d+) to maximum Life$", RegexOptions.IgnoreCase)]
    private static partial Regex Life();

    [GeneratedRegex(@"^\+(\d+) to maximum Mana$", RegexOptions.IgnoreCase)]
    private static partial Regex Mana();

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

    [GeneratedRegex(@"^(\d+)% increased Armour$", RegexOptions.IgnoreCase)]
    private static partial Regex IncreasedArmour();

    [GeneratedRegex(@"^\+(\d+) to Armour$", RegexOptions.IgnoreCase)]
    private static partial Regex FlatArmour();

    [GeneratedRegex(@"^\+(\d+) to Strength$", RegexOptions.IgnoreCase)]
    private static partial Regex Strength();

    [GeneratedRegex(@"^\+(\d+) to Level of all Attack Skills$", RegexOptions.IgnoreCase)]
    private static partial Regex AttackSkills();

    [GeneratedRegex(@"\[([^\[\]|]+)(?:\|([^\[\]]+))?\]")]
    private static partial Regex StatLink();

    [GeneratedRegex(@"(?m)^<unknown LocalPhysicalDamagePct:(\d+)>\r?$", RegexOptions.IgnoreCase)]
    private static partial Regex UnknownLocalPhysical();

    private static string Normalize(string text)
    {
        text = StatLink().Replace(text, match => match.Groups[2].Success ? match.Groups[2].Value : match.Groups[1].Value).Trim();
        return UnknownLocalPhysical().Replace(text, "$1% increased Physical Damage");
    }

    public static string Match(string itemClass, string text, int modLevel)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        itemClass = NormalizeItemClass(itemClass);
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

    public static int Score(string itemClass, bool isMagic, IEnumerable<Modifier> mods, BaseStats? baseStats = null,
        int? itemLevel = null, int? requiredLevel = null, Profile profile = Profile.Endgame) =>
        Evaluate(itemClass, isMagic, mods, baseStats, itemLevel, requiredLevel, profile).Stars;

    public static Evaluation Evaluate(string itemClass, bool isMagic, IEnumerable<Modifier> mods, BaseStats? baseStats = null,
        int? itemLevel = null, int? requiredLevel = null, Profile profile = Profile.Endgame,
        bool? canCraft = null, IReadOnlyList<CraftAffix?> affixSides = null,
        IReadOnlyCollection<string> baseTags = null)
    {
        itemClass = NormalizeItemClass(itemClass);
        if (itemClass is "Jewel" or "Time-Lost Jewel")
            return EvaluateJewel(itemClass == "Time-Lost Jewel", isMagic, mods, profile);

        var modifiers = mods.ToArray();
        var useful = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var premium = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var recognised = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var reasons = new List<string>();
        bool magicAnchor = false;
        bool topAmuletSkills = false;
        bool topSpirit = false;
        bool highElementalArmour = false;
        bool goodElementalResistance = false;
        bool goodAttackSkills = false;
        bool strongLife = false;
        bool magicSwordPhysical = false;
        string attackSkillsText = null;
        var helmetHybrids = new List<string>();
        int elementalArmourPercent = 0;
        var armourSupport = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var bootResistances = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var strongResistances = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var resistanceValues = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int movementSpeed = 0, flatArmour = 0, increasedArmour = 0;
        int flatDamageMin = 0, flatDamageMax = 0, increasedPhysical = 0, attackSpeed = 0, lifeValue = 0, meleeSkillLevels = 0;
        foreach (var mod in modifiers)
        {
            if (string.IsNullOrWhiteSpace(mod.Text)) continue;
            string text = Normalize(mod.Text);
            int hybridArmour = 0, hybridLife = 0, hybridMana = 0;
            foreach (var rawLine in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();
                var armour = FlatArmour().Match(line);
                var armourPercent = IncreasedArmour().Match(line);
                var elementalArmour = ArmourElemental().Match(line);
                var life = Life().Match(line);
                var mana = Mana().Match(line);
                var strength = Strength().Match(line);
                var resist = Resistance().Match(line);
                var movement = Movement().Match(line);
                var physical = Physical().Match(line);
                var flat = FlatPhysical().Match(line);
                var speed = AttackSpeed().Match(line);
                var skills = AttackSkills().Match(line);
                var meleeSkills = Skills().Match(line);
                if (armour.Success) flatArmour += Number(armour);
                if (armourPercent.Success)
                {
                    increasedArmour += Number(armourPercent);
                    hybridArmour = Number(armourPercent);
                }
                if (elementalArmour.Success && Number(elementalArmour) >= 38)
                {
                    highElementalArmour = true;
                    elementalArmourPercent = Math.Max(elementalArmourPercent, Number(elementalArmour));
                }
                if (life.Success && Number(life) >= 100) armourSupport.Add("life");
                if (life.Success && Number(life) >= StrongLifeMinimum(itemClass)) strongLife = true;
                if (life.Success) lifeValue = Math.Max(lifeValue, Number(life));
                if (life.Success) hybridLife = Number(life);
                if (mana.Success) hybridMana = Number(mana);
                if (strength.Success && Number(strength) >= 25) armourSupport.Add("strength");
                if (resist.Success)
                {
                    bool chaos = resist.Groups[2].Value.Equals("Chaos", StringComparison.OrdinalIgnoreCase);
                    string element = resist.Groups[2].Value;
                    resistanceValues[element] = Math.Max(resistanceValues.GetValueOrDefault(element), Number(resist));
                    if (Number(resist) >= (chaos ? 16 : 31)) armourSupport.Add(element);
                    if (Number(resist) >= (chaos ? 16 : 36)) bootResistances.Add(element);
                    if (Number(resist) >= (chaos ? 20 : 36)) strongResistances.Add(element);
                    if (!chaos && Number(resist) >= 36) goodElementalResistance = true;
                }
                if (movement.Success) movementSpeed = Math.Max(movementSpeed, Number(movement));
                if (physical.Success) increasedPhysical += Number(physical);
                if (physical.Success && ((Number(physical) is >= 140 and <= 154 && mod.Level == 60) ||
                                         (Number(physical) is >= 155 and <= 169 && mod.Level == 75) ||
                                         (Number(physical) is >= 170 and <= 179 && mod.Level == 82)))
                    magicSwordPhysical = true;
                if (flat.Success)
                {
                    flatDamageMin += Number(flat);
                    flatDamageMax += int.Parse(flat.Groups[2].Value);
                }
                if (speed.Success) attackSpeed += Number(speed);
                if (skills.Success && Number(skills) >= 3)
                {
                    goodAttackSkills = true;
                    attackSkillsText = line;
                }
                if (meleeSkills.Success && meleeSkills.Groups[2].Value.Equals("Melee", StringComparison.OrdinalIgnoreCase) &&
                    ((Number(meleeSkills) == 4 && mod.Level == 55) || (Number(meleeSkills) == 5 && mod.Level == 81)))
                {
                    goodAttackSkills = true;
                    attackSkillsText = line;
                }
                if (meleeSkills.Success && meleeSkills.Groups[2].Value.Equals("Melee", StringComparison.OrdinalIgnoreCase))
                    meleeSkillLevels = Math.Max(meleeSkillLevels, Number(meleeSkills));
            }
            if (itemClass == "Helmet" &&
                ((mod.Level == 78 && hybridArmour is >= 39 and <= 42 &&
                  (hybridLife is >= 42 and <= 49 || hybridMana is >= 33 and <= 39)) ||
                 (mod.Level == 60 && hybridArmour is >= 33 and <= 38 &&
                  (hybridLife is >= 33 and <= 41 || hybridMana is >= 27 and <= 32))))
                helmetHybrids.Add(text.Replace('\n', ';').Replace("\r", ""));
            string match = Match(itemClass, text, mod.Level);
            string key = SupportKey(itemClass, text);
            if (itemClass == "Amulet" && match != null && Skills().IsMatch(text))
                key = "amulet skills";
            if (key == null && match != null) key = match;
            if (key == null) continue;

            useful.Add(key);
            if (match == null)
            {
                recognised.TryAdd(key, $"{text} (supporting roll)");
                continue;
            }
            recognised[key] = $"{text} ({match})";
            premium.Add(key);
            if (key is "life" or "movement" || (itemClass == "Amulet" && match.Contains("skills", StringComparison.OrdinalIgnoreCase)))
                magicAnchor = true;
            if (itemClass == "Amulet" && match.EndsWith("skills (T1)", StringComparison.OrdinalIgnoreCase))
                topAmuletSkills = true;
            if (match == "T1 spirit") topSpirit = true;
        }

        int specialised = 0;
        if (isMagic && itemClass == "Boots" && itemLevel >= 82 && canCraft == true &&
            IsFastBootCraftBase(modifiers, affixSides))
        {
            specialised = 1;
            reasons.Add("Crafting base: 30% movement speed and a strong resistance on item level 82+ boots.");
            reasons.Add("Check the base and price before crafting; further rolls are random.");
        }
        if (isMagic && itemClass == "Two Hand Sword" && itemLevel >= 82 && canCraft == true && magicSwordPhysical &&
            IsStrongPhysicalBase(baseStats))
        {
            specialised = 1;
            var sword = baseStats.Value;
            double baseDps = (sword.DamageMin + sword.DamageMax) / 2.0 * 1000 / sword.AttackTime;
            reasons.Add($"Crafting base: item level {itemLevel}, {increasedPhysical}% physical, {baseDps:0} base physical DPS.");
        }
        if (!isMagic && Gear.Contains(itemClass) && strongLife && goodElementalResistance &&
            strongResistances.Count >= 2 && (itemClass != "Boots" || movementSpeed >= 30))
        {
            specialised = 1;
            reasons.Add("Strong life and two different strong resistances.");
            if (itemClass == "Boots") reasons.Add($"{movementSpeed}% movement speed.");
        }
        if (!isMagic && itemClass == "Helmet" && premium.Contains("life") &&
            premium.Contains("T1 armour applies to elemental damage") && helmetHybrids.Count > 0)
        {
            specialised = 1;
            reasons.Add("T1 life and armour applies to elemental damage, with strong local hybrid armour.");
            foreach (var hybrid in helmetHybrids) reasons.Add($"{hybrid} (supporting hybrid modifier)");
        }
        if (!isMagic && baseStats is { Quality: >= 0 and <= 50 } stats)
        {
            double quality = 1 + stats.Quality.Value / 100.0;
            double estimatedArmour = (stats.Armour + flatArmour) * (1 + increasedArmour / 100.0) * quality;
            if (itemClass == "Body Armour" && stats.Armour is > 0 and < 10000 &&
                highElementalArmour && armourSupport.Count >= 2 && estimatedArmour >= 1500)
            {
                specialised = 1;
                reasons.Add($"About {estimatedArmour:0} armour; {elementalArmourPercent}% also applies to elemental damage.");
                reasons.Add($"Supporting stats: {string.Join(", ", armourSupport)}.");
            }
            double physicalDps = ((stats.DamageMin + flatDamageMin + stats.DamageMax + flatDamageMax) / 2.0) *
                (1 + increasedPhysical / 100.0) * quality * (stats.AttackTime > 0 ? 1000.0 / stats.AttackTime : 0) * (1 + attackSpeed / 100.0);
            if (itemClass == "Two Hand Sword" && stats.DamageMin > 0 && stats.DamageMax >= stats.DamageMin &&
                stats.DamageMax < 10000 && stats.AttackTime is >= 100 and <= 5000 && goodAttackSkills &&
                physicalDps >= 450)
            {
                specialised = 1;
                reasons.Add($"About {physicalDps:0} physical DPS before runes, with {attackSkillsText}.");
            }
        }

        int stars;
        if (premium.Count == 0) stars = specialised;
        else if (isMagic) stars = Math.Max(specialised, magicAnchor || useful.Count >= 2 ? Math.Min(premium.Count, 2) : 0);
        else if (topAmuletSkills && topSpirit && useful.Count == 2) stars = 1;
        else if (itemClass == "Boots" && movementSpeed is >= 25 and < 30 &&
                 premium.Contains("life") && goodElementalResistance && bootResistances.Count >= 2)
        {
            stars = 1;
            reasons.Add($"{movementSpeed}% movement, T1 life and two strong resistances.");
        }
        else if (useful.Count < 3 || (itemClass == "Boots" && !useful.Contains("movement"))) stars = specialised;
        else if (itemClass == "Boots" && useful.Count < 4) stars = 1;
        else stars = Math.Min(premium.Count, 3);

        if (profile is Profile.Levelling or Profile.LeagueStart && requiredLevel is >= 0 and <= 65)
        {
            bool leagueStart = profile == Profile.LeagueStart;
            int lifeMin = requiredLevel <= 25 ? 20 : requiredLevel <= 45 ? 40 : 60;
            int resistanceMin = requiredLevel <= 25 ? 11 : requiredLevel <= 45 ? 16 : 21;
            int movementMin = requiredLevel <= 15 ? 10 : requiredLevel < 50 ? 15 : 25;
            int physicalMin = requiredLevel <= 25 ? 50 : requiredLevel <= 45 ? 85 : 110;
            int speedMin = requiredLevel <= 25 ? 8 : requiredLevel <= 45 ? 11 : 14;
            if (leagueStart)
            {
                lifeMin += 10;
                resistanceMin += 5;
                movementMin += 5;
                physicalMin += 15;
            }
            if (itemLevel is >= 1)
            {
                int availableLife = itemLevel < 6 ? 10 : itemLevel < 16 ? 20 : itemLevel < 24 ? 30 :
                    itemLevel < 33 ? 40 : itemLevel < 38 ? 60 : 80;
                lifeMin = Math.Min(lifeMin, availableLife);
            }
            if (BestBootMovementSpeed(itemLevel) is int bestMovement)
                movementMin = Math.Min(movementMin, bestMovement);
            int ResistanceMinimum(string element) =>
                BestElementalResistanceTier(element, itemLevel) is { } tier
                    ? Math.Min(resistanceMin, tier.Minimum) : resistanceMin;
            int resistanceCount = 0;
            foreach (var (element, value) in resistanceValues)
                if (value >= ResistanceMinimum(element)) resistanceCount++;
            string defencePrefix = LevellingDefencePrefix(itemClass, baseTags, itemLevel, modifiers);
            string bootDefence = itemClass == "Boots"
                ? LevellingBootDefenceSuffix(baseTags, itemLevel, modifiers) : null;
            bool earlyGear = Gear.Contains(itemClass) && (lifeValue >= lifeMin || defencePrefix != null) &&
                resistanceCount >= (isMagic || itemClass == "Boots" ? 1 : 2);
            if (itemClass == "Boots")
                earlyGear = movementSpeed >= movementMin &&
                    (isMagic ? lifeValue >= lifeMin || resistanceCount >= 1 || bootDefence != null : earlyGear);
            bool earlySword = itemClass == "Two Hand Sword" && increasedPhysical >= physicalMin &&
                (attackSpeed >= speedMin || meleeSkillLevels >= 2) &&
                (isMagic || flatDamageMin >= 4 && flatDamageMax >= 8);
            bool earlyPhysicalWeapon = IsLevellingPhysicalWeapon(itemClass) &&
                modifiers.Any(mod => IsTopLevellingPhysical(mod, itemLevel)) && attackSpeed >= speedMin;
            bool earlyWand = itemClass == "Wand" && modifiers.Any(mod => IsTopLevellingWandSkill(mod, itemLevel)) &&
                modifiers.Where(mod => !string.IsNullOrWhiteSpace(mod.Text))
                    .SelectMany(mod => Normalize(mod.Text).Split('\n', StringSplitOptions.RemoveEmptyEntries))
                    .Any(line => SwapIncreased().Match(line.Trim()) is { Success: true } match &&
                        match.Groups[2].Value.Equals("increased", StringComparison.OrdinalIgnoreCase) &&
                        match.Groups[3].Value.Equals("Cast Speed", StringComparison.OrdinalIgnoreCase) &&
                        Number(match) >= 9);
            if (earlyGear || earlySword || earlyPhysicalWeapon || earlyWand)
            {
                stars = Math.Max(stars, 1);
                reasons.Add($"{(leagueStart ? "League-start" : "Levelling")} combination for required level {requiredLevel}.");
                if (earlySword || earlyPhysicalWeapon)
                    reasons.Add($"{increasedPhysical}% physical damage with {(attackSpeed >= speedMin ? $"{attackSpeed}% attack speed" : $"+{meleeSkillLevels} melee skills")}.");
                else if (earlyWand)
                    reasons.Add("Top available wand spell-skill level with cast speed; check that it applies to your spells.");
                else
                {
                    if (itemClass == "Boots") reasons.Add($"{movementSpeed}% movement speed.");
                    if (lifeValue >= lifeMin) reasons.Add($"+{lifeValue} maximum life.");
                    if (defencePrefix != null) reasons.Add($"{defencePrefix} (matches the base's defence type).");
                    if (bootDefence != null) reasons.Add($"{bootDefence} (matches the base's defence type).");
                    foreach (var (element, value) in resistanceValues)
                        if (value >= ResistanceMinimum(element)) reasons.Add($"+{value}% {element} resistance.");
                }
            }
        }
        int starsBeforeProfileFilter = stars;
        if (profile == Profile.UberEndgame && (itemLevel is not >= 82 || stars < 2))
            stars = 0;

        if (stars == 0)
        {
            string why = profile == Profile.UberEndgame && (itemLevel is not >= 82 || starsBeforeProfileFilter < 2)
                ? "Uber endgame requires item level 82+ and at least two stars under normal screening."
                : premium.Count == 0
                    ? "No supported premium roll or special combination was recognized."
                    : isMagic && !magicAnchor && useful.Count < 2
                        ? "A premium roll was recognized, but the magic-item rule also needs an anchor or another supported category."
                        : itemClass == "Boots" && !useful.Contains("movement")
                            ? "The normal rare-boots rule requires recognized movement speed and other supported rolls."
                            : useful.Count < 3
                                ? $"The normal rare-item rule needs three supported categories; {useful.Count} recognized."
                                : "No supported screening combination qualified.";
            return new Evaluation(0, Array.Empty<string>(), why);
        }
        reasons.Insert(0, $"Profile: {profile switch
        {
            Profile.LeagueStart => "League start",
            Profile.Levelling => "Levelling",
            Profile.Endgame => "Endgame",
            Profile.UberEndgame => "Uber endgame",
            _ => throw new ArgumentOutOfRangeException(nameof(profile))
        }}.");
        reasons.AddRange(recognised.Values);
        if (itemLevel is >= 83) reasons.Add($"Item level {itemLevel}: cyan border, not an extra star.");
        return new Evaluation(stars, reasons);
    }

    private static bool IsFastBootCraftBase(IReadOnlyList<Modifier> mods, IReadOnlyList<CraftAffix?> sides)
    {
        if (mods.Count != 2 || sides == null || sides.Count != 2 ||
            sides.Count(x => x == CraftAffix.Prefix) != 1 || sides.Count(x => x == CraftAffix.Suffix) != 1)
            return false;
        bool movement = false, resistance = false;
        for (int i = 0; i < mods.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(mods[i].Text)) return false;
            string text = Normalize(mods[i].Text);
            var speed = Movement().Match(text);
            if (sides[i] == CraftAffix.Prefix && speed.Success && Number(speed) == 30 && mods[i].Level == 65)
                movement = true;
            var resist = Resistance().Match(text);
            if (sides[i] != CraftAffix.Suffix || !resist.Success) continue;
            int value = Number(resist);
            bool chaos = resist.Groups[2].Value.Equals("Chaos", StringComparison.OrdinalIgnoreCase);
            resistance = chaos
                ? (mods[i].Level == 68 && value is >= 20 and <= 23) || (mods[i].Level == 81 && value is >= 24 and <= 27)
                : (mods[i].Level == 71 && value is >= 36 and <= 40) || (mods[i].Level == 82 && value is >= 41 and <= 45);
        }
        return movement && resistance;
    }

    private static bool IsStrongPhysicalBase(BaseStats? stats) =>
        stats is { DamageMin: > 0, DamageMax: > 0, AttackTime: >= 100 and <= 5000 } weapon &&
        weapon.DamageMax >= weapon.DamageMin && weapon.DamageMax < 10000 &&
        (weapon.DamageMin + weapon.DamageMax) / 2.0 * 1000 / weapon.AttackTime >= 110;

    private static int StrongLifeMinimum(string itemClass) => itemClass switch
    {
        "Body Armour" => 200,
        "Helmet" or "Belt" => 140,
        "Gloves" or "Boots" or "Amulet" => 120,
        "Ring" => 100,
        "Shield" or "Buckler" => 160,
        _ => int.MaxValue
    };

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
