using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using AffixStars;

static void Expect(string itemClass, string mod, int level, bool expected)
{
    bool actual = AffixRules.Match(itemClass, mod, level) != null;
    if (actual != expected) throw new Exception($"{itemClass}: {mod} (level {level}) expected {expected}, got {actual}");
}

static void ExpectScore(string itemClass, bool magic, int expected, params AffixRules.Modifier[] mods)
{
    int actual = AffixRules.Score(itemClass, magic, mods);
    if (actual != expected) throw new Exception($"{itemClass} ({(magic ? "magic" : "rare")}): expected {expected} stars, got {actual}");
}

static void ExpectScoreWithBase(string itemClass, int expected, AffixRules.BaseStats? stats, params AffixRules.Modifier[] mods)
{
    int actual = AffixRules.Score(itemClass, false, mods, stats);
    if (actual != expected) throw new Exception($"{itemClass}: expected {expected} stars with base {stats}, got {actual}");
}

static void ExpectMagicSword(int expected, int itemLevel, AffixRules.BaseStats? stats, params AffixRules.Modifier[] mods)
{
    int actual = AffixRules.Evaluate("Two Hand Sword", true, mods, stats, itemLevel, canCraft: true).Stars;
    if (actual != expected) throw new Exception($"Magic sword: expected {expected} stars at item level {itemLevel}, got {actual}");
}

static void ExpectProfile(AffixRules.Profile profile, string itemClass, bool magic, int itemLevel, int? requiredLevel,
    int expected, params AffixRules.Modifier[] mods)
{
    int actual = AffixRules.Score(itemClass, magic, mods, itemLevel: itemLevel, requiredLevel: requiredLevel, profile: profile);
    if (actual != expected) throw new Exception($"{profile} {itemClass}: expected {expected} stars, got {actual}");
}

static RectangleF ExpectPanel(RectangleF item, RectangleF? tooltip, SizeF panel, SizeF screen)
{
    var position = AffixRules.InsightPanelPosition(item, tooltip, panel, screen)
        ?? throw new Exception("Expected a clear on-screen panel position.");
    var bounds = new RectangleF(position, panel);
    if (bounds.Left < 0 || bounds.Top < 0 || bounds.Right > screen.Width || bounds.Bottom > screen.Height ||
        bounds.IntersectsWith(item) || (tooltip is { } tip && bounds.IntersectsWith(tip)))
        throw new Exception($"Panel intersects an obstacle or is off-screen: {bounds}");
    return bounds;
}

var panelScreen = new SizeF(1366, 768);
var panelSize = new SizeF(185, 180);
var normalItem = new RectangleF(400, 300, 50, 50);
var normalPanel = ExpectPanel(normalItem, null, panelSize, panelScreen);
if (normalPanel.Location != new PointF(458, 300)) throw new Exception("Panel should normally appear beside the item.");
var stashItem = new RectangleF(90, 125, 70, 30);
var stashTooltip = new RectangleF(160, 0, 420, 220);
var stashPanel = ExpectPanel(stashItem, stashTooltip, panelSize, panelScreen);
if (stashPanel.Top != 228 || stashPanel.Left > stashItem.Right)
    throw new Exception($"Stash panel should appear nearby below the tooltip, not in a distant corner: {stashPanel}");
var inventoryItem = new RectangleF(1250, 350, 48, 48);
var inventoryTooltip = new RectangleF(1000, 250, 230, 200);
var inventoryPanel = ExpectPanel(inventoryItem, inventoryTooltip, panelSize, panelScreen);
if (inventoryPanel.Top != 458) throw new Exception($"Inventory panel should appear nearby below the tooltip: {inventoryPanel}");
if (AffixRules.InsightPanelPosition(normalItem, new RectangleF(0, 0, 1366, 768), panelSize, panelScreen) != null ||
    AffixRules.InsightPanelPosition(normalItem, null, new SizeF(1400, 100), panelScreen) != null)
    throw new Exception("An impossible placement must not be reported as clear.");

Expect("Body Armour", "+225 to maximum Life", 80, true);
Expect("Body Armour", "+224 to maximum Life", 75, false);
Expect("Body Armour", "+225 to maximum Life", 75, false);
Expect("Body Armour", "+251 to maximum Life", 80, false);
Expect("Helmet", "+160 to maximum Life", 65, true);
Expect("Ring", "+120 to maximum Life", 54, true);
Expect("Ring", "+119 to maximum Life", 46, false);
Expect("Body Armour", "+41% to Fire Resistance", 82, true);
Expect("Body Armour", "+40% to Fire Resistance", 71, false);
Expect("Body Armour", "+46% to Fire Resistance", 82, false);
Expect("Body Armour", "+41% to Cold Resistance", 82, true);
Expect("Body Armour", "+24% to Chaos Resistance", 81, true);
Expect("Body Armour", "+57 to Spirit", 78, true);
Expect("Amulet", "+47 to Spirit", 54, true);
Expect("Amulet", "+1 to Level of all Spell Skills", 10, true);
Expect("Amulet", "+3 to Level of all Projectile Skills", 75, true);
Expect("Amulet", "+3 to Level of all [Melee|Melee] Skills", 75, true);
Expect("Amulet", "+3 to Level of all Melee Skills", 75, true);
Expect("Amulet", "+2 to Level of all [Melee|Melee] Skills", 41, false);
Expect("Body Armour", "+41% to [Resistances|Fire Resistance]", 82, true);
Expect("Boots", "35% increased [Movement] Speed", 82, true);
Expect("Amulet", "+2 to Level of all Projectile Skills", 41, false);
Expect("Amulet", "+3 to Level of all [Trap|Trap] Skills", 75, true);
Expect("Two Hand Sword", "+33 to Intelligence", 74, false);
Expect("Two Hand Sword", "+5 to Level of all Melee Skills", 81, true);
Expect("Two Hand Sword", "170% increased Physical Damage", 82, true);
Expect("Two Hand Sword", "<unknown LocalPhysicalDamagePct:170>", 82, true);
Expect("Two Hand Sword", "<unknown GlobalPhysicalDamagePct:170>", 82, false);
Expect("Two Hand Sword", "169% increased Physical Damage", 75, false);
Expect("Two Hand Sword", "Adds 34 to 58 Physical Damage", 75, true);
Expect("Two Hand Sword", "Adds 34 to 58 Physical Damage", 65, false);
Expect("Two Hand Sword", "Adds 10 to 58 Physical Damage", 75, false);
Expect("Bow", "+4 to Level of all Projectile Skills", 81, true);
Expect("Bow", "+3 to Level of all Projectile Skills", 55, false);
Expect("Bow", "Adds 26 to 44 Physical Damage", 75, true);
Expect("Crossbow", "+5 to Level of all Projectile Skills", 81, true);
Expect("Crossbow", "Grenade Skills have +3 Cooldown Uses", 81, true);
Expect("Dagger", "+4 to Level of all Melee Skills", 81, true);
Expect("Quiver", "+1 to Level of all Projectile Skills", 5, true);
Expect("Quiver", "Bow Attacks have +41% Surpassing chance to fire an additional Projectile", 80, true);
Expect("Quiver", "Bow Attacks have +40% Surpassing chance to fire an additional Projectile", 46, false);
Expect("Gloves", "14% increased Attack Speed", 60, true);
Expect("Boots", "35% increased Movement Speed", 82, true);
Expect("Boots", "30% increased Movement Speed", 70, false);
Expect("Body Armour", "42% increased Armour\n+225 to maximum Life", 78, false);
string[] amuletMods =
[
    "48% increased Armour",
    "22% increased Global Armour, Evasion and Energy Shield",
    "+108 to maximum Life",
    "+3 to Level of all [Melee|Melee] Skills",
    "+36% to [Resistances|Fire Resistance]",
    "+27 to Intelligence"
];
int[] amuletLevels = [75, 0, 46, 75, 71, 55];
int amuletStars = 0;
var amuletAffixes = new AffixRules.Modifier[amuletMods.Length];
for (int i = 0; i < amuletMods.Length; i++)
{
    if (AffixRules.Match("Amulet", amuletMods[i], amuletLevels[i]) != null) amuletStars++;
    amuletAffixes[i] = new(amuletMods[i], amuletLevels[i]);
}
if (amuletStars != 1) throw new Exception($"Expected one star for the reported amulet, got {amuletStars}");
ExpectScore("Amulet", false, 1, amuletAffixes);
ExpectScore("Boots", false, 0,
    new("+157 to maximum Life", 60),
    new("15% increased Movement Speed", 16),
    new("+18% of Armour also applies to Elemental Damage", 0),
    new("+17% to Cold Resistance", 26));
ExpectScore("Boots", true, 1, new AffixRules.Modifier("+157 to maximum Life", 60));
ExpectScore("Boots", false, 0, new AffixRules.Modifier("+157 to maximum Life", 60));
ExpectScore("Boots", false, 0,
    new("+157 to maximum Life", 60), new("15% increased Movement Speed", 16),
    new("+41% to Fire Resistance", 82), new("+41% to Cold Resistance", 82));
ExpectScore("Boots", false, 1,
    new("+157 to maximum Life", 60), new("30% increased Movement Speed", 65),
    new("+41% to Fire Resistance", 82));
ExpectScore("Boots", false, 2,
    new("+157 to maximum Life", 60), new("35% increased Movement Speed", 82),
    new("+36% to Fire Resistance", 71), new("+36% to Cold Resistance", 71));
ExpectScore("Boots", false, 1,
    new("+120 to maximum Life", 54), new("30% increased Movement Speed", 65),
    new("+36% to Fire Resistance", 71), new("+36% to Cold Resistance", 71));
ExpectScore("Boots", false, 0,
    new("+119 to maximum Life", 46), new("30% increased Movement Speed", 65),
    new("+36% to Fire Resistance", 71), new("+36% to Cold Resistance", 71));
ExpectScore("Boots", false, 0,
    new("+120 to maximum Life", 54), new("25% increased Movement Speed", 46),
    new("+36% to Fire Resistance", 71), new("+36% to Cold Resistance", 71));
ExpectScore("Amulet", false, 1,
    new("+120 to maximum Life", 54), new("+36% to Fire Resistance", 71), new("+20% to Chaos Resistance", 68));
ExpectScore("Amulet", false, 0,
    new("+120 to maximum Life", 54), new("+36% to Fire Resistance", 71), new("+19% to Chaos Resistance", 56));
ExpectScore("Body Armour", false, 1,
    new("+200 to maximum Life", 75), new("+36% to Fire Resistance", 71), new("+36% to Cold Resistance", 71));
AffixRules.Modifier[] helmet =
[
    new("40% increased [Armour|Armour]\n+48 to maximum Life", 78),
    new("41% increased [Armour|Armour]\r\n+38 to maximum Mana", 78),
    new("+163 to maximum Life", 65),
    new("+42% of [Armour|Armour] also applies to [ElementalDamage|Elemental Damage]", 66),
    new("+28% to Cold Resistance", 48),
    new("+32 to Intelligence", 0)
];
ExpectScore("Helmet", false, 1, helmet);
var helmetEvaluation = AffixRules.Evaluate("Helmet", false, helmet);
string helmetReasons = string.Join(" | ", helmetEvaluation.Reasons);
if (!helmetReasons.Contains("strong local hybrid armour") ||
    !helmetReasons.Contains("40% increased Armour;+48 to maximum Life") ||
    !helmetReasons.Contains("41% increased Armour;+38 to maximum Mana"))
    throw new Exception($"Missing helmet explanation: {helmetReasons}");
ExpectScore("Helmet", false, 1,
    new("33% increased Armour\n+33 to maximum Life", 60), new("+160 to maximum Life", 65),
    new("+38% of Armour also applies to Elemental Damage", 66));
ExpectScore("Helmet", false, 0,
    new("32% increased Armour\n+33 to maximum Life", 60), new("+160 to maximum Life", 65),
    new("+38% of Armour also applies to Elemental Damage", 66));
ExpectScore("Helmet", false, 0,
    new("40% increased Armour", 78), new("+48 to maximum Life", 78),
    new("+160 to maximum Life", 65), new("+38% of Armour also applies to Elemental Damage", 66));
ExpectScore("Helmet", false, 0,
    new("40% increased Armour\n+48 to maximum Life", 78), new("+159 to maximum Life", 60),
    new("+38% of Armour also applies to Elemental Damage", 66));
ExpectScore("Helmet", false, 0,
    new("40% increased Armour\n+48 to maximum Life", 78), new("+160 to maximum Life", 65),
    new("+37% of Armour also applies to Elemental Damage", 60));
ExpectScore("Boots", false, 0,
    new("40% increased Armour\n+48 to maximum Life", 78), new("+150 to maximum Life", 60),
    new("+38% of Armour also applies to Elemental Damage", 66));
ExpectScore("Boots", false, 1,
    new("+141 to maximum Life", 60), new("98% increased Armour", 75),
    new("25% increased Movement Speed", 46), new("51% reduced Freeze Duration on you", 0),
    new("+40% to Lightning Resistance", 71), new("+16% to Chaos Resistance", 56));
ExpectScore("Boots", false, 0,
    new("+141 to maximum Life", 60), new("25% increased Movement Speed", 46),
    new("+40% to Lightning Resistance", 71), new("+15% to Chaos Resistance", 46));
ExpectScore("Boots", false, 0,
    new("+120 to maximum Life", 54), new("25% increased Movement Speed", 46),
    new("+40% to Lightning Resistance", 71), new("+16% to Chaos Resistance", 56));
ExpectScore("Boots", false, 1,
    new("+141 to maximum Life", 60), new("25% increased Movement Speed", 46),
    new("+36% to Fire Resistance", 71), new("+36% to Cold Resistance", 71));
ExpectScore("Boots", false, 0,
    new("+141 to maximum Life", 60), new("25% increased Movement Speed", 46),
    new("+40% to Lightning Resistance", 71), new("+40% to Lightning Resistance", 71));

AffixRules.Modifier[] body =
[
    new("99% increased [Armour|Armour]", 75),
    new("+142 to [Armour|Armour]", 0),
    new("30% increased [Armour|Armour]\n+29 to maximum [Life|Life]", 46),
    new("+41% of [Armour|Armour] also applies to [ElementalDamage|Elemental Damage]", 66),
    new("+27 to [Strength|Strength]", 0),
    new("+31% to [Resistances|Lightning Resistance]", 0)
];
ExpectScoreWithBase("Body Armour", 1, new(446, 0, 0, 0, 20), body);
ExpectScoreWithBase("Body Armour", 0, new(100, 0, 0, 0, 20), body);
ExpectScoreWithBase("Body Armour", 0, new(446, 0, 0, 0, null), body);
ExpectScoreWithBase("Body Armour", 0, null, body);
body[3] = new("+37% of Armour also applies to Elemental Damage", 0);
ExpectScoreWithBase("Body Armour", 0, new(446, 0, 0, 0, 20), body);
body[3] = new("+41% of Armour also applies to Elemental Damage", 66);
body[4] = new("+10 to Strength", 0);
ExpectScoreWithBase("Body Armour", 0, new(446, 0, 0, 0, 20), body);
ExpectScoreWithBase("Body Armour", 1, new(500, 0, 0, 0, 20),
    new("150% increased Armour", 0), new("+38% of Armour also applies to Elemental Damage", 0),
    new("+25 to Strength", 0), new("+31% to Lightning Resistance", 0));
ExpectScoreWithBase("Body Armour", 0, new(499, 0, 0, 0, 20),
    new("150% increased Armour", 0), new("+38% of Armour also applies to Elemental Damage", 0),
    new("+25 to Strength", 0), new("+31% to Lightning Resistance", 0));
ExpectScoreWithBase("Body Armour", 0, new(500, 0, 0, 0, 20),
    new("150% increased Global Armour", 0), new("+38% of Armour also applies to Elemental Damage", 0),
    new("+25 to Strength", 0), new("+31% to Lightning Resistance", 0));

AffixRules.Modifier[] sword =
[
    new("<unknown LocalPhysicalDamagePct:137>", 60),
    new("Adds 19 to 38 [Physical|Physical] Damage", 0),
    new("Adds 24 to 34 Fire Damage", 0),
    new("Causes 77% increased Stun Buildup", 0),
    new("+30 to Dexterity", 0),
    new("+3 to Level of all [Attack] Skills", 72)
];
ExpectScoreWithBase("Two Hand Sword", 1, new(0, 79, 131, 800, 20), sword);
ExpectScoreWithBase("Two Hand Sword", 0, new(0, 12, 20, 800, 20), sword);
ExpectScoreWithBase("Two Hand Sword", 0, new(0, 79, 131, 0, 20), sword);
ExpectScoreWithBase("Two Hand Sword", 0, new(0, 79, 131, 800, null), sword);
sword[5] = new("+2 to Level of all Attack Skills", 0);
ExpectScoreWithBase("Two Hand Sword", 0, new(0, 79, 131, 800, 20), sword);
ExpectScoreWithBase("Two Hand Sword", 1, new(0, 150, 150, 800, 20),
    new("100% increased Physical Damage", 0), new("+3 to Level of all Attack Skills", 0));
ExpectScoreWithBase("Two Hand Sword", 0, new(0, 149, 149, 800, 20),
    new("100% increased Physical Damage", 0), new("+3 to Level of all Attack Skills", 0));
ExpectScoreWithBase("Two Hand Sword", 1, new(0, 79, 131, 800, 20),
    new("<unknown LocalPhysicalDamagePct:137>", 60), new("Adds 19 to 38 Physical Damage", 54),
    new("+4 to Level of all Melee Skills", 55));
ExpectScoreWithBase("Two Hand Sword", 0, new(0, 79, 131, 800, 20),
    new("<unknown LocalPhysicalDamagePct:137>", 60), new("Adds 19 to 38 Physical Damage", 54),
    new("+3 to Level of all Melee Skills", 36));
if (!AffixRules.TryTranslateKnownStat("attack_skill_gem_level_+", [3], out var attackSkills) ||
    attackSkills != "+3 to Level of all Attack Skills" ||
    !AffixRules.TryTranslateKnownStat("armour_%_applies_to_fire_cold_lightning_damage", [41], out var elementalArmour) ||
    elementalArmour != "+41% of Armour also applies to Elemental Damage")
    throw new Exception("Known stat keys must use their actual rolled values.");
sword[5] = new(attackSkills, 72);
ExpectScoreWithBase("Two Hand Sword", 1, new(0, 79, 131, 800, 20), sword);
body[3] = new(elementalArmour, 66);
body[4] = new("+27 to Strength", 55);
ExpectScoreWithBase("Body Armour", 1, new(446, 0, 0, 0, 20), body);
if (AffixRules.TryTranslateKnownStat("aura_skill_gem_level_+", [3], out _) ||
    !AffixRules.TryTranslateKnownStat("attack_skill_gem_level_+", [], out var missingStat) ||
    missingStat != null ||
    !AffixRules.TryTranslateKnownStat("attack_skill_gem_level_+", [3, 4], out var extraStat) ||
    extraStat != null)
    throw new Exception("Unknown or incomplete stat values must not produce a known translation.");
foreach (var (key, value, expected) in new (string, int, string)[]
{
    ("pinned_consumptions_+_vs_rare_or_unique_enemies", 1, "Pinned you inflict on Rare or Unique targets can be Consumed +1 time before being removed"),
    ("stun_threshold_+%", 32, "32% increased Stun Threshold"),
    ("local_hit_damage_stun_multiplier_+%", 77, "Causes 77% increased Stun Buildup"),
    ("charm_duration_+%", 30, "30% increased Charm Effect Duration"),
    ("local_charm_slots", 1, "Has 1 Charm Slot"),
    ("local_charm_slots", 2, "Has 2 Charm Slots"),
    ("global_armour_evasion_energy_shield_+%", 22, "22% increased Global Armour, Evasion and Energy Shield"),
    ("local_weapon_purifies_corpse_on_killing_blow_chance_%", 100, "Purifies on Killing Blow"),
    ("local_physical_damage_+%", 137, "137% increased Physical Damage"),
    ("recover_%_maximum_life_on_kill", -1, "Lose 1% of maximum Life on Kill"),
    ("recover_%_maximum_mana_on_kill", -1, "Lose 1% of maximum Mana on Kill"),
    ("local_unique_greentusk", 1,
        "Engage applies Parried on Hit while in Off-hand\n" +
        "Hits do not remove the Parried Debuff while in your Main Hand\n" +
        "All Hits count as Consuming the Parried Debuff while in your Main Hand"),
    ("non_skill_base_all_damage_%_to_gain_as_fire_with_attacks", 18,
        "Attacks Gain 18% of Damage as Extra Fire Damage"),
    ("unique_goldshaper_apply_molten_gold_on_hit_if_heavy_stunned_an_enemy_in_past_10_seconds", 1,
        "Inflicts Molten Gold on Hit if you have Heavy Stunned a target in the past 10 seconds"),
    ("slams_create_jagged_ground_chance_%", 25, "25% chance for Slam Skills to create Jagged Ground")
})
    if (!AffixRules.TryTranslateKnownStat(key, [value], out var translation) || translation != expected)
        throw new Exception($"Known live stat {key} must use its validated translation and actual value.");
if (!AffixRules.TryTranslateKnownStat("local_charm_slots", [3], out var invalidSlots) || invalidSlots != null ||
    !AffixRules.TryTranslateKnownStat("pinned_consumptions_+_vs_rare_or_unique_enemies", [2], out var invalidPin) || invalidPin != null ||
    !AffixRules.TryTranslateKnownStat("local_weapon_purifies_corpse_on_killing_blow_chance_%", [], out var missingPurify) || missingPurify != null ||
    !AffixRules.TryTranslateKnownStat("recover_%_maximum_life_on_kill", [1], out var otherLifeOnKill) || otherLifeOnKill != null ||
    !AffixRules.TryTranslateKnownStat("recover_%_maximum_mana_on_kill", [-2], out var otherManaOnKill) || otherManaOnKill != null ||
    !AffixRules.TryTranslateKnownStat("local_unique_greentusk", [0], out var otherGreentusk) || otherGreentusk != null ||
    !AffixRules.TryTranslateKnownStat("non_skill_base_all_damage_%_to_gain_as_fire_with_attacks", [21], out var otherFireGain) || otherFireGain != null ||
    !AffixRules.TryTranslateKnownStat("unique_goldshaper_apply_molten_gold_on_hit_if_heavy_stunned_an_enemy_in_past_10_seconds", [0], out var otherGold) || otherGold != null ||
    !AffixRules.TryTranslateKnownStat("slams_create_jagged_ground_chance_%", [26], out var otherJaggedGround) || otherJaggedGround != null)
    throw new Exception("Unexpected live stat values must not be translated speculatively.");
if (!AffixRules.TryTranslateStatlessMod("BucklerImplicitDisplayParry1", 0, 0, out var parry) ||
    parry != "Grants Skill: Parry" ||
    AffixRules.TryTranslateStatlessMod("BucklerImplicitDisplayParry1", null, 0, out _) ||
    AffixRules.TryTranslateStatlessMod("BucklerImplicitDisplayParry1", 0, null, out _) ||
    AffixRules.TryTranslateStatlessMod("BucklerImplicitDisplayParry1", 1, 0, out _) ||
    AffixRules.TryTranslateStatlessMod("OtherImplicit", 0, 0, out _))
    throw new Exception("Only a verified, readable statless parry modifier may use the display-only translation.");
var goodSwordBase = new AffixRules.BaseStats(0, 79, 131, 800, 20);
ExpectMagicSword(1, 82, goodSwordBase, new AffixRules.Modifier("<unknown LocalPhysicalDamagePct:140>", 60));
ExpectMagicSword(1, 82, goodSwordBase, new AffixRules.Modifier("155% increased Physical Damage", 75));
ExpectMagicSword(1, 82, goodSwordBase, new AffixRules.Modifier("179% increased Physical Damage", 82));
ExpectMagicSword(0, 82, goodSwordBase, new AffixRules.Modifier("139% increased Physical Damage", 60));
ExpectMagicSword(0, 82, goodSwordBase, new AffixRules.Modifier("155% increased Physical Damage", 60));
ExpectMagicSword(0, 81, goodSwordBase, new AffixRules.Modifier("155% increased Physical Damage", 75));
ExpectMagicSword(0, 82, new(0, 12, 20, 800, 20), new AffixRules.Modifier("155% increased Physical Damage", 75));
ExpectMagicSword(0, 82, null, new AffixRules.Modifier("155% increased Physical Damage", 75));
ExpectMagicSword(1, 82, goodSwordBase,
    new("155% increased Physical Damage", 75), new("27% increased Attack Speed", 77));
ExpectMagicSword(2, 82, goodSwordBase,
    new("170% increased Physical Damage", 82), new("27% increased Attack Speed", 77));
var explainedSword = AffixRules.Evaluate("Two Hand Sword", false,
    [new("<unknown LocalPhysicalDamagePct:137>", 60), new("Adds 19 to 38 Physical Damage", 54),
     new("+3 to Level of all Attack Skills", 72)], goodSwordBase);
string swordReasons = string.Join(" | ", explainedSword.Reasons);
if (explainedSword.Stars != 1 || !swordReasons.Contains("475 physical DPS before runes") ||
    !swordReasons.Contains("+3 to Level of all Attack Skills"))
    throw new Exception($"Missing sword explanation: {swordReasons}");
var explainedCraft = AffixRules.Evaluate("Two Hand Sword", true,
    [new("<unknown LocalPhysicalDamagePct:155>", 75)], goodSwordBase, 82, canCraft: true);
string craftReasons = string.Join(" | ", explainedCraft.Reasons);
if (explainedCraft.Stars != 1 || !craftReasons.Contains("item level 82") ||
    !craftReasons.Contains("155% physical") || !craftReasons.Contains("base physical DPS"))
    throw new Exception($"Missing crafting base explanation: {craftReasons}");
var explainedBoots = AffixRules.Evaluate("Boots", false,
    [new("+120 to maximum Life", 54), new("30% increased Movement Speed", 65),
     new("+36% to Fire Resistance", 71), new("+36% to Cold Resistance", 71)]);
string bootReasons = string.Join(" | ", explainedBoots.Reasons);
if (explainedBoots.Stars != 1 || !bootReasons.Contains("Strong life and two different strong resistances") ||
    !bootReasons.Contains("30% movement speed") || !bootReasons.Contains("+36% to Fire Resistance"))
    throw new Exception($"Missing supporting-roll explanation: {bootReasons}");
var unmarked = AffixRules.Evaluate("Two Hand Sword", false, [new("+33 to Intelligence", 74)]);
if (unmarked.Stars != 0 || unmarked.Reasons.Count != 0)
    throw new Exception("Unmarked items must not have an explanation.");
var unmarkedMagic = AffixRules.Evaluate("Body Armour", true, [new("+41% to Fire Resistance", 82)]);
var unmarkedRare = AffixRules.Evaluate("Ring", false, [new("+120 to maximum Life", 54)]);
var unmarkedBoots = AffixRules.Evaluate("Boots", false, [new("+157 to maximum Life", 60)]);
var unmarkedUber = AffixRules.Evaluate("Ring", true, [new("+120 to maximum Life", 54)],
    itemLevel: 81, profile: AffixRules.Profile.UberEndgame);
if (!unmarked.NotFlaggedReason.Contains("No supported premium") ||
    !unmarkedMagic.NotFlaggedReason.Contains("magic-item rule") ||
    !unmarkedRare.NotFlaggedReason.Contains("three supported categories; 1 recognized") ||
    !unmarkedBoots.NotFlaggedReason.Contains("movement speed") ||
    !unmarkedUber.NotFlaggedReason.Contains("item level 82+"))
    throw new Exception("Unstarred gear should explain the actual screening condition without changing its score.");
AffixRules.Modifier[] earlyBoots = [new("10% increased Movement Speed", 1), new("+11% to Fire Resistance", 12)];
ExpectProfile(AffixRules.Profile.Levelling, "Boots", true, 83, 10, 1, earlyBoots);
ExpectProfile(AffixRules.Profile.LeagueStart, "Boots", true, 83, 10, 0, earlyBoots);
ExpectProfile(AffixRules.Profile.Endgame, "Boots", true, 83, 10, 0, earlyBoots);
ExpectProfile(AffixRules.Profile.Levelling, "Boots", true, 83, null, 0, earlyBoots);
ExpectProfile(AffixRules.Profile.LeagueStart, "Boots", true, 20, 10, 1,
    new("15% increased Movement Speed", 16), new("+16% to Fire Resistance", 24));
ExpectProfile(AffixRules.Profile.Levelling, "Boots", true, 30, 16, 0,
    new("10% increased Movement Speed", 1), new("+16% to Fire Resistance", 24));
ExpectProfile(AffixRules.Profile.Levelling, "Boots", true, 50, 49, 1,
    new("15% increased Movement Speed", 16), new("+21% to Fire Resistance", 36));
ExpectProfile(AffixRules.Profile.Levelling, "Boots", true, 50, 50, 0,
    new("15% increased Movement Speed", 16), new("+21% to Fire Resistance", 36));
ExpectProfile(AffixRules.Profile.Levelling, "Boots", false, 80, 65, 0,
    new("+157 to maximum Life", 60), new("15% increased Movement Speed", 16),
    new("+18% of Armour also applies to Elemental Damage", 0), new("+17% to Cold Resistance", 26));
ExpectProfile(AffixRules.Profile.Levelling, "Ring", true, 20, 10, 1,
    new("+20 to maximum Life", 6), new("+11% to Fire Resistance", 12));
ExpectProfile(AffixRules.Profile.LeagueStart, "Ring", true, 20, 10, 0,
    new("+20 to maximum Life", 6), new("+11% to Fire Resistance", 12));
foreach (var profile in new[] { AffixRules.Profile.Levelling, AffixRules.Profile.LeagueStart })
{
    ExpectProfile(profile, "Boots", true, 1, 1, 1,
        new("10% increased Movement Speed", 1), new("+6% to Fire Resistance", 1));
    ExpectProfile(profile, "Helmet", true, 1, 1, 1,
        new("+10 to maximum Life", 1), new("+6% to Cold Resistance", 1));
    ExpectProfile(profile, "Ring", true, 6, 6, 1,
        new("+20 to maximum Life", 6), new("+6% to Fire Resistance", 1));
    ExpectProfile(profile, "Ring", true, 15, 15, 1,
        new("+20 to maximum Life", 6), new("+11% to Cold Resistance", 14));
}
ExpectProfile(AffixRules.Profile.Endgame, "Boots", true, 1, 1, 0,
    new("10% increased Movement Speed", 1), new("+6% to Fire Resistance", 1));
if (AffixRules.EffectiveProfile(AffixRules.Profile.Endgame, 1, true) != AffixRules.Profile.Levelling ||
    AffixRules.EffectiveProfile(AffixRules.Profile.Endgame, 80, true) != AffixRules.Profile.Levelling ||
    AffixRules.EffectiveProfile(AffixRules.Profile.Endgame, 81, true) != AffixRules.Profile.Endgame ||
    AffixRules.EffectiveProfile(AffixRules.Profile.Endgame, null, true) != AffixRules.Profile.Endgame ||
    AffixRules.EffectiveProfile(AffixRules.Profile.Endgame, 0, true) != AffixRules.Profile.Endgame ||
    AffixRules.EffectiveProfile(AffixRules.Profile.Endgame, 1, false) != AffixRules.Profile.Endgame ||
    AffixRules.EffectiveProfile(AffixRules.Profile.UberEndgame, 1, true) != AffixRules.Profile.UberEndgame ||
    AffixRules.EffectiveProfile(AffixRules.Profile.LeagueStart, 1, true) != AffixRules.Profile.LeagueStart)
    throw new Exception("Automatic screening must use only a known low character level and respect explicit profiles and opt-out.");
foreach (var (element, boundary) in new[] { ("Fire", 12), ("Lightning", 13), ("Cold", 14) })
{
    if (AffixRules.BestElementalResistanceTier(element, boundary - 1) != (6, 10) ||
        AffixRules.BestElementalResistanceTier(element, boundary) != (11, 15) ||
        AffixRules.BestElementalResistanceTier(element, boundary + 12) != (16, 20) ||
        AffixRules.BestElementalResistanceTier(element, boundary + 24) != (21, 25) ||
        AffixRules.BestElementalResistanceTier(element, boundary + 36) != (26, 30) ||
        AffixRules.BestElementalResistanceTier(element, 60) != (31, 35) ||
        AffixRules.BestElementalResistanceTier(element, 71) != (36, 40) ||
        AffixRules.BestElementalResistanceTier(element, 82) != (41, 45))
        throw new Exception($"Incorrect {element} resistance item-level tier boundaries.");
}
if (AffixRules.BestElementalResistanceTier("Chaos", 1).HasValue ||
    AffixRules.BestElementalResistanceTier("Fire", null).HasValue ||
    AffixRules.BestElementalResistanceTier("Fire", 0).HasValue)
    throw new Exception("Unknown resistance tiers must not be inferred.");
static int TaggedLevellingScore(string itemClass, int level, string[] tags, params AffixRules.Modifier[] mods) =>
    AffixRules.Evaluate(itemClass, true, mods, itemLevel: level, requiredLevel: level,
        profile: AffixRules.Profile.Levelling, baseTags: tags).Stars;
AffixRules.Modifier[] energyHelmet = [new("15% increased Energy Shield", 2), new("+6% to Fire Resistance", 1)];
if (TaggedLevellingScore("Helmet", 2, ["int_armour"], energyHelmet) != 1 ||
    TaggedLevellingScore("Helmet", 2, ["str_armour"], energyHelmet) != 0 ||
    TaggedLevellingScore("Helmet", 2, null, energyHelmet) != 0 ||
    TaggedLevellingScore("Helmet", 2, ["str_armour", "int_armour"], energyHelmet) != 0 ||
    TaggedLevellingScore("Helmet", 1, ["int_armour"], energyHelmet) != 0)
    throw new Exception("Levelling defence screening must require the matching, unambiguous base tag and available tier.");
if (TaggedLevellingScore("Body Armour", 33, ["str_dex_armour"],
        new("43% increased Armour and Evasion", 33), new("+16% to Fire Resistance", 24)) != 1 ||
    TaggedLevellingScore("Body Armour", 33, ["str_armour"],
        new("43% increased Armour and Evasion", 33), new("+16% to Fire Resistance", 24)) != 0 ||
    TaggedLevellingScore("Body Armour", 33, ["str_armour"],
        new("43% increased Armour", 35), new("+16% to Fire Resistance", 24)) != 0 ||
    TaggedLevellingScore("Body Armour", 35, ["str_armour"],
        new("43% increased Armour", 35), new("+16% to Fire Resistance", 24)) != 1)
    throw new Exception("Hybrid and pure armour defence tiers must use their own base tags and item-level boundaries.");
AffixRules.Modifier[] armourBoots = [new("10% increased Movement Speed", 1),
    new("+14% of Armour also applies to Elemental Damage", 1)];
AffixRules.Modifier[] evasionBoots = [new("10% increased Movement Speed", 1),
    new("Gain Deflection Rating equal to 8% of Evasion Rating", 1)];
if (TaggedLevellingScore("Boots", 1, ["str_armour"], armourBoots) != 1 ||
    TaggedLevellingScore("Boots", 1, ["str_dex_armour"], armourBoots) != 1 ||
    TaggedLevellingScore("Boots", 1, ["int_armour"], armourBoots) != 0 ||
    TaggedLevellingScore("Boots", 1, ["dex_armour"], evasionBoots) != 1 ||
    TaggedLevellingScore("Boots", 1, ["str_dex_armour"], evasionBoots) != 1 ||
    TaggedLevellingScore("Boots", 1, ["str_armour"], evasionBoots) != 0 ||
    TaggedLevellingScore("Boots", 16, ["str_armour"],
        new("15% increased Movement Speed", 16), new("+14% of Armour also applies to Elemental Damage", 1)) != 0 ||
    TaggedLevellingScore("Boots", 16, ["str_armour"],
        new("15% increased Movement Speed", 16), new("+20% of Armour also applies to Elemental Damage", 16)) != 1)
    throw new Exception("Boot defence suffix screening must respect base tags and available tiers.");
if (TaggedLevellingScore("Boots", 48, ["int_armour"],
        new("25% increased Movement Speed", 46), new("16% increased Energy Shield Recharge Rate", 48)) != 1 ||
    TaggedLevellingScore("Boots", 48, ["str_armour"],
        new("25% increased Movement Speed", 46), new("16% increased Energy Shield Recharge Rate", 48)) != 0 ||
    AffixRules.ArmourBaseDefences(["str_dex_armour"]) != "Armour and Evasion" ||
    AffixRules.ArmourBaseDefences([]) != null)
    throw new Exception("Energy shield suffixes and base descriptions must use matching readable tags.");
ExpectProfile(AffixRules.Profile.Levelling, "Two Hand Sword", true, 45, 40, 1,
    new("85% increased Physical Damage", 33), new("11% increased Attack Speed", 22));
ExpectProfile(AffixRules.Profile.Endgame, "Two Hand Sword", true, 45, 40, 0,
    new("85% increased Physical Damage", 33), new("11% increased Attack Speed", 22));
AffixRules.Modifier[] strongAmulet =
    [new("+140 to maximum Life", 60), new("+3 to Level of all Melee Skills", 75), new("+36% to Fire Resistance", 71)];
ExpectProfile(AffixRules.Profile.Endgame, "Amulet", false, 81, 60, 2, strongAmulet);
ExpectProfile(AffixRules.Profile.UberEndgame, "Amulet", false, 81, 60, 0, strongAmulet);
ExpectProfile(AffixRules.Profile.UberEndgame, "Amulet", false, 82, 60, 2, strongAmulet);
var explainedEarly = AffixRules.Evaluate("Boots", true, earlyBoots, itemLevel: 83, requiredLevel: 10, profile: AffixRules.Profile.Levelling);
if (explainedEarly.Stars != 1 || !string.Join(" | ", explainedEarly.Reasons).Contains("required level 10"))
    throw new Exception("Early-game explanation must state the required level used by the profile.");
AffixRules.Modifier[] magicBootBase =
    [new("30% increased Movement Speed", 65), new("+36% to Fire Resistance", 71)];
AffixRules.CraftAffix?[] bootSides = [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix];
var bootBase = AffixRules.Evaluate("Boots", true, magicBootBase, itemLevel: 82, canCraft: true, affixSides: bootSides);
if (bootBase.Stars != 1 || !string.Join(" ", bootBase.Reasons).Contains("Crafting base: 30% movement speed") ||
    !string.Join(" ", bootBase.Reasons).Contains("price before crafting"))
    throw new Exception("Eligible fast boots with a strong resistance must receive a cautious crafting-base signal.");
if (AffixRules.Evaluate("Boots", true, magicBootBase, itemLevel: 81, canCraft: true, affixSides: bootSides).Stars != 0 ||
    AffixRules.Evaluate("Boots", true, magicBootBase, itemLevel: 82, canCraft: false, affixSides: bootSides).Stars != 0 ||
    AffixRules.Evaluate("Boots", true, magicBootBase, itemLevel: 82, canCraft: null, affixSides: bootSides).Stars != 0 ||
    AffixRules.Evaluate("Boots", true, magicBootBase, itemLevel: 82, canCraft: true, affixSides: [null, AffixRules.CraftAffix.Suffix]).Stars != 0 ||
    AffixRules.Evaluate("Boots", true, magicBootBase, itemLevel: 82, canCraft: true,
        affixSides: [AffixRules.CraftAffix.Suffix, AffixRules.CraftAffix.Prefix]).Stars != 0 ||
    AffixRules.Evaluate("Boots", false, magicBootBase, itemLevel: 82, canCraft: true, affixSides: bootSides).Stars != 0 ||
    AffixRules.Evaluate("Boots", true, magicBootBase, itemLevel: 82, canCraft: true, affixSides: bootSides,
        profile: AffixRules.Profile.UberEndgame).Stars != 0)
    throw new Exception("Boot crafting-base screening must respect rarity, item state, item level, affix sides and profile.");
if (AffixRules.Evaluate("Boots", true,
        [new("30% increased Movement Speed", 64), new("+36% to Fire Resistance", 71)],
        itemLevel: 82, canCraft: true, affixSides: bootSides).Stars != 0 ||
    AffixRules.Evaluate("Boots", true,
        [new("30% increased Movement Speed", 65), new("+35% to Fire Resistance", 60)],
        itemLevel: 82, canCraft: true, affixSides: bootSides).Stars != 0 ||
    AffixRules.Evaluate("Boots", true,
        [new("30% increased Movement Speed", 65), new("+20% to Chaos Resistance", 68)],
        itemLevel: 82, canCraft: true, affixSides: bootSides).Stars != 1)
    throw new Exception("Boot crafting-base screening must validate movement and resistance tiers, including chaos.");
ExpectScore("Body Armour", false, 0,
    new("+225 to maximum Life", 80), new("+41% to Fire Resistance", 82),
    new("+41% to Fire Resistance", 82));
ExpectScore("Amulet", false, 1,
    new("+3 to Level of all [Trap|Trap] Skills", 75),
    new("+108 to maximum Life", 46), new("+36% to Fire Resistance", 71));
ExpectScore("Amulet", false, 1,
    new("+3 to Level of all Melee Skills", 75), new("+47 to Spirit", 54));
ExpectScore("Amulet", false, 0,
    new("+140 to maximum Life", 60), new("+41% to Fire Resistance", 82));
ExpectScore("Amulet", false, 0,
    new("+3 to Level of all Melee Skills", 75), new("+3 to Level of all Minion Skills", 75),
    new("+3 to Level of all Spell Skills", 75));
string[] triple = ["+225 to maximum Life", "+41% to Fire Resistance", "+41% to Cold Resistance"];
int[] levels = [80, 82, 82];
int stars = 0;
for (int i = 0; i < triple.Length; i++)
    if (AffixRules.Match("Body Armour", triple[i], levels[i]) != null) stars++;
if (stars != 3) throw new Exception($"Expected three stars for life and two resistances, got {stars}");
ExpectScore("Body Armour", false, 3,
    new("+225 to maximum Life", 80), new("+41% to Fire Resistance", 82), new("+41% to Cold Resistance", 82));

AffixRules.Modifier[] swordJewel =
[
    new("12% increased Damage with Swords", 1),
    new("Gain 1 [Rage|Rage] on [Melee] [Hit]", 1)
];
ExpectScore("Jewel", true, 1, swordJewel);
ExpectScore("Jewel", false, 1, swordJewel);
ExpectScore("Jewel", false, 2,
    new("12% increased Damage with Swords", 1), new("11% increased [Melee] Damage", 1),
    new("Gain 1 [Rage|Rage] on [Melee] [Hit]", 1));
ExpectScore("Jewel", false, 3,
    new("12% increased [Spell] Damage", 1), new("10% increased [Cold] Damage", 1),
    new("4% increased Cast Speed", 1), new("18% increased [CriticalDamageBonus|Critical Damage Bonus]", 1));
ExpectScore("Jewel", true, 1, new("8% increased [Spell] Damage", 1), new("2% increased Cast Speed", 1));
ExpectScore("Jewel", false, 2,
    new("[Minion|Minions] deal 8% increased Damage", 1),
    new("[Minion|Minions] have 4% increased [Attack] and Cast Speed", 1),
    new("[Minion|Minions] have 16% increased [CriticalDamageBonus|Critical Damage Bonus]", 1));
ExpectScore("Jewel", true, 1, new("8% increased Magnitude of Poison you inflict", 1), new("3% increased Attack Speed", 1));
ExpectScore("Jewel", true, 1, new("Damage Penetrates 6% Cold Resistance", 1), new("12% increased Spell Damage", 1));
ExpectScore("Jewel", true, 1, new("12% increased Spell Damage", 1),
    new("+1% to [Maximum Fire Resistance|Maximum Fire Resistance]", 1));
ExpectScore("Jewel", true, 0, new("12% increased Elemental Damage", 1),
    new("9% increased amount of Life Leeched", 1));
ExpectScore("Jewel", true, 0, new("12% increased [ElementalDamage|Elemental Damage]", 1),
    new("9% increased amount of Life [LifeLeech|Leeched]", 1));
if (!AffixRules.TryTranslateKnownStat("elemental_damage_+%", [12], out var jewelElemental) ||
    !AffixRules.TryTranslateKnownStat("base_life_leech_amount_+%", [9], out var jewelLeech) ||
    AffixRules.Score("Jewel", true, [new(jewelElemental, 1), new(jewelLeech, 1)]) != 0 ||
    AffixRules.TryTranslateKnownStat("base_life_leech_amount_+%", [-9], out _) ||
    AffixRules.TryTranslateKnownStat("elemental_damage_+%", [], out _))
    throw new Exception("Jewel stat fallbacks must recognize the observed rolls without inventing invalid translations.");
ExpectScore("Jewel", true, 1, new("12% increased Spell Damage", 1),
    new("+10% to [Resistances|Fire Resistance]", 1));
ExpectScore("Jewel", true, 0, new("12% increased Spell Damage", 1),
    new("6% increased Life Regeneration rate", 1));
ExpectScore("Jewel", false, 1, new("12% increased Elemental Damage", 1),
    new("4% increased Attack Speed", 1), new("9% increased amount of Life Leeched", 1));
var situationalJewel = AffixRules.Evaluate("Jewel", true,
    [new("12% increased Elemental Damage", 1), new("9% increased amount of Life Leeched", 1)]);
if (!situationalJewel.NotFlaggedReason.Contains("do not count"))
    throw new Exception("Jewel screening must explain why life leech did not earn a star.");
ExpectScore("Jewel", true, 0, new("12% increased Spell Damage", 1),
    new("9% increased amount of Life Leeched", 1));
ExpectScore("Jewel", true, 0, new("12% increased Elemental Damage", 1),
    new("7% increased amount of Life Leeched", 1));
ExpectScore("Jewel", true, 0, new("12% increased Elemental Damage", 1),
    new("+11% to Fire Resistance", 1));
ExpectScore("Jewel", true, 0, new("+10% to Fire Resistance", 1),
    new("9% increased amount of Life Leeched", 1));
ExpectScore("Jewel", false, 2, new("Minions deal 12% increased Damage", 1),
    new("Minions have 4% increased Attack and Cast Speed", 1), new("+1% to Maximum Cold Resistance", 1));
ExpectScore("Jewel", false, 0, new("+1% to Maximum Fire Resistance", 1), new("4% increased Attack Speed", 1));
ExpectScore("Jewel", true, 0, new("12% increased Spell Damage", 1), new("+2% to Maximum Fire Resistance", 1));
ExpectScore("Jewel", true, 0, new("12% increased Spell Damage", 1), new("+1% to Maximum Fire Resistance while stationary", 1));
ExpectScore("Time-Lost Jewel", true, 0, new("12% increased Spell Damage", 1), new("+1% to Maximum Fire Resistance", 1));
ExpectScore("Jewel", true, 0, new("7% increased Spell Damage", 1), new("4% increased Cast Speed", 1));
ExpectScore("Jewel", true, 0, new("8% increased Spell Damage", 1), new("1% increased Cast Speed", 1));
ExpectScore("Jewel", false, 0, new("12% increased Damage with Swords", 1), new("12% increased Damage with Bows", 1));
ExpectScore("Jewel", false, 0, new("12% increased Fire Damage", 1), new("12% increased Cold Damage", 1));
ExpectScore("Jewel", false, 0, new("12% increased Spell Damage", 1), new("4% increased Attack Speed", 1));
ExpectScore("Jewel", false, 0, new("12% increased Damage with Swords", 1), new("12% increased Damage with Swords", 1));
ExpectScore("Jewel", false, 0, new("18% increased Critical Damage Bonus", 1), new("4% increased Attack Speed", 1));
ExpectScore("Jewel", false, 0, new("Minions deal 12% increased Damage", 1), new("4% increased Cast Speed", 1));
ExpectScore("Jewel", false, 0, new("12% increased Spell Damage while wielding a Staff", 1), new("4% increased Cast Speed", 1));
foreach (var jewelProfile in new[] { AffixRules.Profile.LeagueStart, AffixRules.Profile.Levelling, AffixRules.Profile.Endgame })
    ExpectProfile(jewelProfile, "Jewel", true, 1, 1, 1, swordJewel);
ExpectProfile(AffixRules.Profile.UberEndgame, "Jewel", false, 1, 1, 0, swordJewel);
ExpectProfile(AffixRules.Profile.UberEndgame, "Jewel", false, 1, 1, 2,
    new("12% increased Damage with Swords", 1), new("12% increased Melee Damage", 1),
    new("Gain 1 Rage on Melee Hit", 1));
var explainedJewel = AffixRules.Evaluate("Jewel", true, swordJewel);
if (!string.Join(" | ", explainedJewel.Reasons).Contains("Rage on Melee Hit"))
    throw new Exception("Jewel explanation must identify the matching rolls.");
var incompatibleJewel = AffixRules.Evaluate("Jewel", false,
    [new("12% increased Damage with Swords", 1), new("12% increased Damage with Bows", 1)]);
var jewelWithoutAnchor = AffixRules.Evaluate("Jewel", false,
    [new("18% increased Critical Damage Bonus", 1), new("4% increased Attack Speed", 1)]);
var jewelUber = AffixRules.Evaluate("Jewel", true, swordJewel, profile: AffixRules.Profile.UberEndgame);
if (!incompatibleJewel.NotFlaggedReason.Contains("Only 1 compatible") ||
    !jewelWithoutAnchor.NotFlaggedReason.Contains("anchor") ||
    !jewelUber.NotFlaggedReason.Contains("needs 3"))
    throw new Exception("Unstarred jewels must explain compatibility and profile limits.");
ExpectScore("Time-Lost Jewel", true, 1,
    new("Upgrades Radius to Medium", 1), new("16% increased Effect of Notable Passive Skills in Radius", 1));
ExpectScore("Time-Lost Jewel", false, 2,
    new("Upgrades Radius to Large\n25% reduced Effect of Small Passive Skills in Radius", 1),
    new("24% increased Effect of Notable Passive Skills in Radius", 1),
    new("16% increased Effect of Small Passive Skills in Radius", 1));
ExpectScore("Time-Lost Jewel", false, 0,
    new("12% increased Damage with Swords", 1), new("Gain 1 Rage on Melee Hit", 1));
ExpectScore("Time-Lost Jewel", false, 0,
    new("Upgrades Radius to Medium", 1), new("15% increased Effect of Notable Passive Skills in Radius", 1));
ExpectProfile(AffixRules.Profile.UberEndgame, "Time-Lost Jewel", false, 1, 1, 0,
    new("Upgrades Radius to Medium", 1), new("16% increased Effect of Notable Passive Skills in Radius", 1));
ExpectProfile(AffixRules.Profile.UberEndgame, "Time-Lost Jewel", false, 1, 1, 2,
    new("Upgrades Radius to Large", 1), new("16% increased Effect of Notable Passive Skills in Radius", 1),
    new("16% increased Effect of Small Passive Skills in Radius", 1));
var noJewelRadius = AffixRules.Evaluate("Time-Lost Jewel", true,
    [new("16% increased Effect of Notable Passive Skills in Radius", 1)]);
var noJewelEffect = AffixRules.Evaluate("Time-Lost Jewel", true, [new("Upgrades Radius to Medium", 1)]);
if (!noJewelRadius.NotFlaggedReason.Contains("radius upgrade") ||
    !noJewelEffect.NotFlaggedReason.Contains("1 supported passive-effect"))
    throw new Exception("Unstarred Time-Lost jewels must explain their missing radius or effect.");

static void ExpectUnique(string name, string itemClass, int expected, params AffixRules.Modifier[] mods)
{
    var result = AffixRules.EvaluateUnique(name, itemClass, mods);
    if (result.Stars != expected) throw new Exception($"{name}: expected {expected} unique stars, got {result.Stars}");
}
ExpectUnique("Black Sun Crest", "Helmet", 1, new("14% increased [Strength|Strength]", 1),
    new("12% increased Dexterity", 1), new("15% increased Intelligence", 1));
ExpectUnique("Black Sun Crest", "Helmet", 0, new("13% increased Strength", 1),
    new("16% increased Dexterity", 1));
ExpectUnique("Black Sun Crest", "Helmet", 0, new("15% increased Strength", 1),
    new("14% increased Strength", 1));
ExpectUnique("Black Sun Crest", "Body Armour", 0, new AffixRules.Modifier("15% increased Strength", 1));
if (!string.Join(" ", AffixRules.EvaluateUnique("Black Sun Crest", "Helmet",
        [new("14% increased Strength", 1)]).Reasons).Contains("5-15%"))
    throw new Exception("Black Sun Crest guidance must identify the verified roll range.");
ExpectUnique("Hand of Wisdom and Action", "Gloves", 1, new("+24 to Dexterity", 1),
    new("+25 to [Intelligence|Intelligence]", 1));
ExpectUnique("Hand of Wisdom and Action", "Gloves", 0, new("+23 to Dexterity", 1),
    new("+25 to Intelligence", 1));
ExpectUnique("Hand of Wisdom and Action", "Gloves", 0, new AffixRules.Modifier("+24 to Dexterity and Intelligence", 1));
ExpectUnique("Hand of Wisdom and Action", "Gloves", 0, new("+24 to Dexterity", 1),
    new("+25 to Dexterity", 1), new("+25 to Intelligence", 1));
ExpectUnique("Aegis Aurora", "CrestShield", 1, new("290% increased Armour and Energy Shield", 1),
    new("+24% to all Elemental Resistances", 1));
ExpectUnique("Aegis Aurora", "Shield", 0, new("289% increased Armour and Energy Shield", 1),
    new("+25% to all Elemental Resistances", 1));
ExpectUnique("Aegis Aurora", "Shield", 0, new("300% increased Armour and Energy Shield", 1),
    new("+23% to all Elemental Resistances", 1));
ExpectUnique("Aegis Aurora", "Shield", 0, new("300% increased Armour and Energy Shield", 1),
    new("+25% to all Elemental Resistances", 1), new("+24% to all Elemental Resistances", 1));
ExpectUnique("Greentusk", "One Hand Sword", 1, new("14% increased Attack Speed", 1),
    new("+19 to Dexterity", 1));
ExpectUnique("Greentusk", "One Hand Sword", 0, new("13% increased Attack Speed", 1),
    new("+20 to Dexterity", 1));
ExpectUnique("Greentusk", "One Hand Sword", 0, new("15% increased Attack Speed", 1),
    new("+19 to Dexterity", 1), new("+20 to Dexterity", 1));
ExpectUnique("Ingenuity", "Belt", 1, new("28% increased bonuses gained from left Equipped Ring", 1),
    new("30% increased bonuses gained from right Equipped Ring", 1));
ExpectUnique("Ingenuity", "Belt", 0, new("27% increased bonuses gained from left Equipped Ring", 1),
    new("30% increased bonuses gained from right Equipped Ring", 1));
ExpectUnique("Ingenuity", "Belt", 0, new("30% increased bonuses gained from left Equipped Ring", 1),
    new("30% increased bonuses gained from left Equipped Ring", 1));
ExpectUnique("Ingenuity", "Ring", 0, new("30% increased bonuses gained from left Equipped Ring", 1),
    new("30% increased bonuses gained from right Equipped Ring", 1));
ExpectUnique("Ming\u2019s Heart", "Ring", 1, new AffixRules.Modifier("[Gain] 38% of Damage as Extra [Chaos] Damage", 1));
ExpectUnique("Ming's Heart", "Ring", 0, new AffixRules.Modifier("Gain 37% of Damage as Extra Chaos Damage", 1));
ExpectUnique("Ming's Heart", "Ring", 0, new AffixRules.Modifier("Gain 41% of Damage as Extra Chaos Damage", 1));
ExpectUnique("Ghostwrithe", "Body Armour", 1, new AffixRules.Modifier("+36% to [Resistances|Chaos Resistance]", 1));
ExpectUnique("Ghostwrithe", "Body Armour", 0, new AffixRules.Modifier("+35% to Chaos Resistance", 1));
ExpectUnique("Unknown", "Body Armour", 0, new AffixRules.Modifier("+37% to Chaos Resistance", 1));
ExpectUnique("Atziri's Disdain", "Helmet", 1,
    new AffixRules.Modifier("[StatGain|Gain] 14% of maximum Life as Extra maximum [EnergyShield|Energy Shield]", 1));
ExpectUnique("Atziri's Disdain", "Helmet", 0,
    new AffixRules.Modifier("Gain 13% of maximum Life as Extra maximum Energy Shield", 1));
ExpectUnique("Prism of Belief", "Jewel", 1, new AffixRules.Modifier("+3 to Level of all [Spark|Spark] Skills", 1));
ExpectUnique("Prism of Belief", "Jewel", 0, new AffixRules.Modifier("+2 to Level of all Spark Skills", 1));
ExpectUnique("Prism of Belief", "Ring", 0, new AffixRules.Modifier("+3 to Level of all Spark Skills", 1));
ExpectUnique("Unknown", "Jewel", 0, new AffixRules.Modifier("+3 to Level of all Spark Skills", 1));
ExpectUnique("Mageblood", "Belt", 1);
ExpectUnique("Headhunter", "Belt", 1);
ExpectUnique("Temporalis", "Body Armour", 1);
ExpectUnique("Pragmatism", "Body Armour", 1);
ExpectUnique("Kalandra\u2019s Touch", "Ring", 1);
ExpectUnique("Voices", "Jewel", 1);
ExpectUnique("Pale Sovereign\u2019s Demand", "Jewel", 1);
ExpectUnique("Morior Invictus", "Body Armour", 1);
ExpectUnique("The Fallen Formation", "Body Armour", 1);
ExpectUnique("The Vertex", "Helmet", 1);
ExpectUnique("Sine Aequo", "Gloves", 1);
ExpectUnique("Belmund's Bane", "Dagger", 1);
foreach (var (name, itemClass) in new (string Name, string ItemClass)[]
{
    ("Against the Darkness", "Jewel"), ("Grand Spectrum", "Jewel"), ("Tabula Rasa", "Body Armour"),
    ("The Master\u2019s Reach", "Gloves"), ("The Gnashing Sash", "Belt"),
    ("Runeseeker\u2019s Call", "Wand"), ("Makoto", "Two Hand Sword")
})
{
    ExpectUnique(name, itemClass, 1);
    ExpectUnique(name, "Ring", 0);
    if (!string.Join(" ", AffixRules.EvaluateUnique(name, itemClass, []).Reasons).Contains("Price-check"))
        throw new Exception($"{name} should include specific price-check guidance.");
}
ExpectUnique("Pale Sovereign's Demand", "Ring", 0);
ExpectUnique("The Vertex", "Body Armour", 0);
ExpectUnique("Mageblood", "Ring", 0);
ExpectUnique("Voices", "Belt", 0);
var chase = AffixRules.EvaluateUnique("Mageblood", "Belt", []);
if (!string.Join(" ", chase.Reasons).Contains("regardless of roll") ||
    string.Join(" ", chase.Reasons).Contains("High roll is not a price"))
    throw new Exception("Name-based unique flags must not claim to have checked a high roll.");
var prism = AffixRules.EvaluateUnique("Prism of Belief", "Jewel", [new("+3 to Level of all Spark Skills", 1)]);
if (!string.Join(" ", prism.Reasons).Contains("exact skill"))
    throw new Exception("Prism guidance must distinguish the named skill when price-checking.");

var leftRingWarnings = AffixRules.SwapChanges(
    [new("+15% to all Elemental Resistances", 1), new("+20 to [Strength] and [Dexterity]", 1)],
    [new("+20% to Fire Resistance", 1), new("+10% to Cold and Lightning Resistances", 1), new("+5 to all Attributes", 1)], false);
var leftRingText = string.Join(" ", leftRingWarnings);
if (!leftRingText.Contains("-5% Cold") ||
    !leftRingText.Contains("-5% Lightning") || !leftRingText.Contains("-15 Strength") ||
    !leftRingText.Contains("-15 Dexterity") || leftRingText.Contains("Fire") || leftRingText.Contains("Intelligence"))
    throw new Exception($"Swap comparison failed to calculate recognized losses: {leftRingText}");
if (AffixRules.SwapChanges([new("+20 to Strength while on Low Life", 1)], [], false).Count != 0)
    throw new Exception("Conditional bonuses must not be interpreted as flat bonuses.");
if (AffixRules.SwapChanges([new("-10% to Fire Resistance", 1)], [], false).Count != 0)
    throw new Exception("Removing a negative modifier is not a loss.");
if (!string.Join(" ", AffixRules.SwapChanges([], [new("-10% to Fire Resistance", 1)], false)).Contains("-10% Fire"))
    throw new Exception("Adding a negative resistance should warn.");
AffixRules.Modifier[] oldComparison =
[
    new("+100 to maximum Life", 1), new("+40 to maximum Mana", 1),
    new("25% increased Movement Speed", 1), new("+2 to Level of all Spell Skills", 1),
    new("+20% to Fire Resistance", 1), new("+10 to Strength", 1)
];
AffixRules.Modifier[] newComparison =
[
    new("+140 to maximum Life", 1), new("+20 to Spirit", 1),
    new("30% increased Movement Speed", 1), new("+3 to Level of all Spell Skills", 1),
    new("+10% to Fire Resistance", 1), new("+20 to Strength while on Low Life", 1)
];
var comparisonGains = string.Join(" ", AffixRules.SwapChanges(oldComparison, newComparison, true));
var comparisonLosses = string.Join(" ", AffixRules.SwapChanges(oldComparison, newComparison, false));
if (!comparisonGains.Contains("+40 maximum Life") || !comparisonGains.Contains("+20 Spirit") ||
    !comparisonGains.Contains("+5% Movement Speed") || !comparisonGains.Contains("+1 Spell Skills") ||
    comparisonGains.Contains("Strength") || !comparisonLosses.Contains("-40 maximum Mana") ||
    !comparisonLosses.Contains("-10% Fire") || !comparisonLosses.Contains("-10 Strength"))
    throw new Exception($"Recognized comparison gains and losses are incorrect: {comparisonGains} | {comparisonLosses}");
if (!string.Join(" ", AffixRules.SwapChanges([new("-10% to Fire Resistance", 1)], [], true)).Contains("+10% Fire"))
    throw new Exception("Removing a negative resistance should be shown as a gain.");
if (AffixRules.SwapChanges([new("+10 to maximum Life", 1)], [new("+10 to maximum Life", 1)], true).Count != 0)
    throw new Exception("Unchanged modifiers must not be reported as gains.");
var skillGains = string.Join(" ", AffixRules.SwapChanges(
    [new("+1 to Level of all Attack Skills", 1)],
    [new("+3 to Level of all [Melee|Melee] Skills", 1), new("+2 to Level of all Attack Skills", 1)], true));
if (!skillGains.Contains("+3 Melee Skills") || !skillGains.Contains("+1 Attack Skills"))
    throw new Exception($"Recognized skill-level categories must be compared separately: {skillGains}");
AffixRules.Modifier[] oldCombat =
[
    new("30% increased [Spell Damage]", 1), new("20% increased Cast Speed", 1),
    new("25% increased Critical Hit Chance", 1), new("+200 to Accuracy Rating", 1),
    new("Minions have 10% increased Attack and Cast Speed", 1), new("10% reduced Movement Speed", 1)
];
AffixRules.Modifier[] newCombat =
[
    new("10% increased Spell Damage", 1), new("30% increased Cast Speed", 1),
    new("35% increased Critical Hit Chance", 1), new("+100 to Accuracy Rating", 1),
    new("Minions have 5% increased Attack Speed", 1), new("Minions have 12% increased Cast Speed", 1),
    new("5% increased Movement Speed", 1), new("50% increased Spell Damage while on Full Energy Shield", 1)
];
var combatGains = string.Join(", ", AffixRules.SwapChanges(oldCombat, newCombat, true));
var combatLosses = string.Join(", ", AffixRules.SwapChanges(oldCombat, newCombat, false));
if (!combatGains.Contains("+15% Movement Speed") || !combatGains.Contains("+10% inc. Cast Speed") ||
    !combatGains.Contains("+10% inc. Critical Hit Chance") || !combatGains.Contains("+2% inc. Minion Cast Speed") ||
    !combatLosses.Contains("-20% inc. Spell Damage") || !combatLosses.Contains("-100 Accuracy Rating") ||
    !combatLosses.Contains("-5% inc. Minion Attack Speed") || combatGains.Contains("Spell Damage"))
    throw new Exception($"Combat modifiers must be compared separately without treating conditional bonuses as unconditional: {combatGains} | {combatLosses}");
if (!string.Join(" ", AffixRules.SwapChanges([new("20% increased Fire Damage", 1)],
        [new("10% reduced Fire Damage", 1)], false)).Contains("-30% inc. Fire Damage") ||
    !string.Join(" ", AffixRules.SwapChanges([new("-20 to Accuracy Rating", 1)], [], true)).Contains("+20 Accuracy Rating"))
    throw new Exception("Reduced modifiers and negative accuracy must be compared with the correct sign.");
var recoveryAndRarity = AffixRules.SwapSection("Amulet", "Amulet1",
    [new("23% increased Mana Regeneration Rate", 1), new("20% increased Rarity of Items found", 1)],
    [new("10% reduced Mana Regeneration Rate", 1), new("15% increased Life Regeneration Rate", 1),
     new("30% increased Rarity of Items found", 1), new("40% increased Mana Regeneration Rate while on Low Life", 1)],
    [], null, null, [], showResistances: false);
if (!recoveryAndRarity[1].Text.Contains("+15% inc. Life Regeneration Rate") ||
    !recoveryAndRarity[1].Text.Contains("+10% inc. Rarity of Items found") ||
    !recoveryAndRarity[2].Text.Contains("-33% inc. Mana Regeneration Rate") ||
    !recoveryAndRarity.Any(x => x.Text.Contains("Added (not evaluated): 40% increased Mana Regeneration Rate while on Low Life")))
    throw new Exception("Recovery and rarity changes must preserve signs and keep conditional modifiers unevaluated.");
var bowChanges = AffixRules.SwapSection("Off-hand", "Quiver",
    [new("30% increased Damage with Bow Skills", 1)],
    [new("10% increased Damage with Bow Skills", 1), new("25% increased Damage with Bow Skills while moving", 1)],
    [], null, null, [], showResistances: false);
if (!bowChanges[2].Text.Contains("-20% inc. Damage with Bow Skills") ||
    !bowChanges.Any(x => x.Text.Contains("Added (not evaluated): 25% increased Damage with Bow Skills while moving")))
    throw new Exception("Bow-skill damage must compare unconditional modifiers without including conditional ones.");
AffixRules.Modifier[] oldFlatAttack =
    [new("Adds 10 to 30 [Fire|Fire] Damage to Attacks", 1), new("Adds 3 to 5 Cold Damage to Attacks", 1)];
AffixRules.Modifier[] newFlatAttack =
    [new("Adds 15 to 25 Fire damage to Attacks", 1), new("Adds 2 to 4 Lightning damage to Attacks", 1)];
var flatAttackGains = string.Join(", ", AffixRules.SwapChanges(oldFlatAttack, newFlatAttack, true));
var flatAttackLosses = string.Join(", ", AffixRules.SwapChanges(oldFlatAttack, newFlatAttack, false));
if (!flatAttackGains.Contains("+5 min Fire attack damage") ||
    !flatAttackGains.Contains("+2 min / +4 max Lightning attack damage") ||
    !flatAttackLosses.Contains("-5 max Fire attack damage") ||
    !flatAttackLosses.Contains("-3 min / -5 max Cold attack damage"))
    throw new Exception($"Attack damage minimum and maximum changes must be reported independently: {flatAttackGains} | {flatAttackLosses}");
AffixRules.Modifier[] oldDefence =
    [new("+20 to [Evasion Rating]", 1), new("20% increased Armour and Evasion", 1)];
AffixRules.Modifier[] newDefence =
    [new("+58 to Evasion Rating", 1), new("30% increased Evasion Rating", 1), new("+40 to maximum Energy Shield", 1)];
var defenceGains = string.Join(", ", AffixRules.SwapChanges(oldDefence, newDefence, true));
var defenceLosses = string.Join(", ", AffixRules.SwapChanges(oldDefence, newDefence, false));
if (!defenceGains.Contains("+38 Evasion Rating (item mod)") ||
    !defenceGains.Contains("+40 Energy Shield (item mod)") ||
    !defenceGains.Contains("+10% inc. Evasion (item mod)") ||
    !defenceLosses.Contains("-20% inc. Armour (item mod)"))
    throw new Exception($"Defence modifiers must be compared as item mods, not character totals: {defenceGains} | {defenceLosses}");
if (!string.Join(" ", AffixRules.LevelRequirementWarnings(60, 65)).Contains("requires level 65; your character is level 60") ||
    AffixRules.LevelRequirementWarnings(65, 65).Count != 0 ||
    AffixRules.LevelRequirementWarnings(null, 65).Count != 0 ||
    AffixRules.LevelRequirementWarnings(60, 101).Count != 0)
    throw new Exception("Level warnings must use valid, readable levels and only flag an unmet requirement.");
if (AffixRules.RingComparisonUnavailable(false, false, false) != null ||
    !AffixRules.RingComparisonUnavailable(false, true, false).Contains("reflected") ||
    !AffixRules.RingComparisonUnavailable(false, false, true).Contains("reflected") ||
    !AffixRules.RingComparisonUnavailable(true, false, false).Contains("reflected") ||
    !AffixRules.RingComparisonUnavailable(false, null, false).Contains("unreadable") ||
    !AffixRules.RingComparisonUnavailable(null, false, false).Contains("unreadable"))
    throw new Exception("Ring comparisons must stop for reflecting or unreadable rings on either side.");
if (AffixRules.IngenuityComparisonUnavailable("Ring", false, false) != null ||
    !AffixRules.IngenuityComparisonUnavailable("Ring", false, true).Contains("Ingenuity") ||
    !AffixRules.IngenuityComparisonUnavailable("Belt", true, false).Contains("Ingenuity") ||
    !AffixRules.IngenuityComparisonUnavailable("Belt", false, true).Contains("Ingenuity") ||
    !AffixRules.IngenuityComparisonUnavailable("Ring", false, null).Contains("unreadable") ||
    !AffixRules.IngenuityComparisonUnavailable("Belt", null, false).Contains("unreadable") ||
    AffixRules.IngenuityComparisonUnavailable("Helmet", null, null) != null)
    throw new Exception("Ring and belt comparisons must stop when Ingenuity changes ring effects or belt identity is unknown.");
if (!string.Join(" ", AffixRules.CraftAffixOverview(false,
        [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix]))
        .Contains("2 recognized prefix(es), 1 suffix(es)") ||
    !string.Join(" ", AffixRules.CraftAffixOverview(false,
        [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix]))
        .Contains("up to 1 prefix and 2 suffix spaces") ||
    !string.Join(" ", AffixRules.CraftAffixOverview(true,
        [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix]))
        .Contains("up to 0 prefix and 0 suffix spaces") ||
    !string.Join(" ", AffixRules.CraftAffixOverview(true, [AffixRules.CraftAffix.Prefix, null])).Contains("unavailable") ||
    !string.Join(" ", AffixRules.CraftAffixOverview(true, [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Prefix])).Contains("unavailable") ||
    !string.Join(" ", AffixRules.CraftAffixOverview(false, [])).Contains("unavailable"))
    throw new Exception("Crafting affix counts must reject unreadable and impossible data.");
AffixRules.Modifier[] spiritOld = [new("+40 to Spirit", 1)];
AffixRules.Modifier[] spiritNew = [new("+20 to Spirit", 1)];
if (!string.Join(" ", AffixRules.SpiritSwapWarnings("Amulet", 10, spiritOld, spiritNew)).Contains("losing 20 Spirit exceeds 10") ||
    AffixRules.SpiritSwapWarnings("Amulet", 20, spiritOld, spiritNew).Count != 0 ||
    AffixRules.SpiritSwapWarnings("Amulet", 0, spiritNew, spiritOld).Count != 0 ||
    !string.Join(" ", AffixRules.SpiritSwapWarnings("Amulet", null, spiritOld, spiritNew)).Contains("unreserved Spirit unavailable") ||
    !string.Join(" ", AffixRules.SpiritSwapWarnings("Amulet", -1, spiritOld, spiritNew)).Contains("unreserved Spirit unavailable"))
    throw new Exception("Spirit swap warnings must check losses against readable unreserved Spirit without inventing zero.");
if (!string.Join(" ", AffixRules.SpiritSwapWarnings("Amulet", 10,
        [new("+40 to Spirit", 1)], [new("+20 to Spirit while on Low Life", 1)])).Contains("Spirit impact unavailable") ||
    !string.Join(" ", AffixRules.SpiritSwapWarnings("Amulet", 10,
        [new("<unknown MysteryStat:1>", 1)], [])).Contains("Spirit impact unavailable"))
    throw new Exception("Unsupported Spirit or untranslated modifiers must make Spirit impact unavailable.");
var spellSkillHint = string.Join(" ", AffixRules.SkillBarHints(
    [new("+2 to Level of all Spell Skills", 1)], new(true, false)));
if (!spellSkillHint.Contains("spell") || !spellSkillHint.Contains("main skill") ||
    AffixRules.SkillBarHints([new("+2 to Level of all Spell Skills", 1)], new(false, true)).Count != 0 ||
    AffixRules.SkillBarHints([new("+2 to Level of all Spell Skills", 1)], null).Count != 0 ||
    AffixRules.SkillBarHints([new("+2 to Level of all Melee Skills", 1)], new(false, true)).Count != 0 ||
    !string.Join(" ", AffixRules.SkillBarHints([new("+1 to Level of all Attack Skills", 1)], new(false, true))).Contains("attack"))
    throw new Exception("Skill bar hints must only report positively matched, supported categories.");
AffixRules.Modifier[] oldSkillLevels = [new("+2 to Level of all Spell Skills", 1), new("+1 to Level of all Attack Skills", 1)];
AffixRules.Modifier[] newSkillLevels = [new("+3 to Level of all Spell Skills", 1), new("+1 to Level of all Attack Skills", 1)];
var skillGainHint = string.Join(" ", AffixRules.SkillBarGainHints(oldSkillLevels, newSkillLevels, new(true, true)));
AffixRules.SkillBarEntry[] skillEntries = [new("Fireball", true, false), new("Fireball", true, false),
    new("Strike", false, true), new("Ice Nova", true, false)];
var namedSkillHint = string.Join(" ", AffixRules.SkillBarGainHints(oldSkillLevels, newSkillLevels, new(true, true), skillEntries));
if (!namedSkillHint.Contains("Fireball, Ice Nova") || namedSkillHint.Contains("Strike") ||
    !namedSkillHint.Contains("check the skill and weapon set") ||
    AffixRules.SkillBarGainHints(oldSkillLevels, oldSkillLevels, new(true, true), skillEntries).Count != 0)
    throw new Exception("Named skill examples must match the gained category without asserting an upgrade.");
if (!skillGainHint.Contains("spell") || skillGainHint.Contains("attack") || !skillGainHint.Contains("weapon set") ||
    AffixRules.SkillBarGainHints(oldSkillLevels, newSkillLevels, new(false, true)).Count != 0 ||
    AffixRules.SkillBarGainHints(oldSkillLevels, newSkillLevels, null).Count != 0 ||
    AffixRules.SkillBarGainHints(newSkillLevels, oldSkillLevels, new(true, true)).Count != 0 ||
    AffixRules.SkillBarGainHints(oldSkillLevels, oldSkillLevels, new(true, true)).Count != 0 ||
    AffixRules.SkillBarGainHints([], [new("+2 to Level of all Spell Skills while on Low Life", 1)], new(true, false)).Count != 0 ||
    !string.Join(" ", AffixRules.SkillBarGainHints([], newSkillLevels, new(true, true))).Contains("spell and attack") ||
    !string.Join(" ", AffixRules.SkillBarGainHints([], [new("+1 to Level of all Attack Skills", 1)], new(false, true))).Contains("attack"))
    throw new Exception("Skill-bar swap hints require a recognized gain and a matching readable category.");
if (!string.Join(" ", AffixRules.SkillBarHints([new("25% increased Spell Damage", 1)], new(true, false))).Contains("spell") ||
    !string.Join(" ", AffixRules.SkillBarGainHints(
        [new("10% increased Attack Speed", 1)], [new("15% increased Attack Speed", 1)], new(false, true))).Contains("attack") ||
    AffixRules.SkillBarGainHints([], [new("15% increased Attack Speed", 1, true)], new(false, true)).Count != 0 ||
    AffixRules.SkillBarGainHints([], [new("15% increased Accuracy Rating", 1, true)], new(false, true)).Count != 0 ||
    AffixRules.SkillBarGainHints([], [new("15% increased Cast Speed while on Low Life", 1)], new(true, false)).Count != 0 ||
    AffixRules.SkillBarHints([new("25% increased Spell Damage", 1)], new(false, true)).Count != 0)
    throw new Exception("Build hints must use supported global modifiers and the matching skill category only.");
var emptyGearHint = string.Join(" ", AffixRules.EmptyGearHints(
    [("helmet", 0), ("amulet", 1), ("left ring", null), ("right ring", 0), ("belt", -1)]));
if (!emptyGearHint.Contains("helmet, right ring") || emptyGearHint.Contains("amulet") ||
    emptyGearHint.Contains("left ring") || emptyGearHint.Contains("belt") ||
    !emptyGearHint.Contains("if your build") ||
    !emptyGearHint.Contains("Some gear slots are unavailable") ||
    AffixRules.EmptyGearHints([("helmet", 1), ("amulet", 1)]).Count != 0 ||
    !string.Join(" ", AffixRules.EmptyGearHints([("helmet", null), ("amulet", 1)])).Contains("unavailable") ||
    AffixRules.EmptyGearHints([("helmet", 0), ("helmet", 1)]).Any(x => x.Contains("Empty gear")))
    throw new Exception("Gear guidance must only name unambiguously empty readable slots.");
var prismMatch = string.Join(" ", AffixRules.PrismSkillBarHints(
    [new("+3 to Level of all [Spark|Spark] Skills", 1)], ["Spark", "Flame Wall"]));
if (!prismMatch.Contains("includes Spark") || !prismMatch.Contains("verify") ||
    AffixRules.PrismSkillBarHints([new("+3 to Level of all Spark Skills", 1)], ["Sparkling Bolt"]).Count != 0 ||
    AffixRules.PrismSkillBarHints([new("+3 to Level of all Spark Skills", 1)], null).Count != 0 ||
    AffixRules.PrismSkillBarHints([new("+2 to Level of all Spark Skills", 1)], ["Spark"]).Count != 1 ||
    AffixRules.PrismSkillBarHints([new("+4 to Level of all Spark Skills", 1)], ["Spark"]).Count != 0)
    throw new Exception("Prism skill hints must only match exact names for supported rolls.");
var priceHints = string.Join(" ", AffixRules.PriceCheckHints("Ring",
    [new("+120 to maximum Life", 54), new("+41% to [Resistances|Fire Resistance]", 82),
     new("+24% to Chaos Resistance", 81)]));
if (!priceHints.Contains("+120 to maximum Life") || !priceHints.Contains("+41% to Fire Resistance") ||
    priceHints.Contains("Chaos") || !priceHints.Contains("minimum") ||
    AffixRules.PriceCheckHints("Ring", [new("+119 to maximum Life", 46), new("<unknown Mystery:1>", 1)]).Count != 0)
    throw new Exception("Trade hints must use at most two readable, supported premium rolls.");
if (!AffixRules.ItemVerdict(1, false, true, true, true).Text.Contains("crafting risks") ||
    !AffixRules.ItemVerdict(1, false, true, false, true).Text.Contains("price-check") ||
    !AffixRules.ItemVerdict(0, false, true, false, true).Text.Contains("not a sell or upgrade verdict") ||
    !AffixRules.ItemVerdict(0, true, false, false, true).Text.Contains("disabled") ||
    AffixRules.ItemVerdict(1, false, true, true, false).Tone != AffixRules.InsightTone.Warning)
    throw new Exception("Item verdicts must distinguish crafting, screening, disabled unique stars and unreadable modifiers.");
AffixRules.Attributes currentAttributes = new(245, 165, 95);
if (!AffixRules.IsSocketedSkillGemPath("Metadata/Items/Gems/SkillGemSpark") ||
    AffixRules.IsSocketedSkillGemPath("Metadata/Items/Gems/SkillGemUncutTier10") ||
    AffixRules.IsSocketedSkillGemPath("Metadata/Items/Gems/SkillGemPlayerDefault") ||
    AffixRules.IsSocketedSkillGemPath("Metadata/Items/Gems/SkillGemUnusable") ||
    AffixRules.IsSocketedSkillGemPath("Metadata/Items/Gems/SupportGemFastForward") ||
    AffixRules.IsSocketedSkillGemPath(null))
    throw new Exception("Only real skill gems should be considered for socketed gem requirements.");
AffixRules.GearRequirement[] gearRequirements =
[
    new("Ring1", "old ring", new(240, 0, 0)),
    new("Gloves1", "gloves", new(230, 0, 0)),
    new("Boots1", "boots", new(0, 160, 0)),
    new("<candidate>", "new item", new(0, 0, 110))
];
var attributeBuffer = string.Join(" ", AffixRules.AttributeBufferHints(currentAttributes,
    [new("Gloves1", "gloves", new(230, 0, 0)), new("Boots1", "boots", new(0, 160, 0))]));
var attributeShortfall = string.Join(" ", AffixRules.AttributeBufferHints(currentAttributes,
    [new("Boots1", "boots", new(0, 170, 0))]));
if (!attributeBuffer.Contains("boots needs 160 Dexterity") || !attributeBuffer.Contains("estimated buffer 5") ||
    !attributeBuffer.Contains("skill requirements") || !attributeShortfall.Contains("estimated shortfall 5") ||
    AffixRules.AttributeBufferHints(null, gearRequirements).Count != 0 ||
    AffixRules.AttributeBufferHints(currentAttributes, [new("Gloves1", "gloves", new(200, 0, 0))]).Count != 0 ||
    AffixRules.AttributeBufferHints(currentAttributes, []).Count != 0)
    throw new Exception("Gear attribute guidance must identify only a tight readable requirement buffer.");
var gemWarning = string.Join(" ", AffixRules.AttributeRequirementWarnings("Ring", "Ring1", currentAttributes,
    [new("+10 to Dexterity", 1)], [],
    [new("<socketed skill>", "a socketed skill gem", new(0, 160, 0))]));
if (!gemWarning.Contains("estimated Dexterity 155; a socketed skill gem needs 160"))
    throw new Exception("Readable socketed skill-gem requirements must be included in attribute-loss warnings.");
var requirementWarnings = string.Join(" ", AffixRules.AttributeRequirementWarnings(
    "Left ring", "Ring1", currentAttributes,
    [new("+30 to Strength", 1), new("+10 to Dexterity", 1)],
    [new("+5 to Strength", 1)], gearRequirements));
if (!requirementWarnings.Contains("estimated Strength 220; gloves needs 230") ||
    !requirementWarnings.Contains("estimated Dexterity 155; boots needs 160") ||
    !requirementWarnings.Contains("new item needs 110 Intelligence (current 95)") ||
    requirementWarnings.Contains("old ring needs"))
    throw new Exception($"Swap requirement warning failed: {requirementWarnings}");
var otherRingRequirements = string.Join(" ", AffixRules.AttributeRequirementWarnings(
    "Right ring", "Ring2", currentAttributes,
    [new("+30 to Strength", 1)], [new("+5 to Strength", 1)], gearRequirements));
if (!otherRingRequirements.Contains("old ring needs 240"))
    throw new Exception("The other ring's requirements must remain when comparing the right ring.");
if (AffixRules.AttributeRequirementWarnings("Belt", "Belt1", currentAttributes,
        [new("+10 to Strength", 1)], [new("+10 to Strength", 1)],
        [new("Gloves1", "gloves", new(245, 0, 0))]).Count != 0)
    throw new Exception("No direct attribute loss must not produce an estimated gear-break warning.");
var attributeSection = AffixRules.SwapSection("Left ring", "Ring1",
    [new("+30 to Strength", 1), new("+10 to Dexterity", 1)],
    [new("+5 to Strength", 1)], [], null, currentAttributes, gearRequirements, false);
if (!attributeSection.Any(x => x.Text.Contains("Strength 220, Dexterity 155, Intelligence 95") &&
                               x.Text.Contains("direct modifiers only")) ||
    !attributeSection.Any(x => x.Text.Contains("skill requirements") && x.Tone == AffixRules.InsightTone.Warning))
    throw new Exception("Attribute comparisons must show direct estimates and explain their limitations.");
var uncertainAttributes = AffixRules.ProjectAttributes(currentAttributes,
    [new("+30 to Strength", 1), new("+20 to Strength while on Low Life", 1),
     new("+10 to Dexterity", 1)], []);
if (uncertainAttributes[0].DirectChange != null || uncertainAttributes[1].DirectChange != -10 ||
    uncertainAttributes[2].DirectChange != 0)
    throw new Exception("Unsupported attribute effects must leave affected estimates unavailable.");
var uncertainWarnings = string.Join(" ", AffixRules.AttributeRequirementWarnings(
    "Left ring", "Ring1", currentAttributes,
    [new("+30 to Strength", 1), new("+20 to Strength while on Low Life", 1), new("+10 to Dexterity", 1)],
    [], gearRequirements));
if (uncertainWarnings.Contains("estimated Strength") || !uncertainWarnings.Contains("estimated Dexterity 155") ||
    !uncertainWarnings.Contains("new item needs 110 Intelligence"))
    throw new Exception("Unknown effects must suppress only affected estimates, not direct unmet requirements.");
var unknownAttributeSection = AffixRules.SwapSection("Left ring", "Ring1",
    [new("<unknown MysteryStat:12>", 1), new("+30 to Strength", 1)], [], [], null,
    currentAttributes, gearRequirements, false);
if (!unknownAttributeSection.Any(x => x.Text.Contains("Strength unavailable, Dexterity unavailable, Intelligence unavailable")) ||
    unknownAttributeSection.Any(x => x.Text.Contains("estimated Strength")))
    throw new Exception("Untranslated modifiers must not produce precise attribute estimates.");
if (AffixRules.ProjectAttributes(currentAttributes, [], [new("10% increased Attributes", 1)])
    .Any(x => x.DirectChange != null))
    throw new Exception("Unsupported all-attribute effects must make each attribute estimate unavailable.");
AffixRules.ResistanceReading[] currentResistances =
[
    new("Fire", 75, null, 109), new("Cold", 75, null, 80),
    new("Lightning", 75, null, 84), new("Chaos", 56, null, 56)
];
AffixRules.TryTranslateKnownStat("recover_%_maximum_life_on_kill", [-1], out var lifeOnKillPenalty);
AffixRules.TryTranslateKnownStat("recover_%_maximum_mana_on_kill", [-1], out var manaOnKillPenalty);
AffixRules.TryTranslateKnownStat("local_unique_greentusk", [1], out var greentuskEffect);
AffixRules.TryTranslateStatlessMod("BucklerImplicitDisplayParry1", 0, 0, out var parryDisplay);
var observedUniqueSwap = AffixRules.SwapSection("Shield", "Offhand1",
    [new(lifeOnKillPenalty, 1), new(manaOnKillPenalty, 1), new(parryDisplay, 1), new("+20% to Fire Resistance", 1)],
    [new(greentuskEffect, 1), new("+10% to Cold Resistance", 1)], currentResistances, null, null, []);
if (observedUniqueSwap[4].Text != "Fire 89%" || observedUniqueSwap[5].Text != "Cold 90%" ||
    !observedUniqueSwap.Any(line => line.Text.Contains("Lose 1% of maximum Life on Kill")) ||
    !observedUniqueSwap.Any(line => line.Text.Contains("Engage applies Parried on Hit while in Off-hand")))
    throw new Exception("Verified live unique effects must stay visible without blocking resistance estimates.");
AffixRules.TryTranslateKnownStat("non_skill_base_all_damage_%_to_gain_as_fire_with_attacks", [18], out var goldshaperFire);
AffixRules.TryTranslateKnownStat("unique_goldshaper_apply_molten_gold_on_hit_if_heavy_stunned_an_enemy_in_past_10_seconds", [1], out var goldshaperEffect);
AffixRules.TryTranslateKnownStat("slams_create_jagged_ground_chance_%", [25], out var jaggedGround);
var goldshaperSwap = AffixRules.SwapSection("Main hand", "Weapon1", [],
    [new(goldshaperFire, 1, true), new(goldshaperEffect, 1, true), new(jaggedGround, 1, true),
     new("+31% to Fire Resistance", 1)], currentResistances, null, null, []);
if (goldshaperSwap[4].Text != "Fire 140%" || goldshaperSwap[5].Text != "Cold 80%" ||
    !goldshaperSwap.Any(line => line.Text.Contains("Attacks Gain 18% of Damage as Extra Fire Damage")) ||
    !goldshaperSwap.Any(line => line.Text.Contains("25% chance for Slam Skills to create Jagged Ground")))
    throw new Exception("Observed Goldshaper effects must remain visible without blocking resistance estimates.");
if (AffixRules.SelectJewelIndex(0, 0) != -1 ||
    AffixRules.SelectJewelIndex(3, -1) != 2 || AffixRules.SelectJewelIndex(3, 4) != 1 ||
    !AffixRules.IsRegularJewelBase("Ruby") || AffixRules.IsRegularJewelBase("Time-Lost Ruby"))
    throw new Exception("Passive jewel cycling must wrap and exclude special jewel bases.");
var jewelSwap = AffixRules.JewelSwapSection(
    new(4, "Ruby", [new("12% increased Damage with Swords", 1), new("3% increased Attack Speed", 1)]),
    [new("9% increased Damage with Swords", 1), new("4% increased Cast Speed", 1),
     new("Minions deal 10% increased Damage", 1), new("Gain 1 Rage on Melee Hit", 1)]);
if (jewelSwap[0].Text != "Passive jewel (Ruby, index 4)" ||
    !jewelSwap.Any(line => line.Tone == AffixRules.InsightTone.Gain &&
        line.Text.Contains("+4% inc. Cast Speed") && line.Text.Contains("+10% inc. Minion Damage")) ||
    !jewelSwap.Any(line => line.Tone == AffixRules.InsightTone.Loss &&
        line.Text.Contains("-3% inc. Damage with Swords") && line.Text.Contains("-3% inc. Attack Speed")) ||
    !jewelSwap.Any(line => line.Text.Contains("Gain 1 Rage on Melee Hit")) ||
    !jewelSwap.Any(line => line.Tone == AffixRules.InsightTone.Warning && line.Text.Contains("not evaluated")) ||
    jewelSwap.Any(line => line.Text.Contains("Resistances after swap")))
    throw new Exception("Jewel comparison must show item-mod deltas, unsupported effects and limitations.");
var zeroFire = AffixRules.ResolveResistanceZeros(
    [new("Fire", null, null), new("Cold", 75, null, 86), new("Lightning", 75, null, 83), new("Chaos", 12, null, 12)]);
var zeroFireSwap = AffixRules.ProjectResistances(zeroFire, [new("+45% to Fire Resistance", 1)], []);
if (zeroFire[0].Current != 0 || zeroFire[0].Uncapped != 0 || zeroFireSwap[0].Uncapped != -45)
    throw new Exception("A zero omitted from a coherent resistance snapshot must project from zero.");
var incompleteResistanceSnapshot = AffixRules.ResolveResistanceZeros(
    [new("Fire", null, null), new("Cold", 75, null, 86), new("Lightning", null, null), new("Chaos", null, null)]);
var cappedWithoutUncapped = AffixRules.ResolveResistanceZeros(
    [new("Fire", 75, null), new("Cold", 75, null, 86), new("Lightning", 75, null, 83), new("Chaos", 12, null, 12)]);
var observedReadings = AffixRules.ResolveResistanceZeros(
    [new("Fire", 75, null), new("Cold", 75, null, 75),
     new("Lightning", 75, null, 95), new("Chaos", 71, null, 118)]);
var observedHelmet = AffixRules.SwapSection("Helmet", "Helm1", [new("40% increased [Armour|Armour]", 1)],
    [new("+10% to [Resistances|Cold Resistance]", 1)], observedReadings, null, null, []);
if (observedHelmet[4].Text != "Fire unavailable" || observedHelmet[5].Text != "Cold 85%" ||
    observedHelmet[6].Text != "Lightning 95%" || observedHelmet[7].Text != "Chaos 118%")
    throw new Exception("The observed capped-fire snapshot must not guess its missing uncapped value or hide other readable resistances.");
var observedUntranslatedBelt = AffixRules.SwapSection("Belt", "Belt1",
    [new("+34% to [Resistances|Lightning Resistance]", 1), new("<unknown VirtualCharmEffectPct:30>", 1)],
    [new("+37% to [Resistances|Cold Resistance]", 1)], observedReadings, null, null, []);
var observedBeltResistances = observedUntranslatedBelt.Where(x => x.Tone is AffixRules.InsightTone.Fire or
    AffixRules.InsightTone.Cold or AffixRules.InsightTone.Lightning or AffixRules.InsightTone.Chaos).ToArray();
if (observedBeltResistances.Length != 4 || !observedBeltResistances.All(x => x.Text.EndsWith(" unavailable")))
    throw new Exception("An observed untranslated belt modifier must not produce certain resistance projections.");
if (!AffixRules.TryTranslateKnownStat("flask_charges_gained_+%", [27], out var flaskCharges) ||
    flaskCharges != "27% increased Flask Charges gained" ||
    !AffixRules.TryTranslateKnownStat("flask_charges_gained_+%", [28], out var unsupportedFlaskCharges) ||
    unsupportedFlaskCharges != null)
    throw new Exception("The observed flask-charge fallback must not guess unverified values.");
var flaskBelt = AffixRules.ProjectResistances(currentResistances,
    [new(flaskCharges, 1), new("+10% to Fire Resistance", 1)], []);
if (flaskBelt[0].Uncapped != 99 || !flaskBelt.All(x => x.Uncapped.HasValue))
    throw new Exception("The verified flask modifier must not make unrelated resistances unavailable.");
if (!AffixRules.TryTranslateKnownStat("skill_speed_+%", [10], out var skillSpeed) ||
    skillSpeed != "10% increased Skill Speed" ||
    !AffixRules.TryTranslateKnownStat("skill_speed_+%", [11], out var unsupportedSkillSpeed) ||
    unsupportedSkillSpeed != null ||
    !string.Join(" ", AffixRules.SwapChanges([], [new(skillSpeed, 1)], true)).Contains("+10% inc. Skill Speed") ||
    !string.Join(" ", AffixRules.SkillBarGainHints([], [new(skillSpeed, 1)], new(true, true))).Contains("spell and attack"))
    throw new Exception("Observed skill-speed translations must be conservative and appear in comparisons.");
AffixRules.TryTranslateKnownStat("pinned_consumptions_+_vs_rare_or_unique_enemies", [1], out var pinText);
var observedGloveSnapshot = AffixRules.SwapSection("Gloves", "Gloves1",
    [new(pinText, 1), new("+33% to [Resistances|Cold Resistance]", 1), new("+81 to maximum Life", 1)],
    [], [new("Fire", 75, null, 75), new("Cold", 75, null, 95),
         new("Lightning", 75, null, 118), new("Chaos", 71, null, 71)], null, null, []);
if (observedGloveSnapshot[4].Text != "Fire 75%" || observedGloveSnapshot[5].Text != "Cold 62%" ||
    observedGloveSnapshot[6].Text != "Lightning 118%" || observedGloveSnapshot[7].Text != "Chaos 71%" ||
    !observedGloveSnapshot.Any(x => x.Text.Contains("Cold 75% to 62% (estimated)")))
    throw new Exception("The verified non-resistance glove stat must not block projections or hide its cold-resistance risk.");
var invalidSnapshot = AffixRules.ResolveResistanceZeros(
    [new("Fire", null, null), new("Cold", 75, null, 86), new("Lightning", 9999, null, 83), new("Chaos", 12, null, 12)]);
if (incompleteResistanceSnapshot[0].Uncapped.HasValue || cappedWithoutUncapped[0].Uncapped.HasValue ||
    invalidSnapshot[0].Uncapped.HasValue ||
    AffixRules.ResolveResistanceZeros([new("Fire", null, null), new("Cold", null, null),
        new("Lightning", null, null), new("Chaos", null, null)]).Any(x => x.Uncapped.HasValue))
    throw new Exception("Incomplete or inconsistent resistance data must not be interpreted as zero.");
AffixRules.Modifier[] leftRing =
    [new("+20% to Fire Resistance", 1), new("+20% to Cold Resistance", 1), new("+10% to Chaos Resistance", 1)];
AffixRules.Modifier[] rightRing = [new("+30% to Chaos Resistance", 1)];
AffixRules.Modifier[] candidateRing = [new("+10% to Cold Resistance", 1), new("+100 to maximum Life", 1)];
var leftSection = AffixRules.SwapSection("Left ring", "Ring1", leftRing, candidateRing,
    currentResistances, null, null, []);
var rightSection = AffixRules.SwapSection("Right ring", "Ring2", rightRing, candidateRing,
    currentResistances, null, null, []);
var screenshotRing = AffixRules.SwapSection("Left ring", "Ring1", [],
    [new("+58 to Evasion Rating", 1), new("+40 to maximum Life", 1),
     new("+7% to all Elemental Resistances", 1), new("+18% to Lightning Resistance", 1)],
    currentResistances, null, null, []);
if (screenshotRing[1].Tone != AffixRules.InsightTone.Gain ||
    !screenshotRing[1].Text.Contains("+58 Evasion Rating (item mod)"))
    throw new Exception("The comparison must show the screenshot ring's added evasion as a gain.");
var emptyRing = AffixRules.SwapSection("Left ring", "Ring1", [], candidateRing,
    currentResistances, null, null, [], emptySlot: true);
if (emptyRing[0] != new AffixRules.InsightLine("Left ring (empty)", AffixRules.InsightTone.Heading) ||
    emptyRing[1] != new AffixRules.InsightLine("Gains: +100 maximum Life, +10% Cold", AffixRules.InsightTone.Gain) ||
    emptyRing[2] != new AffixRules.InsightLine("Losses: none recognized") ||
    emptyRing[4].Text != "Fire 109%" || emptyRing[5].Text != "Cold 90%")
    throw new Exception("An empty slot must show only the candidate's gains and projected resistances.");
if (leftSection[0] != new AffixRules.InsightLine("Left ring", AffixRules.InsightTone.Heading) ||
    leftSection[1] != new AffixRules.InsightLine("Gains: +100 maximum Life", AffixRules.InsightTone.Gain) ||
    leftSection[2] != new AffixRules.InsightLine("Losses: -20% Fire, -10% Cold, -10% Chaos", AffixRules.InsightTone.Loss) ||
    leftSection[3].Text != "Resistances after swap:" ||
    leftSection[4] != new AffixRules.InsightLine("Fire 89%", AffixRules.InsightTone.Fire) ||
    leftSection[5] != new AffixRules.InsightLine("Cold 70%", AffixRules.InsightTone.Cold, true) ||
    leftSection[6] != new AffixRules.InsightLine("Lightning 84%", AffixRules.InsightTone.Lightning) ||
    leftSection[7] != new AffixRules.InsightLine("Chaos 46%", AffixRules.InsightTone.Chaos, true) ||
    rightSection[0].Text != "Right ring" ||
    rightSection[2].Text != "Losses: -30% Chaos" ||
    rightSection[4].Text != "Fire 109%" ||
    rightSection[5].Text != "Cold 90%" ||
    rightSection[6].Text != "Lightning 84%" ||
    rightSection[7].Text != "Chaos 26%")
    throw new Exception("Ring sections must independently show correctly styled gains, losses and projected resistances.");
var noChanges = AffixRules.SwapSection("Helmet", "Helm1", [], [], currentResistances, null, null, []);
if (noChanges[1] != new AffixRules.InsightLine("Gains: none recognized") ||
    noChanges[2] != new AffixRules.InsightLine("Losses: none recognized"))
    throw new Exception("No recognized differences must be shown neutrally.");
var incompleteSection = AffixRules.SwapSection("Amulet", "Amulet1", oldCombat, newCombat,
    currentResistances, null, null, []);
if (!incompleteSection.Any(x => x.Text == "Added (not evaluated): 50% increased Spell Damage while on Full Energy Shield" &&
                               x.Tone == AffixRules.InsightTone.Normal) ||
    noChanges.Any(x => x.Text.Contains("(not evaluated)")))
    throw new Exception("Changed conditional modifiers must be shown neutrally and verbatim.");
var blankSection = AffixRules.SwapSection("Ring", "Ring1", [new("", 1)], [], currentResistances, null, null, []);
if (!blankSection.Any(x => x.Text == "Removed (not evaluated): (unreadable modifier)") ||
    !blankSection.Any(x => x.Text == "Fire unavailable") ||
    !AffixRules.HasResistanceModifier([new("", 1)], []))
    throw new Exception("Unreadable modifiers must invalidate resistance projections, including weapon comparisons.");
var untranslatedResistance = AffixRules.ProjectResistances(currentResistances, [new("<unknown MysteryStat:12>", 1)], []);
if (untranslatedResistance.Any(r => r.Uncapped.HasValue) ||
    !AffixRules.HasResistanceModifier([new("<unknown MysteryStat:12>", 1)], []))
    throw new Exception("Untranslated modifiers must not produce certain resistance projections.");
var knownWeaponStat = AffixRules.ProjectResistances(currentResistances,
    [new("<unknown LocalPhysicalDamagePct:137>", 1, true)], []);
if (knownWeaponStat[0].Uncapped != 109 ||
    AffixRules.HasResistanceModifier([new("<unknown LocalPhysicalDamagePct:137>", 1, true)], []))
    throw new Exception("A supported local physical translation must not invalidate resistances.");
var riskSection = AffixRules.SwapSection("Left ring", "Ring1",
    [new("+50% to Fire Resistance", 1), new("+5% to Cold Resistance", 1)], [],
    currentResistances, null, null, []);
if (!riskSection.Contains(new("Resistance risk: Fire 75% to 59% (estimated).", AffixRules.InsightTone.Warning)) ||
    riskSection.Any(x => x.Text.StartsWith("Resistance risk: Cold")))
    throw new Exception("Warn for estimated effective resistance losses, not a loss absorbed by overcap.");
var unknownRisk = AffixRules.SwapSection("Ring", "Ring1", [new("+50% to Fire Resistance", 1)], [],
    [new("Fire", 75, null)], null, null, []);
var uncertainRisk = AffixRules.SwapSection("Ring", "Ring1",
    [new("+50% to Fire Resistance while on Low Life", 1)], [], currentResistances, null, null, []);
var capRisk = AffixRules.SwapSection("Ring", "Ring1", [new("+50% to Fire Resistance", 1)],
    [new("+1% to all maximum Resistances", 1)], currentResistances, null, null, []);
if (unknownRisk.Any(x => x.Text.StartsWith("Resistance risk:")) ||
    uncertainRisk.Any(x => x.Text.StartsWith("Resistance risk:")) ||
    capRisk.Any(x => x.Text.StartsWith("Resistance risk:")))
    throw new Exception("Unreadable or unsupported resistance effects must not produce precise risk warnings.");
var defenceOpportunity = AffixRules.SwapSection("Ring", "Ring1", [],
    [new("+20% to Fire Resistance", 1)], [new("Fire", 40, 75, 40)], null, null, []);
var cappedOpportunity = AffixRules.SwapSection("Ring", "Ring1", [],
    [new("+50% to Fire Resistance", 1)], [new("Fire", 40, 75, 40)], null, null, []);
var unknownOpportunity = AffixRules.SwapSection("Ring", "Ring1", [],
    [new("+20% to Fire Resistance", 1), new("<unknown MysteryStat:1>", 1)],
    [new("Fire", 40, 75, 40)], null, null, []);
var unknownCapOpportunity = AffixRules.SwapSection("Ring", "Ring1", [], [new("+20% to Fire Resistance", 1)],
    [new("Fire", 40, null, 40)], null, null, []);
if (!defenceOpportunity.Any(x => x.Text.Contains("Fire 40% to 60% estimated; 15% below cap") &&
                                 x.Tone == AffixRules.InsightTone.Gain) ||
    !cappedOpportunity.Any(x => x.Text.Contains("Fire 40% to 75% estimated; 0% below cap")) ||
    unknownOpportunity.Any(x => x.Text.StartsWith("Defence opportunity:")) ||
    unknownCapOpportunity.Any(x => x.Text.StartsWith("Defence opportunity:")))
    throw new Exception("Defence opportunities require a supported gain and a readable current cap.");
var invalidDamageSection = AffixRules.SwapSection("Ring", "Ring1",
    [new("Adds 20 to 10 Fire Damage to Attacks", 1)], [], currentResistances, null, null, []);
if (!invalidDamageSection.Any(x => x.Text == "Removed (not evaluated): Adds 20 to 10 Fire Damage to Attacks") ||
    invalidDamageSection[2].Text != "Losses: none recognized")
    throw new Exception("Invalid attack damage ranges must be disclosed, not compared as valid values.");
var otherChanges = AffixRules.SwapSection("Ring", "Ring1",
    [new("5% increased Light Radius", 1), new("Cannot Regenerate Mana", 1), new("Cannot Regenerate Mana", 1)],
    [new("10% increased Light Radius", 1), new("Cannot Regenerate Mana", 1), new("Cannot gain Life", 1)],
    currentResistances, null, null, []);
if (!otherChanges.Any(x => x.Text == "Added (not evaluated): 10% increased Light Radius; Cannot gain Life") ||
    !otherChanges.Any(x => x.Text == "Removed (not evaluated): 5% increased Light Radius; Cannot Regenerate Mana"))
    throw new Exception("Unevaluated changes must retain added and removed text, including duplicate modifiers, without assigning gain/loss semantics.");
var projectedGain = AffixRules.ProjectResistances(currentResistances, [], [new("+10% to Chaos Resistance", 1)]);
if (projectedGain[3] != new AffixRules.ResistanceProjection("Chaos", null, 66))
    throw new Exception("An unknown cap must not be assumed when a resistance rises.");
var unknownSection = AffixRules.SwapSection("Ring", "Ring1", [], [new("+10% to Chaos Resistance", 1)],
    currentResistances, null, null, []);
if (unknownSection[7].Text != "Chaos 66%")
    throw new Exception("The comparison must show the uncapped value without a cap.");
var fireAtUnknownCap = AffixRules.SwapSection("Ring", "Ring1", [], [new("+1% to Fire Resistance", 1)],
    [new("Fire", 75, null, 75)], null, null, []);
if (fireAtUnknownCap[4].Text != "Fire 76%" || fireAtUnknownCap[5].Text != "Cold unavailable")
    throw new Exception("A readable uncapped gain must remain visible even when another resistance is unknown.");
var knownMaximum = AffixRules.ProjectResistances([new("Cold", 75, 80, 75)], [], [new("+10% to Cold Resistance", 1)]);
if (knownMaximum[1] != new AffixRules.ResistanceProjection("Cold", 80, 85))
    throw new Exception("A known nonstandard maximum must cap the effective resistance.");
var missingReadings = AffixRules.ProjectResistances([new("Cold", null, null, 80)], [], []);
if (missingReadings[0] != new AffixRules.ResistanceProjection("Fire", null, null) ||
    missingReadings[1] != new AffixRules.ResistanceProjection("Cold", null, 80))
    throw new Exception("Missing current or uncapped values must stay unknown.");
var capChange = AffixRules.ProjectResistances(currentResistances, [], [new("+1% to all maximum Resistances", 1)]);
if (capChange.Any(r => r.Effective.HasValue))
    throw new Exception("A cap-changing item must not use the old effective resistance caps.");
var conditionalResistance = AffixRules.ProjectResistances(currentResistances,
    [new("+20% to Fire Resistance while on Low Life", 1)], []);
if (conditionalResistance[0] != new AffixRules.ResistanceProjection("Fire", null, null) ||
    conditionalResistance[1] != new AffixRules.ResistanceProjection("Cold", 75, 80) ||
    conditionalResistance[3] != new AffixRules.ResistanceProjection("Chaos", 56, 56))
    throw new Exception("Unmodeled conditional resistance must invalidate the affected projection without erasing unrelated values.");
var conditionalElemental = AffixRules.ProjectResistances(currentResistances,
    [], [new("20% increased Elemental Resistances", 1)]);
if (conditionalElemental.Take(3).Any(r => r.Uncapped.HasValue) ||
    conditionalElemental[3] != new AffixRules.ResistanceProjection("Chaos", 56, 56))
    throw new Exception("Unmodeled elemental resistance effects must invalidate all elemental projections.");
var unknownResistance = AffixRules.ProjectResistances(currentResistances,
    [], [new("Your Resistances are doubled", 1)]);
if (unknownResistance.Any(r => r.Uncapped.HasValue))
    throw new Exception("An unqualified resistance effect must not produce precise projections.");
var floor = AffixRules.ProjectResistances([new("Chaos", -190, null, -190)],
    [new("+20% to Chaos Resistance", 1)], []);
if (floor[3] != new AffixRules.ResistanceProjection("Chaos", -200, -210))
    throw new Exception("Projected effective resistance must respect the lower limit.");
var defenceHints = AffixRules.ResistanceGuidance(
[
    new("Fire", 60, 75), new("Cold", 75, 75), new("Lightning", 70, 80), new("Chaos", -20, 75)
]);
var defenceText = string.Join(" ", defenceHints);
if (!defenceText.Contains("Fire: 60% (uncapped unavailable; cap 75%)") || !defenceText.Contains("Chaos: -20% (uncapped unavailable; cap 75%)") ||
    !defenceText.Contains("+15% Fire resistance") || defenceText.Contains("+95% Chaos"))
    throw new Exception($"Defence guidance should use the largest known elemental shortfall: {defenceText}");
var unknownDefence = string.Join(" ", AffixRules.ResistanceGuidance(
    [new("Fire", 0, null), new("Cold", null, 75), new("Lightning", 150, 75), new("Chaos", -20, 0)]));
if (!unknownDefence.Contains("Fire: 0% (uncapped unavailable; cap unavailable)") || !unknownDefence.Contains("Lightning: unavailable (uncapped unavailable; cap 75%)") ||
    unknownDefence.Contains("Next defence check") || !unknownDefence.Contains("cannot be estimated"))
    throw new Exception($"Unknown values must not be treated as zero or a default cap: {unknownDefence}");
if (!string.Join(" ", AffixRules.ResistanceGuidance([new("Fire", null, 75)])).Contains("unavailable"))
    throw new Exception("Missing current resistances must be reported as unavailable.");
var overcapText = string.Join(" ", AffixRules.ResistanceGuidance(
[
    new("Fire", 75, 75, 109), new("Cold", 75, 75, 81),
    new("Lightning", 75, 75, 101), new("Chaos", 56, 75, 56)
]));
if (!overcapText.Contains("Fire: 75% (uncapped 109%; cap 75%; +34% over cap)") ||
    !overcapText.Contains("Cold: 75% (uncapped 81%; cap 75%; +6% over cap)") ||
    !overcapText.Contains("Lightning: 75% (uncapped 101%; cap 75%; +26% over cap)") ||
    !overcapText.Contains("Chaos: 56% (uncapped 56%; cap 75%)") || overcapText.Contains("Next defence check") ||
    !overcapText.Contains("Lowest elemental buffer: Cold +6%"))
    throw new Exception($"Uncapped and overcapped resistance values must be distinguished: {overcapText}");
if (string.Join(" ", AffixRules.ResistanceGuidance(
        [new("Fire", 75, 75, 109), new("Cold", 75, 75, 81), new("Lightning", 75, null, null)]))
    .Contains("Lowest elemental buffer"))
    throw new Exception("Do not identify the lowest buffer when an elemental resistance is unreadable.");
if (string.Join(" ", AffixRules.ResistanceGuidance(
        [new("Fire", 75, 75, 109), new("Cold", 70, 75, 70), new("Lightning", 75, 75, 101)]))
    .Contains("Lowest elemental buffer"))
    throw new Exception("An under-cap resistance must be addressed before suggesting an overcap buffer.");
var partialResistances = string.Join(" ", AffixRules.ResistanceGuidance([new("Fire", null, null, 109)]));
if (!partialResistances.Contains("uncapped 109%") || partialResistances.Contains("over cap"))
    throw new Exception("Uncapped data should remain visible without inventing a missing cap.");
var inferredResistances = string.Join(" ", AffixRules.ResistanceGuidance(
[
    new("Fire", 75, null, 109), new("Cold", 75, null, 81),
    new("Lightning", 75, null, 101), new("Chaos", 56, null, 56)
]));
if (!inferredResistances.Contains("Fire: 75% (uncapped 109%; cap 75% inferred; +34% over cap)") ||
    !inferredResistances.Contains("Cold: 75% (uncapped 81%; cap 75% inferred; +6% over cap)") ||
    !inferredResistances.Contains("Lightning: 75% (uncapped 101%; cap 75% inferred; +26% over cap)") ||
    !inferredResistances.Contains("Chaos: 56% (uncapped 56%; cap unavailable)"))
    throw new Exception($"Infer caps only when a higher uncapped value demonstrates a cap: {inferredResistances}");
var buildHints = AffixRules.ItemHints("Amulet", [new("+3 to Level of all [Melee] Skills", 75)]);
if (!string.Join(" ", buildHints).Contains("Eviscerate")) throw new Exception("Melee skill amulet should have a build hint.");
if (AffixRules.StyleItemReason("Profile: Endgame.").Tone != AffixRules.InsightTone.Note ||
    AffixRules.StyleItemReason("+41% Fire Resistance (T1 fire resistance)").Tone != AffixRules.InsightTone.Highlight ||
    AffixRules.StyleItemReason("Price-check before selling.").Tone != AffixRules.InsightTone.Warning ||
    AffixRules.StyleItemReason("Unknown effect").Tone != AffixRules.InsightTone.Normal)
    throw new Exception("Item explanations should style recognized rolls, cautions and neutral text consistently.");
AffixRules.Modifier[] fastBoots = [new("30% increased Movement Speed", 65), new("+40% to Fire Resistance", 75)];
var bootAdvice = AffixRules.CraftingHints("Boots", true, fastBoots, bootSides, true, 82);
if (!bootAdvice.Opportunity || !string.Join(" ", bootAdvice.Lines.Select(x => x.Text)).Contains("100-119 life") ||
    bootAdvice.Lines[^1].Tone != AffixRules.InsightTone.Warning)
    throw new Exception("Fast boots should show the life essence and a caution.");
if (!bootAdvice.Lines.Any(x => x.Text.Contains("Step 2") && x.Text.Contains("Exalted Orb")))
    throw new Exception("The magic-boots panel must preview the optional random rare-item step.");
foreach (var (level, speed) in new[] { (1, 10), (15, 10), (16, 15), (32, 15), (33, 20),
             (45, 20), (46, 25), (64, 25), (65, 30), (81, 30), (82, 35) })
{
    var levellingBoots = AffixRules.CraftingHints("Boots", true,
        [new($"{speed}% increased Movement Speed", level)], [AffixRules.CraftAffix.Prefix], true, level);
    if (AffixRules.BestBootMovementSpeed(level) != speed || !levellingBoots.Opportunity)
        throw new Exception($"Item level {level} boots with their {speed}% top speed must receive a crafting marker.");
}
var starterBoots = AffixRules.CraftingHints("Boots", true,
    [new("10% increased Movement Speed", 1)], [AffixRules.CraftAffix.Prefix], true, 1);
var starterText = string.Join(" ", starterBoots.Lines.Select(x => x.Text));
if (!starterText.Contains("Orb of Augmentation") || !starterText.Contains("Regal Orb") ||
    starterText.Contains("Essence of the Body") ||
    AffixRules.BestBootMovementSpeed(null).HasValue || AffixRules.BestBootMovementSpeed(0).HasValue ||
    AffixRules.CraftingHints("Boots", true, [new("15% increased Movement Speed", 16)],
        [AffixRules.CraftAffix.Prefix], true, 1).Opportunity ||
    AffixRules.CraftingHints("Boots", true, [new("10% increased Movement Speed", 1)],
        [AffixRules.CraftAffix.Prefix], true, 16).Opportunity)
    throw new Exception("Starter boots must use the item-level speed tier and avoid suggesting inapplicable essence steps.");
var hybridStarter = AffixRules.CraftingHints("Boots", true,
    [new("10% increased Movement Speed", 1)], [AffixRules.CraftAffix.Prefix], true, 1,
    baseTags: ["str_dex_armour"]);
if (!hybridStarter.Lines.Any(x => x.Text.Contains("Base defences: Armour and Evasion") &&
        x.Text.Contains("depend on the base")))
    throw new Exception("Crafting advice should describe a recognized base without promising a random modifier.");
var lesserLifeBoots = AffixRules.CraftingHints("Boots", true,
    [new("10% increased Movement Speed", 1)], [AffixRules.CraftAffix.Prefix], true, 12);
var normalLifeBoots = AffixRules.CraftingHints("Boots", true,
    [new("15% increased Movement Speed", 16)], [AffixRules.CraftAffix.Prefix], true, 30);
if (!lesserLifeBoots.Lines.Any(x => x.Text.Contains("Lesser Essence of the Body") && x.Text.Contains("30-39")) ||
    !normalLifeBoots.Lines.Any(x => x.Text.Contains("Essence of the Body") && x.Text.Contains("80-99")))
    throw new Exception("Levelling essence options must respect item-level gates and verified life ranges.");
var earlyRareBoots = AffixRules.CraftingHints("Boots", false,
    [new("10% increased Movement Speed", 1), new("+5% to Fire Resistance", 1)],
    [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix], true, 1);
if (!earlyRareBoots.Opportunity || !earlyRareBoots.Lines.Any(x => x.Text.Contains("Exalted Orb")))
    throw new Exception("Starter boots upgraded with a Regal Orb must retain their rare follow-up without requiring a life roll.");
AffixRules.Modifier[] rareBoots = [new("30% increased Movement Speed", 65), new("+110 to maximum Life", 1),
    new("+40% to Fire Resistance", 75)];
AffixRules.CraftAffix?[] rareBootSides = [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix];
var rareBootAdvice = AffixRules.CraftingHints("Boots", false, rareBoots, rareBootSides, true, 82);
var rareBootText = string.Join(" ", rareBootAdvice.Lines.Select(x => x.Text));
if (!rareBootAdvice.Opportunity || !rareBootText.Contains("Exalted Orb adds a random modifier") ||
    !rareBootText.Contains("Recheck after each use") || !rareBootText.Contains("Omens") ||
    rareBootText.Contains("Greater Essence of the Body") || rareBootText.Contains("craft history is unknown") == false)
    throw new Exception("Rare fast life boots must show the optional random next step without assuming their history.");
var prefixFullBoots = AffixRules.CraftingHints("Boots", false,
    [.. rareBoots, new("+30 to maximum Mana", 1)],
    [.. rareBootSides, AffixRules.CraftAffix.Prefix], true, 82);
if (!prefixFullBoots.Lines.Any(x => x.Text.Contains("Only ordinary suffix slots")))
    throw new Exception("A full prefix side must leave only ordinary suffixes as possible exalt outcomes.");
var fullBoots = AffixRules.CraftingHints("Boots", false,
    [.. rareBoots, new("+30 to maximum Mana", 1), new("+30% to Cold Resistance", 1), new("+30% to Lightning Resistance", 1)],
    [.. rareBootSides, AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix, AffixRules.CraftAffix.Suffix], true, 82);
if (!fullBoots.Opportunity || !fullBoots.Lines.Any(x => x.Text.Contains("cannot add another")) ||
    !fullBoots.Lines.Any(x => x.Tone == AffixRules.InsightTone.Loss && x.Text.Contains("random modifier")) ||
    fullBoots.Lines.Any(x => x.Text.Contains("Optional next step")))
    throw new Exception("Full rare boots must not suggest an exalt and must disclose annulment risk.");
if (AffixRules.CraftingHints("Boots", false, rareBoots, rareBootSides, false, 82).Opportunity ||
    AffixRules.CraftingHints("Boots", false, rareBoots, rareBootSides, null, 82).Opportunity ||
    AffixRules.CraftingHints("Boots", false, rareBoots, [AffixRules.CraftAffix.Suffix, .. rareBootSides.Skip(1)], true, 82).Opportunity ||
    AffixRules.CraftingHints("Boots", false, [.. rareBoots, new("<unknown Mystery:1>", 1)],
        [.. rareBootSides, AffixRules.CraftAffix.Suffix], true, 82).Opportunity ||
    AffixRules.CraftingHints("Boots", false, [rareBoots[0], rareBoots[2]],
        [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix], true, 82).Opportunity)
    throw new Exception("Rare follow-up must reject restricted, unreadable, wrong-side or life-less items.");
if (!AffixRules.CraftingHints("Amulet", false,
        [new("+3 to Level of all Spell Skills", 75), new("+110 to maximum Life", 1)],
        [AffixRules.CraftAffix.Suffix, AffixRules.CraftAffix.Prefix], true, 82).Opportunity ||
    !AffixRules.CraftingHints("Helmet", false,
        [new("+40% to Cold Resistance", 75), new("+120 to maximum Life", 1)],
        [AffixRules.CraftAffix.Suffix, AffixRules.CraftAffix.Prefix], true, 82).Opportunity ||
    !AffixRules.CraftingHints("Wand", false,
        [new("+3 to Level of all Spell Skills", 75), new("42% more Spell Damage", 1)],
        [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Prefix], true, 80).Opportunity)
    throw new Exception("Supported essence-based rare amulet, armour and wand paths must continue after upgrading.");
var unknownBootAdvice = AffixRules.CraftingHints("Boots", true,
    [new("30% increased Movement Speed", 65), new("<unknown MysteryStat:1>", 75)], bootSides, true, 82);
if (unknownBootAdvice.Opportunity || !unknownBootAdvice.Lines.Any(x => x.Text.Contains("unavailable")))
    throw new Exception("An untranslated affix must not produce an actionable crafting recommendation.");
AffixRules.Modifier[] craftSword = [new("155% increased Physical Damage", 75)];
AffixRules.CraftAffix?[] prefixOnly = [AffixRules.CraftAffix.Prefix];
var swordAdvice = AffixRules.CraftingHints("Two Hand Sword", true, craftSword, prefixOnly, true, 82, goodSwordBase);
if (!swordAdvice.Opportunity || !swordAdvice.Lines.Any(x => x.Text.Contains("23-25% attack speed")) ||
    !swordAdvice.Lines.Any(x => x.Text.Contains("21-32 to 36-54 physical damage")) ||
    !swordAdvice.Lines.Any(x => x.Text.Contains("prevent a later Perfect Essence")))
    throw new Exception("Strong magic swords should show both essence alternatives and the crafted-mod tradeoff.");
var swordWithSpeed = AffixRules.CraftingHints("Two Hand Sword", true,
    [craftSword[0], new("20% increased Attack Speed", 60)],
    [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix], true, 82, goodSwordBase);
if (!swordWithSpeed.Opportunity || !swordWithSpeed.Lines.Any(x => x.Text.Contains("Essence of Abrasion")) ||
    swordWithSpeed.Lines.Any(x => x.Text.Contains("Essence of Haste")))
    throw new Exception("An existing speed suffix should suppress the speed option, not the physical option.");
var swordWithFlat = AffixRules.CraftingHints("Two Hand Sword", true,
    [new("155% increased Physical Damage\nAdds 20 to 40 Physical Damage", 75)],
    prefixOnly, true, 82, goodSwordBase);
if (!swordWithFlat.Opportunity || swordWithFlat.Lines.Any(x => x.Text.Contains("Essence of Abrasion")) ||
    !swordWithFlat.Lines.Any(x => x.Text.Contains("Essence of Haste")))
    throw new Exception("A flat physical hybrid should suppress the conflicting physical essence.");
foreach (string weapon in new[] { "Two Hand Axe", "Two Hand Mace", "Warstaff", "Talisman" })
{
    var advice = AffixRules.CraftingHints(weapon, true, craftSword, prefixOnly, true, 82, goodSwordBase);
    if (!advice.Opportunity || !advice.Lines.Any(x => x.Text.Contains("Essence of Abrasion")) ||
        !advice.Lines.Any(x => x.Text.Contains("Essence of Haste")) ||
        AffixRules.CraftingHints(weapon, true, craftSword, prefixOnly, true, 82, null).Opportunity ||
        AffixRules.CraftingHints(weapon, true, craftSword, prefixOnly, true, 82, new(0, 12, 20, 800, 20)).Opportunity)
        throw new Exception($"{weapon} should use the two-handed physical craft options only on a readable strong base.");
}
if (AffixRules.CraftingHints("Crossbow", true, craftSword, prefixOnly, true, 82, goodSwordBase).Opportunity)
    throw new Exception("Melee-weapon haste guidance must not be used for ranged weapons.");
if (AffixRules.Evaluate("Two Hand Sword", true, craftSword, goodSwordBase, 82, canCraft: false).Stars != 0 ||
    AffixRules.Evaluate("Two Hand Sword", true, craftSword, goodSwordBase, 82, canCraft: null).Stars != 0)
    throw new Exception("A restricted or unreadable sword must not receive a crafting-base star.");
if (AffixRules.CraftingHints("Two Hand Sword", true, craftSword, prefixOnly, false, 82, goodSwordBase).Opportunity ||
    AffixRules.CraftingHints("Two Hand Sword", true, craftSword, prefixOnly, null, 82, goodSwordBase).Opportunity ||
    AffixRules.CraftingHints("Two Hand Sword", true, craftSword, prefixOnly, true, 82, null).Opportunity ||
    AffixRules.CraftingHints("Two Hand Sword", true, craftSword, [null], true, 82, goodSwordBase).Opportunity ||
    AffixRules.CraftingHints("Two Hand Sword", true, craftSword, [AffixRules.CraftAffix.Suffix], true, 82, goodSwordBase).Opportunity ||
    AffixRules.CraftingHints("Boots", true, fastBoots, bootSides, true, 45).Opportunity ||
    AffixRules.CraftingHints("Boots", true, fastBoots, [AffixRules.CraftAffix.Suffix, AffixRules.CraftAffix.Prefix], true, 82).Opportunity ||
    AffixRules.CraftingHints("Boots", true,
        [new("30% increased Movement Speed", 65), new("+60 to maximum Life", 33)], bootSides, true, 82).Opportunity)
    throw new Exception("Crafting opportunities must reject restricted, unreadable and incompatible inputs.");
var amuletAdvice = AffixRules.CraftingHints("Amulet", true, [new("+3 to Level of all Spell Skills", 75)],
    [AffixRules.CraftAffix.Suffix], true, 82);
if (!amuletAdvice.Opportunity || !amuletAdvice.Lines[0].Text.Contains("Essence of the Body"))
    throw new Exception("A skill amulet should receive the applicable life essence option.");
foreach (string gear in new[] { "Body Armour", "Helmet", "Gloves", "Belt", "Shield", "Buckler", "Targe" })
{
    var advice = AffixRules.CraftingHints(gear, true, [new("+36% to Cold Resistance", 75)],
        [AffixRules.CraftAffix.Suffix], true, 82);
    string lifeRange = gear == "Gloves" ? "100-119 life" : "120-139 life";
    if (!advice.Opportunity || !advice.Lines.Any(x => x.Text.Contains(lifeRange)) ||
        !advice.Lines.Any(x => x.Text.Contains("existing crafted modifier")))
        throw new Exception($"{gear} with a strong resistance suffix should show its correct life essence option and crafted-mod warning.");
}
if (AffixRules.CraftingHints("Helmet", true, [new("+35% to Cold Resistance", 75)],
        [AffixRules.CraftAffix.Suffix], true, 82).Opportunity ||
    AffixRules.CraftingHints("Helmet", true, [new("+40% to Chaos Resistance", 75)],
        [AffixRules.CraftAffix.Suffix], true, 82).Opportunity ||
    AffixRules.CraftingHints("Helmet", true, [new("+40% to Fire Resistance", 75)],
        [AffixRules.CraftAffix.Prefix], true, 82).Opportunity ||
    AffixRules.CraftingHints("Helmet", true, [new("+35% to Fire Resistance", 60)],
        [AffixRules.CraftAffix.Suffix], true, 81).Opportunity)
    throw new Exception("Resistance crafting bases require a recognized strong elemental suffix.");
foreach (var (gear, level, element, resistance, lifeRange) in new[]
{
    ("Helmet", 1, "Fire", 6, ""),
    ("Helmet", 12, "Fire", 11, "30-39"),
    ("Ring", 4, "Cold", 6, "20-29"),
    ("Amulet", 30, "Lightning", 16, "80-99"),
    ("Body Armour", 36, "Fire", 21, "100-119"),
    ("Helmet", 43, "Fire", 21, "120-139"),
    ("Ring", 43, "Cold", 21, "80-99")
})
{
    AffixRules.Modifier[] resMods = [new($"+{resistance}% to {element} Resistance", level)];
    var earlyAdvice = AffixRules.CraftingHints(gear, true, resMods, [AffixRules.CraftAffix.Suffix], true, level);
    string earlyText = string.Join(" ", earlyAdvice.Lines.Select(x => x.Text));
    if (!earlyAdvice.Opportunity || !earlyText.Contains("Regal Orb") ||
        (lifeRange.Length > 0 && !earlyText.Contains(lifeRange)) ||
        (lifeRange.Length == 0 && earlyText.Contains("Essence of the Body")) ||
        (gear == "Ring" && earlyText.Contains("Greater Essence of the Body")))
        throw new Exception($"Incorrect early crafting guidance for {gear} at item level {level}.");
    var earlyRare = AffixRules.CraftingHints(gear, false, resMods, [AffixRules.CraftAffix.Suffix], true, level);
    if (!earlyRare.Opportunity || !earlyRare.Lines.Any(x => x.Text.Contains("Exalted Orb")))
        throw new Exception($"Rare {gear} must retain a cautious follow-up after the magic upgrade.");
}
if (AffixRules.CraftingHints("Helmet", true, [new("+6% to Fire Resistance", 1)],
        [AffixRules.CraftAffix.Suffix], true, 12).Opportunity ||
    !AffixRules.CraftingHints("Helmet", true, [new("+6% to Cold Resistance", 1)],
        [AffixRules.CraftAffix.Suffix], true, 12).Opportunity ||
    AffixRules.CraftingHints("Helmet", true, [new("+11% to Cold Resistance", 14)],
        [AffixRules.CraftAffix.Suffix], true, 12).Opportunity ||
    AffixRules.CraftingHints("Ring", true, [new("+6% to Fire Resistance", 1)],
        [AffixRules.CraftAffix.Prefix], true, 1).Opportunity)
    throw new Exception("Early resistance crafting must respect element-specific tiers and readable suffixes.");
foreach (string skill in new[] { "+3 to Level of all Spell Skills", "+4 to Level of all Fire Spell Skills",
             "+4 to Level of all [Chaos|Chaos] Spell Skills", "+4 to Level of all Physical Spell Skills" })
{
    var advice = AffixRules.CraftingHints("Wand", true, [new(skill, 75)], prefixOnly, true, 80);
    if (!advice.Opportunity || !advice.Lines.Any(x => x.Text.Contains("42-46% more spell damage")) ||
        !advice.Lines.Any(x => x.Text.Contains("22-24% cast speed")) ||
        !advice.Lines.Any(x => x.Tone == AffixRules.InsightTone.Warning && x.Text.Contains("crafted modifier")))
        throw new Exception($"Wand with {skill} should show both caster options and the crafted-mod warning.");
}
var castWand = AffixRules.CraftingHints("Wand", true,
    [new("+4 to Level of all Cold Spell Skills", 75), new("20% increased Cast Speed", 60)],
    [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix], true, 80);
if (!castWand.Opportunity || !castWand.Lines.Any(x => x.Text.Contains("Essence of Sorcery")) ||
    castWand.Lines.Any(x => x.Text.Contains("Essence of Alacrity")))
    throw new Exception("An existing cast-speed suffix must suppress the cast-speed essence only.");
var spellDamageWand = AffixRules.CraftingHints("Wand", true,
    [new("+3 to Level of all Spell Skills\n30% more Spell Damage", 75)], prefixOnly, true, 80);
if (!spellDamageWand.Opportunity || spellDamageWand.Lines.Any(x => x.Text.Contains("Essence of Sorcery")) ||
    !spellDamageWand.Lines.Any(x => x.Text.Contains("Essence of Alacrity")))
    throw new Exception("An existing spell-damage modifier must suppress the spell-damage essence only.");
var wandSwap = AffixRules.SwapSection("Main hand", "",
    [new("+3 to Level of all Spell Skills", 60), new("40% increased Critical Hit Chance for Spells", 60)],
    [new("+4 to Level of all [Fire|Fire] Spell Skills", 75), new("60% increased Critical Hit Chance for Spells", 75),
     new("30% increased Critical Spell Damage Bonus", 70), new("42% more Spell Damage", 60)],
    [], null, null, [], showResistances: false);
if (!wandSwap[1].Text.Contains("+4 Fire Spell Skills") ||
    !wandSwap[1].Text.Contains("+20% inc. Critical Hit Chance for Spells") ||
    !wandSwap[1].Text.Contains("+30% inc. Critical Spell Damage Bonus") ||
    !wandSwap[2].Text.Contains("-3 Spell Skills") ||
    !wandSwap.Any(x => x.Text.Contains("Added (not evaluated): 42% more Spell Damage")))
    throw new Exception("Wand comparisons must keep specific spell skills and spell critical changes separate, without treating more damage as additive.");
if (AffixRules.CraftingHints("Wand", true, [new("+3 to Level of all Fire Spell Skills", 60)],
        prefixOnly, true, 80).Opportunity ||
    AffixRules.CraftingHints("Wand", true, [new("+4 to Level of all Fire Spell Skills", 75)],
        [AffixRules.CraftAffix.Suffix], true, 80).Opportunity ||
    AffixRules.CraftingHints("Wand", true, [new("+2 to Level of all Spell Skills", 35)],
        prefixOnly, true, 79).Opportunity ||
    AffixRules.CraftingHints("Wand", false, [new("+3 to Level of all Spell Skills", 60)],
        prefixOnly, true, 80).Opportunity ||
    AffixRules.CraftingHints("Wand", true, [new("+3 to Level of all Spell Skills", 60)],
        prefixOnly, false, 80).Opportunity)
    throw new Exception("Wand crafting must reject weak, wrong-side, low-level, rare or restricted inputs.");
foreach (var (level, skill, modLevel) in new[]
{
    (2, "+1 to Level of all Fire Spell Skills", 2),
    (5, "+1 to Level of all Spell Skills", 5),
    (24, "+2 to Level of all Cold Spell Skills", 24),
    (35, "+2 to Level of all Spell Skills", 35),
    (48, "+3 to Level of all Lightning Spell Skills", 48),
    (60, "+3 to Level of all Spell Skills", 60),
    (75, "+4 to Level of all Chaos Spell Skills", 75)
})
{
    AffixRules.Modifier[] skillMod = [new(skill, modLevel)];
    var levellingWandAdvice = AffixRules.CraftingHints("Wand", true, skillMod, prefixOnly, true, level);
    if (!levellingWandAdvice.Opportunity || !levellingWandAdvice.Lines.Any(x => x.Text.Contains("Regal Orb")) ||
        !AffixRules.CraftingHints("Wand", false, skillMod, prefixOnly, true, level).Lines.Any(x => x.Text.Contains("Exalted Orb")) ||
        AffixRules.CraftingHints("Wand", true, skillMod, [AffixRules.CraftAffix.Suffix], true, level).Opportunity)
        throw new Exception($"Levelling wand guidance failed at item level {level}.");
}
var earlyCaster = AffixRules.CraftingHints("Wand", true, [new("+1 to Level of all Fire Spell Skills", 2)],
    prefixOnly, true, 12);
if (!earlyCaster.Lines.Any(x => x.Text.Contains("Lesser Essence of Sorcery") && x.Text.Contains("24-26%")) ||
    !earlyCaster.Lines.Any(x => x.Text.Contains("Lesser Essence of Alacrity") && x.Text.Contains("13-15%")) ||
    AffixRules.CraftingHints("Wand", true, [new("+2 to Level of all Fire Spell Skills", 24)], prefixOnly, true, 23).Opportunity ||
    AffixRules.CraftingHints("Wand", true, [new("+1 to Level of all Spell Skills", 5)], prefixOnly, false, 5).Opportunity)
    throw new Exception("Early caster essence suggestions must use verified tiers, ranges and safety gates.");
if (TaggedLevellingScore("Wand", 5, [],
        new("+1 to Level of all Spell Skills", 5), new("9% increased Cast Speed", 1)) != 1 ||
    TaggedLevellingScore("Wand", 5, [],
        new("+2 to Level of all Spell Skills", 35), new("9% increased Cast Speed", 1)) != 0)
    throw new Exception("Levelling caster stars must use an available skill tier and useful support.");
foreach (var (level, tier, value) in new[] { (1, 1, 40), (8, 8, 50), (16, 16, 65),
             (33, 33, 85), (46, 46, 110), (60, 60, 135), (75, 75, 155) })
{
    AffixRules.Modifier[] physical = [new($"{value}% increased Physical Damage", tier)];
    var weaponAdvice = AffixRules.CraftingHints("Bow", true, physical, prefixOnly, true, level);
    if (!weaponAdvice.Opportunity || !weaponAdvice.Lines.Any(x => x.Text.Contains("Regal Orb")) ||
        !AffixRules.CraftingHints("Bow", false, physical, prefixOnly, true, level).Opportunity ||
        AffixRules.CraftingHints("Bow", true, physical, [AffixRules.CraftAffix.Suffix], true, level).Opportunity)
        throw new Exception($"Levelling physical-weapon guidance failed at item level {level}.");
}
var earlyBow = AffixRules.CraftingHints("Bow", true, [new("50% increased Physical Damage", 8)], prefixOnly, true, 8);
var earlyTwoHand = AffixRules.CraftingHints("Two Hand Mace", true,
    [new("65% increased Physical Damage", 16)], prefixOnly, true, 17);
if (!earlyBow.Lines.Any(x => x.Text.Contains("4-6 to 7-11 physical damage")) ||
    !earlyBow.Lines.Any(x => x.Text.Contains("8-10%") && x.Text.Contains("Haste")) ||
    !earlyTwoHand.Lines.Any(x => x.Text.Contains("5-8 to 9-14 physical damage")) ||
    !earlyTwoHand.Lines.Any(x => x.Text.Contains("11-13%") && x.Text.Contains("Haste")) ||
    AffixRules.CraftingHints("Bow", true, [new("50% increased Physical Damage", 8)], prefixOnly, true, 7).Opportunity ||
    AffixRules.CraftingHints("Wand", true, [new("40% increased Physical Damage", 1)], prefixOnly, true, 1).Opportunity)
    throw new Exception("Early weapon guidance must respect class-specific essence values and physical tiers.");
if (TaggedLevellingScore("Bow", 1, [],
        new("40% increased Physical Damage", 1), new("8% increased Attack Speed", 1)) != 1 ||
    TaggedLevellingScore("Bow", 1, [],
        new("50% increased Physical Damage", 8), new("8% increased Attack Speed", 1)) != 0)
    throw new Exception("Levelling weapon stars must not assume a physical tier above the item's level.");
AffixRules.Modifier[] rareCraftSword = [new("155% increased Physical Damage", 75),
    new("Adds 20 to 40 Physical Damage", 60), new("+27 to Dexterity", 50)];
var rareAdvice = AffixRules.CraftingHints("Two Hand Sword", false, rareCraftSword,
    [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix], true, 82, goodSwordBase);
if (!rareAdvice.Opportunity || !rareAdvice.Lines.Any(x => x.Tone == AffixRules.InsightTone.Loss && x.Text.Contains("random modifier")) ||
    !rareAdvice.Lines.Any(x => x.Text.Contains("valuable suffix can still be lost")) ||
    !rareAdvice.Lines.Any(x => x.Text.Contains("Abyss bones")))
    throw new Exception("Rare sword guidance must make destructive risks explicit.");
foreach (string weapon in new[] { "Two Hand Axe", "Two Hand Mace", "Warstaff", "Talisman" })
    if (!AffixRules.CraftingHints(weapon, false, rareCraftSword,
            [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Suffix],
            true, 82, goodSwordBase).Lines.Any(x => x.Text.Contains("random modifier")))
        throw new Exception($"{weapon} must disclose the Perfect Essence removal risk.");
var noSuffixAdvice = AffixRules.CraftingHints("Two Hand Sword", false, rareCraftSword.Take(2).ToArray(),
    [AffixRules.CraftAffix.Prefix, AffixRules.CraftAffix.Prefix], true, 82, goodSwordBase);
if (!noSuffixAdvice.Opportunity || noSuffixAdvice.Lines.Any(x => x.Text.Contains("Crystallisation")))
    throw new Exception("Do not suggest suffix-restricted removal without a readable suffix.");
var emptyHand = new AffixRules.WeaponHand(null, []);
var swordHand = new AffixRules.WeaponHand("One Hand Sword", [new("+10% to Fire Resistance", 1)]);
var secondSword = new AffixRules.WeaponHand("One Hand Sword", [new("+20% to Fire Resistance", 1)]);
var shieldHand = new AffixRules.WeaponHand("Shield", [new("+30% to Fire Resistance", 1)]);
var bowHand = new AffixRules.WeaponHand("Bow", []);
var quiverHand = new AffixRules.WeaponHand("Quiver", [new("+15% to Cold Resistance", 1)]);
foreach (string shieldClass in new[] { "TowerShield", "CrestShield", "Targe" })
{
    var modernShield = new AffixRules.WeaponHand(shieldClass, [new("+30% to Fire Resistance", 1)]);
    var swordAgainstShield = AffixRules.WeaponSwapPlans("Two Hand Sword", swordHand, modernShield);
    if (!AffixRules.IsWeaponComparisonClass(shieldClass) || AffixRules.IsWeaponClass(shieldClass) ||
        swordAgainstShield.Count != 3 || !swordAgainstShield[0].RemoveMain ||
        !swordAgainstShield[0].RemoveOffhand || swordAgainstShield[1].RemoveOffhand ||
        !AffixRules.WeaponSwapPlans(shieldClass, swordHand, modernShield).Single().RemoveOffhand)
        throw new Exception($"{shieldClass} must be recognized as an off-hand shield for both replacement directions.");
    var shieldLoss = AffixRules.SwapSection("Both hands", "",
        swordHand.Mods.Concat(modernShield.Mods), [], currentResistances, null, null, []);
    if (shieldLoss[4].Text != "Fire 69%" || !shieldLoss[2].Text.Contains("-40% Fire"))
        throw new Exception($"{shieldClass} resistance must be subtracted when the shield is displaced.");
    Expect(shieldClass, "+180 to maximum Life", 70, true);
    ExpectScore(shieldClass, true, 1, new AffixRules.Modifier("+180 to maximum Life", 70));
}
if (!AffixRules.IsWeaponClass("One Hand Sword") || AffixRules.IsWeaponClass("Shield") ||
    AffixRules.IsWeaponClass("Buckler") || AffixRules.IsWeaponClass("Quiver"))
    throw new Exception("Shields and quivers must not be interpreted as local-weapon modifier sources.");
if (AffixRules.SelectWeaponSet([0, 1, 2], 1, 0) != 1 ||
    AffixRules.SelectWeaponSet([0, 1, 2], 1, 1) != 2 ||
    AffixRules.SelectWeaponSet([0, 1, 2], 1, 2) != 0 ||
    AffixRules.SelectWeaponSet([0, 1, 2], 0, -1) != 2 ||
    AffixRules.SelectWeaponSet([0, 2], null, 1) != 2 ||
    AffixRules.SelectWeaponSet([], 0, 1) != -1)
    throw new Exception("Mouse wheel must cycle available weapon sets in either direction, starting with the active set.");
var discoveredSets = AffixRules.AvailableWeaponSets([0, 2], 0);
if (!discoveredSets.SequenceEqual([0, 1, 2]) ||
    AffixRules.SelectWeaponSet(discoveredSets, 0, 1) != 1 ||
    AffixRules.SelectWeaponSet(discoveredSets, 0, 2) != 2 ||
    !AffixRules.AvailableWeaponSets([0], 0).SequenceEqual([0, 1]) ||
    !AffixRules.AvailableWeaponSets([0], 2).SequenceEqual([0, 1, 2]) ||
    AffixRules.AvailableWeaponSets([], null).Length != 0)
    throw new Exception("A missing inventory holder must not silently remove weapon set 2 from cycling.");
int wheelRemainder = 0;
if (MouseWheelListener.WheelDelta(0x00780000) != 120 ||
    MouseWheelListener.WheelDelta(0xFF880000) != -120 ||
    AffixRules.WeaponWheelSteps(ref wheelRemainder, 60) != 0 ||
    AffixRules.WeaponWheelSteps(ref wheelRemainder, 60) != 1 || wheelRemainder != 0 ||
    AffixRules.WeaponWheelSteps(ref wheelRemainder, -180) != -1 || wheelRemainder != -60 ||
    AffixRules.WeaponWheelSteps(ref wheelRemainder, -60) != -1 || wheelRemainder != 0 ||
    AffixRules.WeaponWheelSteps(ref wheelRemainder, 240) != 2)
    throw new Exception("Mouse wheel input must preserve signed deltas and accumulate partial notches.");
using (var simulatedWheel = new MouseWheelListener())
{
    simulatedWheel.Refresh();
    simulatedWheel.RecordWheel(0x00780000, false);
    if (simulatedWheel.TakeDelta() != 0)
        throw new Exception("Wheel input must be ignored when Alt is not held.");
    simulatedWheel.RecordWheel(0x00780000, true);
    simulatedWheel.RecordWheel(0xFF880000, true);
    simulatedWheel.RecordWheel(0x00780000, true);
    if (simulatedWheel.TakeDelta() != 120 || simulatedWheel.TakeDelta() != 0)
        throw new Exception("Wheel events must accumulate and be consumed exactly once.");
}
if (OperatingSystem.IsWindows())
{
    using var listener = new MouseWheelListener();
    if (!listener.Start() || !listener.IsRunning)
        throw new Exception($"Mouse wheel listener failed to start: {listener.Error}");
    listener.Dispose();
    if (listener.IsRunning || listener.Error != null)
        throw new Exception($"Mouse wheel listener failed to stop: {listener.Error}");
    using var expired = new MouseWheelListener();
    if (!expired.Start()) throw new Exception($"Mouse wheel watchdog failed to start: {expired.Error}");
    if (!SpinWait.SpinUntil(() => !expired.IsRunning, TimeSpan.FromSeconds(4)))
        throw new Exception("Mouse wheel listener did not stop after its heartbeat expired.");
    expired.Dispose();
    if (expired.Error != null) throw new Exception($"Mouse wheel watchdog failed: {expired.Error}");
}
var bowWithShield = AffixRules.WeaponSwapPlans("Bow", swordHand, shieldHand).Single();
var bowWithQuiver = AffixRules.WeaponSwapPlans("Bow", bowHand, quiverHand).Single();
if (!bowWithShield.RemoveMain || !bowWithShield.RemoveOffhand ||
    !bowWithQuiver.RemoveMain || bowWithQuiver.RemoveOffhand || !bowWithQuiver.Label.Contains("keeps quiver") ||
    !AffixRules.WeaponSwapPlans("Quiver", swordHand, shieldHand).Single().Note.Contains("requires a bow") ||
    !AffixRules.WeaponSwapPlans("Shield", bowHand, quiverHand).Single().Note.Contains("Incompatible"))
    throw new Exception("Two-handed and off-hand swaps must account for incompatible equipment and bow/quiver compatibility.");
var dualSword = AffixRules.WeaponSwapPlans("One Hand Sword", swordHand, secondSword);
var incompatibleSword = AffixRules.WeaponSwapPlans("One Hand Sword", bowHand, quiverHand);
if (dualSword.Count != 2 || !dualSword[0].RemoveMain || dualSword[0].RemoveOffhand ||
    dualSword[1].RemoveMain || !dualSword[1].RemoveOffhand ||
    !incompatibleSword[0].RemoveOffhand || incompatibleSword[1].RemoveOffhand ||
    !incompatibleSword[1].Note.Contains("compatible"))
    throw new Exception("Dual-wield comparisons must separate hands and remove an incompatible quiver.");
var giant = AffixRules.WeaponSwapPlans("Two Hand Sword", swordHand, shieldHand);
if (giant.Count != 3 || !giant[0].RemoveOffhand || !giant[0].Label.Contains("without Giant's Blood") ||
    giant[1].RemoveOffhand || !giant[1].Note.Contains("Requires Giant's Blood") ||
    !giant[2].RemoveOffhand || !giant[2].Note.Contains("Requires Giant's Blood"))
    throw new Exception("Two-handed martial weapons must distinguish normal and conditional Giant's Blood swaps.");
if (AffixRules.GiantBloodContext(null).Count != 0 || AffixRules.GiantBloodContext(false).Count != 0 ||
    !string.Join(" ", AffixRules.GiantBloodContext(true)).Contains("tripled martial-weapon attribute requirements") ||
    !string.Join(" ", AffixRules.GiantBloodContext(true)).Contains("weapon-set allocation") ||
    !giant[1].Note.Contains("verify weapon attribute requirements"))
    throw new Exception("Keystone context requires a readable allocation and must preserve weapon-set and requirement caveats.");
if (!AffixRules.WeaponSwapPlans("Dagger", null, emptyHand).Single().Note.Contains("unavailable") ||
    !AffixRules.WeaponSwapPlans("Dagger", new("Dagger", null), emptyHand).Single().Note.Contains("unavailable") ||
    !AffixRules.WeaponSwapPlans("Dagger", new("Unknown", []), emptyHand).Single().Note.Contains("unavailable"))
    throw new Exception("Missing or unreadable hands must not be interpreted as empty.");
var bothHandSection = AffixRules.SwapSection("Both hands", "",
    swordHand.Mods.Concat(shieldHand.Mods), [new("+5% to Fire Resistance", 1)], currentResistances, null, null, []);
if (bothHandSection[4].Text != "Fire 74%" || !bothHandSection[2].Text.Contains("-35% Fire"))
    throw new Exception("A two-handed swap must subtract both displaced items from resistance projections.");
var plainSword = new AffixRules.WeaponHand("One Hand Sword", [new("+20 to Strength", 1)]);
AffixRules.Modifier[] plainCandidate = [new("+30 to Strength", 1)];
var shieldSwap = AffixRules.WeaponSwapPlans("Two Hand Sword", plainSword, shieldHand);
var displacedShieldMods = plainSword.Mods.Concat(shieldHand.Mods).ToArray();
if (!shieldSwap[0].RemoveOffhand || shieldSwap[1].RemoveOffhand ||
    !AffixRules.HasResistanceModifier(displacedShieldMods, plainCandidate) ||
    AffixRules.HasResistanceModifier(plainSword.Mods, plainCandidate) ||
    !AffixRules.HasResistanceModifier([], [new("10% increased effect of Fire Resistance", 1)]) ||
    !AffixRules.HasResistanceModifier([], [new("+20% to [Resistances|Cold Resistance]", 1)]))
    throw new Exception("Resistance display must include a displaced shield but omit a retained shield and resistance-free weapons.");
var noWeaponResistances = AffixRules.SwapSection("Main hand", "", plainSword.Mods, plainCandidate,
    [], null, null, [], showResistances: AffixRules.HasResistanceModifier(plainSword.Mods, plainCandidate));
var shieldResistances = AffixRules.SwapSection("Both hands", "", displacedShieldMods, plainCandidate,
    [], null, null, [], showResistances: AffixRules.HasResistanceModifier(displacedShieldMods, plainCandidate));
if (noWeaponResistances.Any(line => line.Text.Contains("Resistances after swap") ||
                                   line.Tone is AffixRules.InsightTone.Fire or AffixRules.InsightTone.Cold or
                                       AffixRules.InsightTone.Lightning or AffixRules.InsightTone.Chaos) ||
    !shieldResistances.Any(line => line.Text == "Resistances after swap:") ||
    !shieldResistances.Any(line => line.Text == "Fire unavailable") ||
    !shieldResistances.Any(line => line.Text.Contains("-30% Fire")))
    throw new Exception("Resistance-free weapon comparisons must omit resistance rows; shield resistance losses must remain visible.");
var localWeaponSection = AffixRules.SwapSection("Main hand", "",
    [new("100% increased Physical Damage", 1, true), new("+100 to Accuracy Rating", 1, true)],
    [new("140% increased Physical Damage", 1, true), new("20% increased Attack Speed", 1, true)],
    [], null, null, []);
if (localWeaponSection[1].Text != "Gains: none recognized" ||
    localWeaponSection[2].Text != "Losses: none recognized" ||
    !localWeaponSection.Any(x => x.Text.Contains("140% increased Physical Damage (local weapon mod)")) ||
    !localWeaponSection.Any(x => x.Text.Contains("+100 to Accuracy Rating (local weapon mod)")) ||
    localWeaponSection[4].Text != "Fire unavailable")
    throw new Exception("Local weapon stats must not be presented as global gains or losses, and missing set resistances stay unknown.");
Console.WriteLine("Affix rule tests passed.");
