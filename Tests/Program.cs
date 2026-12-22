using System;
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
Console.WriteLine("Affix rule tests passed.");
