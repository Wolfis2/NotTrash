using System;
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
    int actual = AffixRules.Score("Two Hand Sword", true, mods, stats, itemLevel);
    if (actual != expected) throw new Exception($"Magic sword: expected {expected} stars at item level {itemLevel}, got {actual}");
}

static void ExpectProfile(AffixRules.Profile profile, string itemClass, bool magic, int itemLevel, int? requiredLevel,
    int expected, params AffixRules.Modifier[] mods)
{
    int actual = AffixRules.Score(itemClass, magic, mods, itemLevel: itemLevel, requiredLevel: requiredLevel, profile: profile);
    if (actual != expected) throw new Exception($"{profile} {itemClass}: expected {expected} stars, got {actual}");
}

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
    [new("<unknown LocalPhysicalDamagePct:155>", 75)], goodSwordBase, 82);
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

static void ExpectUnique(string name, string itemClass, int expected, params AffixRules.Modifier[] mods)
{
    var result = AffixRules.EvaluateUnique(name, itemClass, mods);
    if (result.Stars != expected) throw new Exception($"{name}: expected {expected} unique stars, got {result.Stars}");
}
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
if (!skillGainHint.Contains("spell") || skillGainHint.Contains("attack") || !skillGainHint.Contains("weapon set") ||
    AffixRules.SkillBarGainHints(oldSkillLevels, newSkillLevels, new(false, true)).Count != 0 ||
    AffixRules.SkillBarGainHints(oldSkillLevels, newSkillLevels, null).Count != 0 ||
    AffixRules.SkillBarGainHints(newSkillLevels, oldSkillLevels, new(true, true)).Count != 0 ||
    AffixRules.SkillBarGainHints(oldSkillLevels, oldSkillLevels, new(true, true)).Count != 0 ||
    AffixRules.SkillBarGainHints([], [new("+2 to Level of all Spell Skills while on Low Life", 1)], new(true, false)).Count != 0 ||
    !string.Join(" ", AffixRules.SkillBarGainHints([], newSkillLevels, new(true, true))).Contains("spell and attack") ||
    !string.Join(" ", AffixRules.SkillBarGainHints([], [new("+1 to Level of all Attack Skills", 1)], new(false, true))).Contains("attack"))
    throw new Exception("Skill-bar swap hints require a recognized gain and a matching readable category.");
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
AffixRules.Attributes currentAttributes = new(245, 165, 95);
AffixRules.GearRequirement[] gearRequirements =
[
    new("Ring1", "old ring", new(240, 0, 0)),
    new("Gloves1", "gloves", new(230, 0, 0)),
    new("Boots1", "boots", new(0, 160, 0)),
    new("<candidate>", "new item", new(0, 0, 110))
];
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
AffixRules.ResistanceReading[] currentResistances =
[
    new("Fire", 75, null, 109), new("Cold", 75, null, 80),
    new("Lightning", 75, null, 84), new("Chaos", 56, null, 56)
];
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
if (!blankSection.Any(x => x.Text == "Removed (not evaluated): (unreadable modifier)"))
    throw new Exception("Blank item modifiers must not be silently treated as understood.");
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
if (fireAtUnknownCap[4].Text != "Fire 76%" || fireAtUnknownCap[5].Text != "Cold ?")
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
if (!defenceText.Contains("Fire: 60% (uncapped ?; cap 75%)") || !defenceText.Contains("Chaos: -20% (uncapped ?; cap 75%)") ||
    !defenceText.Contains("+15% Fire resistance") || defenceText.Contains("+95% Chaos"))
    throw new Exception($"Defence guidance should use the largest known elemental shortfall: {defenceText}");
var unknownDefence = string.Join(" ", AffixRules.ResistanceGuidance(
    [new("Fire", 0, null), new("Cold", null, 75), new("Lightning", 150, 75), new("Chaos", -20, 0)]));
if (!unknownDefence.Contains("Fire: 0% (uncapped ?; cap ?)") || !unknownDefence.Contains("Lightning: ? (uncapped ?; cap 75%)") ||
    unknownDefence.Contains("Next defence check") || !unknownDefence.Contains("not zero"))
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
    !inferredResistances.Contains("Chaos: 56% (uncapped 56%; cap ?)"))
    throw new Exception($"Infer caps only when a higher uncapped value demonstrates a cap: {inferredResistances}");
var buildHints = AffixRules.ItemHints("Amulet", false, [new("+3 to Level of all [Melee] Skills", 75)], true);
if (!string.Join(" ", buildHints).Contains("Eviscerate")) throw new Exception("Melee skill amulet should have a build hint.");
var craftHints = AffixRules.ItemHints("Two Hand Sword", true, [new("140% increased Physical Damage", 75)], true);
if (!string.Join(" ", craftHints).Contains("Greater Essence of Haste") ||
    !string.Join(" ", craftHints).Contains("suffix"))
    throw new Exception("Eligible sword should have conditional essence guidance.");
var speedHints = AffixRules.ItemHints("Two Hand Sword", true,
    [new("140% increased Physical Damage", 75), new("20% increased Attack Speed", 60)], true);
if (string.Join(" ", speedHints).Contains("Greater Essence of Haste"))
    throw new Exception("Do not suggest an attack-speed essence when the sword already has attack speed.");
var corruptedHints = AffixRules.ItemHints("Two Hand Sword", true, [new("140% increased Physical Damage", 75)], false);
if (string.Join(" ", corruptedHints).Contains("essence", StringComparison.OrdinalIgnoreCase) || !string.Join(" ", corruptedHints).Contains("restricted"))
    throw new Exception("A corrupted or mirrored sword must not get an ordinary crafting recommendation.");
if (string.Join(" ", AffixRules.ItemHints("Two Hand Sword", true, [new("140% increased Physical Damage", 75)], null)).Contains("essence", StringComparison.OrdinalIgnoreCase))
    throw new Exception("Unknown item state must not get an ordinary crafting recommendation.");
AffixRules.Modifier[] fastBoots = [new("30% increased Movement Speed", 65), new("+40% to Fire Resistance", 75)];
var bootCraft = string.Join(" ", AffixRules.ItemHints("Boots", true, fastBoots, true, 46));
if (!bootCraft.Contains("Greater Essence of the Body") || !bootCraft.Contains("100-119 life") ||
    !bootCraft.Contains("modifier groups") ||
    string.Join(" ", AffixRules.ItemHints("Boots", true, fastBoots, true, 45)).Contains("Essence of the Body") ||
    string.Join(" ", AffixRules.ItemHints("Boots", true, fastBoots, true)).Contains("Essence of the Body") ||
    string.Join(" ", AffixRules.ItemHints("Boots", false, fastBoots, true, 82)).Contains("Essence of the Body") ||
    string.Join(" ", AffixRules.ItemHints("Boots", true, fastBoots, false, 82)).Contains("Essence of the Body") ||
    string.Join(" ", AffixRules.ItemHints("Boots", true, fastBoots, null, 82)).Contains("Essence of the Body") ||
    string.Join(" ", AffixRules.ItemHints("Boots", true,
        [new("30% increased Movement Speed", 65), new("+60 to maximum Life", 33)], true, 82)).Contains("Essence of the Body") ||
    string.Join(" ", AffixRules.ItemHints("Boots", true,
        [new("25% increased Movement Speed", 46)], true, 82)).Contains("Essence of the Body"))
    throw new Exception("Boot crafting guidance must require an eligible, known-state magic base without existing life.");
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
    !shieldResistances.Any(line => line.Text == "Fire ?") ||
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
    localWeaponSection[4].Text != "Fire ?")
    throw new Exception("Local weapon stats must not be presented as global gains or losses, and missing set resistances stay unknown.");
Console.WriteLine("Affix rule tests passed.");
