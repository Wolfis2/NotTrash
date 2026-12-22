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
ExpectScore("Boots", false, 0,
    new("+120 to maximum Life", 54), new("30% increased Movement Speed", 65),
    new("+36% to Fire Resistance", 71), new("+36% to Cold Resistance", 71));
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
Console.WriteLine("Affix rule tests passed.");
