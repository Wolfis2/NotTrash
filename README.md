# NotTrash

NotTrash is a read-only ExCore2 overlay for identified magic and rare items and
a small set of uniques in the
open inventory, equipped gear and visible normal or guild stash. Equipped
gear is marked only while the inventory is open; weapon marks follow the
active supported weapon set. Pulsing yellow-to-red stars
flag recognised, potentially desirable affix combinations. A cyan border
marks flagged items of item level 83 or above; their item level also appears
in the corner where there is room. This is the item level, not the level
required to equip the item. It does not move items, send requests, query
prices, or interact with items.

Identified magic and rare jewels are screened in the inventory and visible
stash. Jewels socketed in the passive tree are not scanned.

## Use

Clone this repository into `ExileCore2\Plugins\Source\NotTrash`, restart ExCore2,
and enable **NotTrash** in plugin settings. Stars disappear when their
inventory or stash closes. Click the gold star icon above the inventory grid,
beside HighlightedItems' default
button. Hover over the icon for its current state; it dims when stars are
hidden. When hints are enabled, that hover also shows readable current,
uncapped and maximum resistances, plus the amount over the cap where known
and the largest known elemental resistance shortfall as a possible defence
check. If all three elemental resistances are capped and readable, it instead
shows the smallest overcap buffer. It also lists readable empty armour and
jewellery slots as a gear check, if your build uses those slots. Unreadable
slots are reported as unavailable, not assumed empty. `?` means unavailable, not zero; missing caps
are not assumed to be 75%. When an uncapped value is greater than its
displayed current value, that current value is shown as an inferred cap.
An under-cap resistance cannot establish its own cap. These are current values, may include temporary
effects, and are not a complete gear or build recommendation. Compare them
with the character sheet. Hover over an item's star badge to see the recognised rolls and
combination rules that caused it to be flagged. The explanation is a
screening rationale, not a price. The setting is saved. The plugin
settings also offer a stash toggle and star size. Hints and warnings
can be switched off, as can unique stars. Build hints are examples, not
recommendations tailored to your character. For recognized spell- or
attack-skill-level modifiers, a hint may note that the skill bar contains a
matching category. This does not identify your main skill or establish an upgrade.
In comparisons, a spell or attack skill-level gain may also show a skill-bar
category match for that specific swap; check the actual skill and weapon set.
For a flagged Prism of Belief, a hint may also name an exact skill-bar match;
confirm the weapon set and jewel socket before relying on it. No hint does not
prove a skill is absent or that a jewel is unsuitable. Alt-hover also shows
this limited check for an unstarred Prism, including +1 and +2 rolls; it does
not compare against an equipped jewel.

For unequipped helmets, body armour, gloves, boots, belts, amulets, rings,
weapons, shields, foci, bucklers and quivers,
the comparison shows recognized item-mod gains in green and losses in red.
The shield classes introduced in 1.0 (tower shields, crest shields and
targes) are handled as shields for comparisons and affix screening.
These include selected unconditional damage (including bow-skill damage), speed, critical, accuracy and
defence modifiers as well as life, mana, Spirit, attributes, resistances and
skill levels. Unconditional life and mana regeneration rate and item rarity
modifiers are compared too. Defence values are item-mod differences, not character defence
totals. Added attack damage is compared by minimum and maximum, not by DPS.
Percentages labeled `inc.` are changes to increased-modifier amounts,
not percentage changes to your character's damage or critical chance. Changed
modifiers that cannot be evaluated are shown as neutral added/removed text,
not classified as gains or losses.
Each ring has its own section, including estimated character resistances after
replacing that ring. The coloured resistance values show the estimated uncapped
amount, without listing the cap. A question mark means the uncapped value
or an input is unknown. The estimate
uses the current uncapped values and recognized flat item-mod differences.
An unavailable slot is reported rather than silently omitted.

For weapons and off-hands, Alt-hover the item and use the mouse wheel to cycle
between weapon sets, including a third set if ExCore exposes it. Unreadable
set data is reported rather than silently skipping the set.
Each set shows separate main- and off-hand options where applicable. Swaps
that displace the other hand include its modifiers; bows keep an equipped
quiver. Two-handed axes, maces and swords show conditional Giant's Blood
alternatives rather than assuming the effect is allocated. A temporary Windows
mouse hook reads wheel movement only while the comparison is active; it does not
block input to the game. Comparisons for inactive sets do not have a reliable
character resistance baseline, so their resistance values show `?` when a
swap has a resistance modifier. Resistance rows are omitted when none of the
replaced items or the candidate affects resistance; a displaced shield is
included in that check. Local
weapon damage, attack speed, critical chance and accuracy modifiers are shown
as unevaluated item mods, not character-wide changes or DPS.

The comparison also warns about an unmet readable item-level requirement,
an estimated attribute shortfall for equipped gear, or a Spirit loss exceeding
the currently unreserved amount. It does not check skill-gem requirements or
support-gem capacity. Attribute and Spirit warnings use active-set character
values only. Equipped starred
items show their attribute requirements and current attributes.

Use **Alt-hover gear comparison** (on by default) to inspect identified gear
without adding icons: hover over an item, then hold Alt in the inventory or stash,
or hover over an equipped item to see its requirements. For starred gear,
hover the badge for the valuation explanation and Alt-hover the item for the
comparison. If Alt-hover is disabled, both appear in the badge explanation.
Hints and stars must be enabled.

These are limited estimates, not complete character calculations: changes
to caps, percentages, conditional modifiers, passives, unique interactions
and some runes may change the result. Detected but unsupported resistance
effects leave the affected projections unknown.
Readable empty armour and jewellery slots are labelled as empty; empty weapon
hands are treated as empty. Unreadable equipment cannot be compared. No warning does
**not** mean a swap is safe, and no comparison indicates an upgrade. Check
your resistances and the requirements of equipped gear and skills yourself.
Ring comparisons are skipped when Kalandra's Touch is a candidate or equipped,
because changing either ring can change the reflected modifiers. They are also
skipped when a ring slot or unique ring's identity cannot be read. Ring and
belt comparisons are skipped when Ingenuity is involved or the belt's identity
is unreadable, because its effect on ring bonuses is not modeled.

### Valuation profiles

Choose a profile in the plugin settings; **Endgame** is the default.

* **Levelling:** keeps endgame signals and adds one-star campaign-gear
  combinations, such as movement speed with life or resistance on magic
  boots, and life with resistances on other gear. The thresholds depend on
  the item's **required level** (up to 65), not its item level.
* **League start:** adds similar early-gear combinations with higher
  thresholds, as a rough screening aid for a fresh economy. It does not
  know the league's age or current prices.
* **Endgame:** uses the combinations below, including the more permissive
  T2 life/resistance and physical-sword rules.
* **Uber endgame:** only shows magic and rare equipment with at least two endgame stars and
  item level 82 or above. This is a strict heuristic; valuable lower-item-level
  items or single-roll crafting bases may be hidden. Jewels instead require
  three compatible recognized modifiers, with no item-level requirement.
  The selected unique high-roll rules are the same in all profiles.

Jewels use the same combination thresholds for League Start, Levelling and
Endgame; the more restrictive Uber rule is described below.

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
stash type or live game resolution. ExCore's untranslated
`LocalPhysicalDamagePct` stat is recognised as local increased physical damage.
NotTrash uses the game's stat identifiers for attack skill levels and armour
applied to elemental damage when ExCore mis-translates them after the 1.0.1
patch. Other translations still depend on ExCore and may also be incorrect
until it is updated; check important items and comparisons in game.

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
  stats including a premium roll, except for the combinations below.
* A magic two-hand sword gets one star as a crafting base when it has item
  level 82+, at least 140% local physical damage, and a base physical DPS
  of at least 110. This includes T2 and some T3 physical rolls; missing
  base data prevents this estimate. It is not a guarantee of trade value.
* Uncorrupted, unmirrored magic boots with item level 82+, a T2 30% movement
  prefix and a T1 or T2 single-resistance suffix get one star as a possible
  crafting base when both affix sides are readable. The Uber profile excludes
  one-star bases. Check the base, cost and current market before crafting.
* A rare piece with strong flat life and two different strong resistances
  gets at least one star even without a T1 roll. Life minimums are 200 on
  body armour, 140 on helmets and belts, 120 on boots, gloves and amulets,
  100 on rings, and 160 on shields. At least one resistance must be
  elemental at 36% or more; the other must be a different elemental
  resistance at 36% or chaos at 20%. Rare boots also need 30% movement speed
  for this exception.
* Non-T1 life and resistance can contribute to the combination without
  contributing a star. Minimums are 100 life on boots, gloves and amulets,
  160 on body armour, 120 on helmets and belts, 80 on rings, and 130 on
  shields; 31% individual elemental resistance, 16% chaos resistance, or
  12% all-elemental resistance on rings and amulets. Other recognized
  premium mods count toward the combination. Duplicate stats count once;
  different amulet skill-level rolls also share one category.
* Rare boots generally require at least 30% movement speed. As a one-star
  exception, 25% movement boots can qualify with T1 life and two different
  strong resistances (at least one elemental resistance at 36% or more; the
  other at least 36% elemental or 16% chaos). Boots with only three
  recognized useful stats get at most one star. For example, 157 life and
  15% movement speed with weak suffixes get no star.
* Rare body armour with estimated armour of at least 1,500, at least 38%
  armour applying to elemental damage, and two supporting rolls (100 life,
  25 strength, 31% elemental resistance, or 16% chaos resistance) gets at
  least one star. Different resistances count separately.
* A rare helmet with T1 flat life, T1 armour applying to elemental damage,
  and a T1 or T2 local armour-and-life or armour-and-mana hybrid modifier
  gets at least one star. Each hybrid modifier counts once as support,
  rather than treating its two lines as separate T1 affixes.
* Regular Ruby, Emerald, Sapphire and Diamond jewels: at least two distinct,
  compatible recognized modifiers, including an offensive roll, earn one
  star. Examples include sword damage and Rage on melee hit, spell damage
  and cast speed, and minion damage and minion attack/cast speed. Attack,
  projectile, spell, physical and elemental damage, weapon-specific damage,
  bleed/poison magnitude, elemental penetration, critical damage bonus,
  speed and energy shield are recognized within selected 1.0 roll ranges.
  A +1% maximum elemental resistance can support an otherwise compatible
  offensive combination; it does not earn a star alone.
  Different weapon types, different elements and player/minion stats are
  not assumed to be compatible. Rare jewels earn two stars for three
  compatible rolls and three for four; magic jewels get at most one.
  A 2% speed roll is accepted. These matches are not a complete list of
  useful jewel combinations.
* Time-Lost jewels use separate, limited rules: a Medium or Large radius
  upgrade plus 16–24% increased effect of small or notable passives in
  radius earns one star; both effects with the radius upgrade earn two.
  Uber requires all three modifiers. Their value depends heavily on socket
  position and allocated passives. Other Time-Lost combinations are not
  evaluated. Jewel item level does not affect these rules.
* Selected unique high rolls receive one star: Ingenuity with 28-30% on
  both ring bonuses, Ming's Heart with 38-40% extra chaos damage,
  Ghostwrithe with 36-37% chaos resistance, Atziri's Disdain with
  14-15% life as extra energy shield, and Prism of Belief with +3 to a
  named skill. Prism value depends heavily on the specific skill. These are fixed patch 1.0
  screening thresholds, not valuations. Most uniques are not evaluated.
  Their other rolls, corruptions and league prices can make a major difference.
* Mageblood, Headhunter, Temporalis, Pragmatism, Kalandra's Touch, Voices,
  Pale Sovereign's Demand, Morior Invictus, The Fallen Formation, The Vertex,
  Sine Aequo, Belmund's Bane, Against the Darkness, Grand Spectrum, Tabula Rasa,
  The Master's Reach, The Gnashing Sash, Runeseeker's Call and Makoto receive
  one star by name regardless of roll.
  These were notable in the December 2026 league snapshot; prices, variants
  and demand change. Price-check specific variants, including Voices' socket
  count, Mageblood's legacies, Grand Spectrum's jewel base and Pale Sovereign's
  Demand's affinities.
* A flagged magic two-hand sword with at least 140% physical damage may
  show a brief essence crafting hint if it is neither corrupted nor mirrored.
  If it has no recognized attack-speed modifier, the hint mentions Greater
  Essence of Haste. Check the suffix, modifier group and essence compatibility
  before using it. The hint does not establish an affordable or profitable craft.
* Flagged magic boots with at least 30% movement speed, item level 46 or
  above and no recognized maximum-life modifier may mention Greater Essence
  of the Body. It adds 100–119 life to eligible boots while upgrading them
  to rare. Check modifier groups and cost first; other outcomes remain random.
* Flagged uncorrupted, unmirrored non-jewel gear also shows how many explicit
  prefix and suffix records were recognized. Missing or impossible metadata
  is reported as unavailable. This is not a guarantee of open slots: verify
  hidden and special modifiers in the game's advanced description before crafting.
  The ordinary gear limits are summarized in this
  [1.0 crafting guide](https://www.pathofexile2wiki.wiki/guide/poe2-crafting);
  jewel limits differ and are not counted here.
* Rare two-hand swords with at least +3 all Attack Skills, or +4 melee
  skills, and estimated physical DPS of at least 450 get at least one star.
  The +4 melee roll supports this combination but is not a premium roll on
  its own. Both estimates use
  component base values, quality and applicable local explicit modifiers;
  they exclude runes and may therefore underestimate the displayed value.
  Missing base or quality data prevents these two estimates from qualifying.
* Eligible items receive up to three stars according to the number of
  recognised premium rolls, not the number of all useful stats, except for
  the one-star combination rules above. For example,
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
[weapon crafting guide](https://conquestcapped.com/guides/path-of-exile-2/weapon-crafting/)
discusses combining physical damage, attack speed and skill levels. A
[two-handed crafting guide](https://poexile.com/crafting/items/two-hand-physical/)
also identifies 140–150% physical damage as a budget magic crafting base.
[Maxroll's league-start guide](https://maxroll.gg/poe2/getting-started/comprehensive-league-start-leveling-guide)
recommends movement speed, life and resistance combinations while levelling;
the profile thresholds are plugin heuristics, not measured sale prices. The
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
mods are not evaluated beyond the specific sword and armour combinations above.
The [item-level guide](https://raiddex.com/en/path-of-exile-2/guides/item-level)
reports that regular top-tier equipment mods unlock by item level 82; the
83+ accent is a visual cue, not a claim that 83 unlocks a higher tier.

Jewel research uses [ExileDB's 1.0 jewel modifier pool](https://exiledb.com/mods/jewels)
and [Time-Lost Ruby data](https://exiledb.com/bases/time-lost-ruby), alongside
the [jewel guide](https://conquestcapped.com/guides/path-of-exile-2/best-jewels/)
and [Eviscerate Knight guide](https://conquestcapped.com/guides/path-of-exile-2/eviscerate-knight-build/),
which identifies sword damage and Rage on melee hit. The
[Minion Army guide](https://maxroll.gg/poe2/build-guides/minion-army-infernalist-build-guide)
identifies minion speed and critical damage. These are build-informed
screening rules, not trade-price measurements; niche, conversion and other
valuable combinations may be missed.
[Maximum resistance sources](https://vaal.tools/mechanics/maximum_resistances/)
list the three elemental +1% jewel suffixes.

Selected unique ranges were checked against ExileDB's 1.0 pages for
[Ingenuity](https://exiledb.com/uniques/ingenuity),
[Ming's Heart](https://exiledb.com/uniques/mings-heart),
[Ghostwrithe](https://exiledb.com/uniques/ghostwrithe),
[Atziri's Disdain](https://exiledb.com/uniques/atziris-disdain) and
[Prism of Belief](https://exiledb.com/uniques/prism-of-belief).
The additional name-based unique flags use the
[20 December usage and price snapshot](https://ninthskygames.com/en/poe2/guides/poe2-unique-tier-list)
and [21 December market snapshot](https://www.poe2vault.com/tools/economy), as well as
[22 December Pale Sovereign's Demand listings](https://www.poeoverlay.com/market-history/poe2/conquerors-of-wraeclast/jewels/pale-sovereigns-demand),
[The Vertex listings](https://www.poestash.com/poe2/market/item/the-vertex)
and [Belmund's Bane listings](https://www.poestash.com/poe2/market/item/belmunds-bane).
The seven later name-based flags use the
[23 December Conquerors trade snapshot](https://note.com/poe2note/n/nb28d28c8f312?hl=en);
[Against the Darkness](https://www.poe2wiki.net/wiki/Against_the_Darkness)
and [Grand Spectrum](https://www.poe2wiki.net/wiki/Grand_Spectrum) have
important variant differences. Listings and snapshots are not completed sales.
ExileDB's 1.0 pages cover [Mageblood](https://exiledb.com/uniques/mageblood),
[Headhunter](https://exiledb.com/uniques/headhunter),
[Temporalis](https://exiledb.com/uniques/temporalis),
[Pragmatism](https://exiledb.com/uniques/pragmatism),
[Kalandra's Touch](https://exiledb.com/uniques/kalandras-touch) and
[Voices](https://exiledb.com/uniques/voices). These are not live prices.
[Greater Essence of Haste](https://raiddex.com/en/path-of-exile-2/essences/greater-essence-of-haste)
adds attack speed to eligible magic melee weapons. The
[Greater Essence of the Body](https://raiddex.com/en/path-of-exile-2/essences/greater-essence-of-the-body)
adds life to eligible magic boots. The
[PoExile 1.0 boot guide](https://poexile.com/crafting/items/boots/) describes
starting with movement speed and a resistance, and the
[1.0 crafting guide](https://necrohorde.com/crafting) describes essences,
the restrictions of corruption, and the risks of crafting. Prices, patch
changes and individual item states must be checked before spending currency.

For general item evaluation, [RaidDex's 1.0 guide](https://raiddex.com/en/path-of-exile-2/guides/how-to-evaluate-items)
discusses base type, rolls, open affixes, corruption, and slot-specific stats.
[Antewise's price-checking guide](https://antewise.com/path-of-exile-2/how-to-price-check-items/)
recommends comparing a cluster of listings using the two or three relevant
mods, rather than assuming an exact match or a single asking price proves
value. The plugin does not check listings or open affixes, and only checks
corruption and item defences or DPS for specific rules; it cannot determine
market value itself.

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

NotTrash does not currently simulate your build, assess passive interactions,
rank upgrades, or provide a step-by-step crafting planner. Its limited item
comparisons and skill-bar hints are not a replacement for a build calculator.

## Development

With .NET 10, build against an ExCore2 installation:

```powershell
dotnet build NotTrash.csproj -p:exileCore2Package="C:\path\to\ExileCore2"
dotnet run --project Tests\AffixStars.Tests.csproj
```
