# Affix Stars

A quiet, read-only ExCore2 overlay for identified magic and rare items in the
open inventory and visible normal or guild stash. Pulsing yellow-to-red stars
flag recognised, potentially desirable affix combinations. A cyan border
marks flagged items of item level 83 or above; their item level also appears
in the corner where there is room. This is the item level, not the level
required to equip the item. It does not move items, send requests, query
prices, or examine unique items.

## Use

Put this repository in `ExileCore2\Plugins\Source\AffixStars`, restart ExCore2,
and enable **Affix Stars** in plugin settings. Stars disappear when their
inventory or stash closes. Open the ExCore menu (normally F12) to click
**STARS ON/OFF** to the left of the inventory item grid; the setting is saved. The plugin
settings also offer a stash toggle and star size.

**Stars are a screening heuristic, not a price.** Three stars do not
guarantee an expensive item: base type, overall defences or damage, other
mods, corruption, demand, league, and time all matter. Item level 83 alone
does not add a star or prove an item is valuable. Price-check before selling
or fracturing. Unrecognised items are not necessarily worthless.

The rules require English modifier translations, regular explicit modifiers,
and the 1.0 mod levels and values below. They deliberately ignore implicits,
socket effects, and unfamiliar/special modifiers; they are not a complete
list of valuable affixes. A different game patch or stale ExCore data can
change or prevent matches. The overlay has not been validated against every
stash type or live game resolution.

## Rules and research snapshot

This is a fixed snapshot, **22 December 2026**, not a live feed:

* Armour, shields and jewellery: top-tier flat life, individual elemental or
  chaos resistance. Rings and amulets also recognise top-tier all-elemental
  resistance. Body armour and amulets recognise top-tier spirit; boots
  recognise 35% movement speed. Body armour, helmets and boots recognise their
  top-tier armour-applies-to-elemental-damage modifier.
* Amulets: top-tier melee, minion, projectile, spell or trap skill levels, plus
  lower spell-skill levels. Two-hand swords, bows, crossbows and daggers:
  top-tier applicable skill levels, increased and added physical damage,
  and attack speed. Crossbows also recognise T1 grenade cooldown uses.
* Quivers: top-tier projectile levels, bow damage and extra-projectile
  chance. Bows recognise T1 extra-projectile chance; quivers, gloves and
  rings recognise T1 added physical attack damage; quivers and gloves
  recognise T1 attack speed.
* A rare needs at least three different recognised useful stats, including at
  least one recognised premium roll. An amulet with T1 skill levels and T1
  spirit is an exception and gets one star even with only those two stats.
  A magic item can be flagged for a single T1 life or movement roll, or a
  recognised amulet skill roll; otherwise it needs two recognised useful
  stats including a premium roll.
* Non-T1 life and resistance can contribute to the combination without
  contributing a star. Minimums are 100 life on boots, gloves and amulets,
  160 on body armour, 120 on helmets and belts, 80 on rings, and 130 on
  shields; 31% individual elemental resistance, 16% chaos resistance, or
  12% all-elemental resistance on rings and amulets. Other recognized
  premium mods count toward the combination. Duplicate stats count once;
  different amulet skill-level rolls also share one category.
* Rare boots also require at least 30% movement speed. Boots with only three
  recognized useful stats get at most one star. For example, 157 life and
  15% movement speed with weak suffixes get no star.
* Eligible items receive up to three stars according to the number of
  recognised premium rolls, not the number of all useful stats. For example,
  T1 life and two different T1 elemental resistances on body armour give
  three stars. A T1 intelligence roll on a sword contributes none. Lower-tier
  spell-skill amulet rolls are intentionally treated as premium exceptions.
  Unknown mods don't help the count, including other potentially valuable
  weapon affixes.

[poe.ninja's Conquerors ladder](https://poe.ninja/poe2/builds/conquerorsofwraeclast),
as reported in [9SKY's 20 December snapshot](https://ninthskygames.com/en/poe2/guides/poe2-build-tier-list),
contained 124,079 indexed trade characters: Master at Arms was 23.4%,
Acolyte of Chayula 14.0%, Infiltrator 9.6%, Deadeye 6.1%, and Gemling
Legionnaire 5.8%. These are ladder shares, not sales or player-wide shares.
The [Eviscerate guide](https://maxroll.gg/poe2/build-guides/eviscerate-master-at-arms-build-guide)
recommends high physical damage and melee levels on two-hand swords and
life, resistance and armour on gear. The
[Gas Arrow guide](https://ninthskygames.com/en/poe2/guides/blazing-vortex-infiltrator)
describes projectile levels and damage on rares but uses a unique bow. This
informed the narrow rules; it does not prove a rare's price or that every
popular build buys the same item.

The [boots crafting guide](https://brandon-van-zyl.github.io/poe2-crafting-guide/recipes/boots/)
targets 30–35% movement speed, life and two or more resistances, and notes
that such boots can be common on trade. The [armour guide](https://brandon-van-zyl.github.io/poe2-crafting-guide/recipes/armour/)
targets defence, life and resistances. The
[Freezing Trap Infiltrator guide](https://maxroll.gg/poe2/build-guides/freezing-trap-infiltrator)
values trap skill levels and high physical damage. These sources informed
the combination filters, but the thresholds are plugin heuristics, not
measured market prices. In particular, weapon base DPS and many defensive
mods are not evaluated. The [item-level guide](https://raiddex.com/en/path-of-exile-2/guides/item-level)
reports that regular top-tier equipment mods unlock by item level 82; the
83+ accent is a visual cue, not a claim that 83 unlocks a higher tier.

For general item evaluation, [RaidDex's 1.0 guide](https://raiddex.com/en/path-of-exile-2/guides/how-to-evaluate-items)
discusses base type, rolls, open affixes, corruption, and slot-specific stats.
[Antewise's price-checking guide](https://antewise.com/path-of-exile-2/how-to-price-check-items/)
recommends comparing a cluster of listings using the two or three relevant
mods, rather than assuming an exact match or a single asking price proves
value. The plugin does not check listings, open affixes, corruption, base
defences, or weapon DPS, so it cannot make that determination itself.

Tier boundaries were checked against ExileDB's patch 1.0 data for
[life by slot](https://exiledb.com/guides/max-life-by-slot),
[body armour](https://exiledb.com/mods/body-armours),
[amulets](https://exiledb.com/mods/amulets),
[rings](https://exiledb.com/mods/rings),
[boots](https://exiledb.com/mods/boots), and
[two-hand swords](https://exiledb.com/mods/two-hand-swords),
[bows](https://exiledb.com/mods/bows),
[crossbows](https://exiledb.com/mods/crossbows),
[daggers](https://exiledb.com/mods/daggers),
[quivers](https://exiledb.com/mods/quivers) and
[gloves](https://exiledb.com/mods/gloves).
ExCore's modifier level is checked as well as the rolled value, so a lower
tier with an overlapping roll is not automatically considered T1.

poe.ninja's [API policy](https://poe.ninja/docs/api) explicitly excludes
third-party use of its builds API. This plugin makes no API calls and does
not attempt to reconstruct that API.

## Development

With .NET 10, build against an ExCore2 installation:

```powershell
dotnet build -p:exileCore2Package="C:\path\to\ExileCore2"
dotnet run --project Tests\AffixStars.Tests.csproj
```
