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

Inset frames use copper, gold and violet for one, two and three
stars; teal marks a crafting opportunity without stars. They reflect the
existing screening, not an item price or upgrade rating. Disable **Item
frames** in settings to keep the badges without the frames.

Identified magic and rare jewels are screened in the inventory and visible
stash. Jewels socketed in the passive tree are not starred.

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
slots are reported as unavailable, not assumed empty. Missing caps
are not assumed to be 75%. When an uncapped value is greater than its
displayed current value, that current value is shown as an inferred cap.
An under-cap resistance cannot establish its own cap. These are current values, may include temporary
effects, and are not a complete gear or build recommendation. Compare them
with the character sheet. Hover over an item's star badge to see the recognised rolls and
combination rules that caused it to be flagged. A small gold hammer marks
supported crafting opportunities, including some unstarred items; hover it
for options and risks. Explanation panels prefer a nearby position that avoids
the item and its game tooltip when screen space allows. Gold identifies an option, red a potential loss and
amber a warning; green and red in comparisons still mean gains and losses.
The hammer does not establish that a craft is profitable or even possible
without checking the item. These markers require hints and stars to be enabled.
The explanation is a screening rationale, not a price. The setting is saved. The plugin
shows a short next-step summary for starred items and explains that an
unstarred Alt-hover item has not been flagged by a supported rule; some gear
and jewels also show which screening condition was missing. A possible
crafting candidate can report why its marker was withheld when its item data
is incomplete or restricted. Neither
result is a sell or upgrade verdict; unreadable modifiers are called out.
For supported starred rare or magic gear, trade-search hints may suggest up to
two recognized rolls as starting filters. Compare the base, item level,
other modifiers and current listings; asking prices do not establish sale value.
The settings also offer a stash toggle, star size and panel text size. Hints and warnings
can be switched off, as can unique stars. Build hints are examples, not
recommendations tailored to your character. For selected recognized spell or
attack modifiers, a hint may note that the skill bar contains a matching
category. This does not identify your main skill or establish an upgrade.
In gear and regular-jewel comparisons, a gain to a matching modifier may also
show a category match and up to three skill-bar examples for that specific swap;
check whether the bonus actually applies to the skill and weapon set.
For a flagged Prism of Belief, a hint may also name an exact skill-bar match;
confirm the weapon set and jewel socket before relying on it. No hint does not
prove a skill is absent or that a jewel is unsuitable. Alt-hover also shows
this limited check for an unstarred Prism, including +1 and +2 rolls; it does
not compare against an equipped jewel.

Alt-hover a regular magic or rare Ruby, Emerald, Sapphire or Diamond jewel to
compare its recognized item modifiers with socketed regular jewels. Use the
mouse wheel to cycle when more than one can be read. The displayed index is
the passive-jewel inventory index, not a labelled location on the tree.
Unique, Time-Lost and unreadable jewels are not compared. Results do not
evaluate socket location, allocated passives, weapon sets, conditional effects
or whether a swap is an upgrade; verify them in game.

For unequipped helmets, body armour, gloves, boots, belts, amulets, rings,
weapons, shields, foci, bucklers and quivers,
the comparison shows recognized item-mod gains in green and losses in red.
The shield classes introduced in 1.0 (tower shields, crest shields and
targes) are handled as shields for comparisons and affix screening.
These include selected unconditional damage (including bow-skill damage), speed, critical, accuracy and
defence modifiers as well as life, mana, Spirit, attributes, resistances and
skill levels. Skill Speed is shown separately from attack and cast speed.
Unconditional life and mana regeneration rate and item rarity
modifiers are compared too. Defence values are item-mod differences, not character defence
totals. Added attack damage is compared by minimum and maximum, not by DPS.
Percentages labeled `inc.` are changes to increased-modifier amounts,
not percentage changes to your character's damage or critical chance. Changed
modifiers that cannot be evaluated are shown as neutral added/removed text,
not classified as gains or losses.
Each ring has its own section, including estimated character resistances after
replacing that ring. The coloured resistance values show the estimated uncapped
amount, without listing the cap. ExCore omits zero-valued stats; a missing
uncapped value is treated as zero only in a consistent snapshot with at least
two other uncapped resistance readings and no conflicting current value.
Otherwise an unreadable value is explicitly labelled unavailable. The estimate
uses the current uncapped values and recognized flat item-mod differences.
When the effective resistance can also be estimated, a swap that lowers it
gets an amber resistance-risk warning. A loss absorbed by overcap does not.
If a readable cap shows a resistance below its maximum, a swap that raises
its estimated effective value also highlights that defence opportunity.
These warnings are incomplete; missing readings and unsupported effects can
prevent a warning, and buffs or other mechanics can change the result.
An unavailable slot is reported rather than silently omitted.

For weapons and off-hands, Alt-hover the item and use the mouse wheel to cycle
between weapon sets, including a third set if ExCore exposes it. Unreadable
set data is reported rather than silently skipping the set.
Each set shows separate main- and off-hand options where applicable. Swaps
that displace the other hand include its modifiers; bows keep an equipped
quiver. Two-handed axes, maces and swords show conditional Giant's Blood
alternatives rather than assuming the effect is allocated.
If the readable passive tree includes Giant's Blood, the comparison notes it
but still asks you to verify weapon-set allocation and its tripled martial
weapon attribute requirements. Equivalent effects and unreadable passives
remain unknown.
The temporary Windows
mouse hook reads wheel movement only while the comparison is active; it does not
block input to the game. Comparisons for inactive sets do not have a reliable
character resistance baseline, so their resistance values show unavailable when a
swap has a resistance modifier. Resistance rows are omitted when none of the
replaced items or the candidate affects resistance; a displaced shield is
included in that check. Local
weapon damage, attack speed, critical chance and accuracy modifiers are shown
as unevaluated item mods, not character-wide changes or DPS.

The comparison also warns about an unmet readable item-level requirement,
an estimated attribute shortfall for equipped gear, or a Spirit loss exceeding
the currently unreserved amount. It can also warn when a readable socketed skill
gem's attribute requirement may be missed after a swap. Skill-slot reads can
be incomplete, and the check does not establish whether a gem is active or
cover support gems, granted skills or support-gem capacity. Attribute and Spirit warnings use active-set character
values only. Unsupported Spirit effects or untranslated modifiers leave the
Spirit impact unavailable. When direct attribute modifiers change, the comparison shows
estimated attributes using direct modifiers only and warns if a readable equipped item may
no longer meet its requirements. Unsupported attribute effects make affected
estimates unavailable; untranslated modifiers make all three unavailable.
Passive scaling, other interactions and some skill requirements are not evaluated,
so check the result in game. Equipped starred
items show their attribute requirements and current attributes.
The inventory toggle also warns when a readable equipped item's attribute
requirement is within 10 points of the current attribute. This is a limited
estimate, not a check of skill requirements or temporary effects.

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
Recognized elemental or physical spell-skill levels and spell-specific critical
modifiers are compared as item-mod differences. General and specific spell
levels are listed separately; check which skill tags actually apply. More spell
damage remains unevaluated rather than being added like increased damage.
Unreadable or untranslated modifiers make all resistance projections for that
swap unavailable, including for weapon comparisons.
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
With **Automatic levelling screening** enabled (the default), Endgame uses
Levelling rules while a readable character level is 1–80, including early maps. Turn the setting
off to keep strict Endgame screening. Other explicitly selected profiles
are not changed. If character level is unavailable, the selected profile
remains active and the limitation is logged.

* **Levelling:** keeps endgame signals and adds one-star campaign-gear
  combinations, such as movement speed with life or resistance on magic
  boots, life or base defence with resistances on other gear, and selected
  physical weapons and caster wands. Thresholds use the item's **required
  level** (up to 65), with item-level-aware adjustments for early movement
  speed, life and elemental resistance. Some physical-weapon, wand and local
  defence rolls are checked against their available item-level tiers.
  Armour, evasion and energy-shield combinations use the base's actual
  defence tags when available; missing or unfamiliar tags skip those
  base-specific rules. These are screening signals, not build-aware rankings.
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
patch. It also recognizes selected verified stat identifiers for pin
consumption, stun, charm modifiers, global defences, sword purification and
local physical damage when their values are readable. For example, see the
[pin-consumption modifier](https://www.poe2wiki.net/wiki/Modifier:ConquerorsGlovesPinConsumption1)
and [global-defences modifier](https://www.poe2wiki.net/wiki/Modifier:AbyssModAmuletAmanamuPrefixGlobalDefences).
Other translations still depend on ExCore and may also be incorrect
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
  A +1% maximum elemental resistance or ordinary elemental or chaos resistance
  can support an otherwise compatible offensive combination; neither earns a
  star alone. Life regeneration rate and increased life leech amount do not
  count toward stars; their usefulness is highly build-dependent.
  Different weapon types, different elements and player/minion stats are
  not assumed to be compatible. Rare jewels earn two stars for three
  compatible rolls and three for four; magic jewels get at most one.
  A 2% speed roll is accepted. These matches are not price estimates, sales
  guarantees or a complete list of useful jewel combinations. Alt-hovering an unstarred regular jewel records
  its translated modifier and stat details in the local ExCore log to help
  diagnose missing or incompatible matches.
* Time-Lost jewels use separate, limited rules: a Medium or Large radius
  upgrade plus 16–24% increased effect of small or notable passives in
  radius earns one star; both effects with the radius upgrade earn two.
  Uber requires all three modifiers. Their value depends heavily on socket
  position and allocated passives. Other Time-Lost combinations are not
  evaluated. Jewel item level does not affect these rules.
* Selected unique high rolls receive one star: Ingenuity with 28-30% on
  both ring bonuses, Ming's Heart with 38-40% extra chaos damage,
  Ghostwrithe with 36-37% chaos resistance, Atziri's Disdain with
  14-15% life as extra energy shield, [Black Sun Crest](https://poe2db.tw/us/Black_Sun_Crest)
  with 14-15% increased Strength, Dexterity or Intelligence,
  [Hand of Wisdom and Action](https://poe2db.tw/us/Hand_of_Wisdom_and_Action) with
  24-25 each to Dexterity and Intelligence, [Aegis Aurora](https://poe2db.tw/us/Aegis_Aurora)
  with 290-300% increased Armour and Energy Shield and 24-25% all elemental
  resistances, [Greentusk](https://poe2db.tw/us/Greentusk) with 14-15% attack
  speed and 19-20 Dexterity, and Prism of Belief with +3 to a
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
* The crafting hammer covers a limited set of identified items, including
  unstarred items. At low item levels, magic boots with the best available
  ordinary movement speed are marked, as are supported armour and jewellery
  with a top available ordinary elemental resistance suffix. Supported
  physical weapons with a top available local physical-damage prefix and
  wands with top available spell-skill levels can also receive a hammer.
  Matching rare items have cautious follow-up advice, even when a random
  Regal result did not add life.
  Item-level breakpoints for ordinary boot movement speed are 1/16/33/46/65/82
  for 10/15/20/25/30/35% respectively. Elemental resistance tier thresholds
  differ by element. Existing higher-level rules also cover magic boots with
  at least 30% movement, +3 skill amulets, strong resistance armour,
  strong-base two-handed physical weapons and high-skill wands.
  Early crafting panels suggest optional Augmentation or Regal steps and
  selected Lesser, regular or Greater Body essences where appropriate.
  Supported levelling weapons may also show Lesser Abrasion/Haste or
  Sorcery/Alacrity alternatives, with class-specific amounts.
  Item level is used as a conservative suggestion gate, **not** a claim
  that it is the game's minimum for that essence. Applying a modifier can
  raise the item's required level: check eligibility, level requirements,
  your build and currency cost first.
  Eligible higher-level armour and jewellery without recognized life may suggest Greater
  Essence of the Body. Eligible magic physical weapons without recognized flat
  physical damage or attack speed can show Greater Essence of Abrasion or
  Haste as alternatives. Eligible wands can show Greater Essence of Sorcery
  for more spell damage or Alacrity for cast speed when the corresponding
  modifier is not recognized. Weapon base and spell type matter.
  Choosing an essence can prevent a later Perfect Essence while a crafted
  modifier remains; check the item's crafted modifiers and the current game rules.
  For supported rare follow-ups, the panel describes a possible random Exalted
  Orb while ordinary affix space appears open, or warns when the item appears
  full. Recheck after each step; active Omens, blocked modifier groups and
  special item states can change eligibility or the result. The plugin
  does not know the item's crafting history.
* For a strong-base rare supported two-handed weapon with physical percentage and flat
  physical rolls but no recognized attack-skill levels, the panel describes
  Perfect Essence of Battle, suffix-restricted removal, Abyss bones and
  homogenising Exaltation. **Perfect Essences remove a modifier**; the omen
  can still remove a valuable suffix. Desecration can remove a modifier from
  a full item. No outcome or profit is guaranteed.
* Crafting suggestions require a readable, uncorrupted, unmirrored item and
  readable, translated explicit affixes with plausible metadata. They do not identify all
  modifier groups, hidden modifiers, special states, existing desecrated
  modifiers, prices, or whether the exact currency is usable. Base-specific
  defensive screening uses supported actual base tags, not a complete
  simulation of every base's affix pool. Verify all of
  these in game and price-check the base, currency and alternatives first.
  The hammer is not a comprehensive crafting scanner. Its currency descriptions
  follow PoE2DB's 1.0 pages for
  [Lesser Body](https://poe2db.tw/us/Lesser_Essence_of_the_Body),
  [Body](https://poe2db.tw/us/Essence_of_the_Body),
  [Greater Body](https://poe2db.tw/us/Greater_Essence_of_the_Body),
  [Lesser Abrasion](https://poe2db.tw/us/Lesser_Essence_of_Abrasion),
  [Lesser Haste](https://poe2db.tw/us/Lesser_Essence_of_Haste),
  [Lesser Sorcery](https://poe2db.tw/us/Lesser_Essence_of_Sorcery),
  [Lesser Alacrity](https://poe2db.tw/us/Lesser_Essence_of_Alacrity),
  [Haste](https://poe2db.tw/us/Greater_Essence_of_Haste),
  [Abrasion](https://poe2db.tw/us/Greater_Essence_of_Abrasion),
  [Sorcery](https://poe2db.tw/us/Greater_Essence_of_Sorcery),
  [Alacrity](https://poe2db.tw/us/Greater_Essence_of_Alacrity),
  [Battle](https://poe2db.tw/us/Perfect_Essence_of_Battle),
  [Dextral Crystallisation](https://poe2db.tw/us/Omen_of_Dextral_Crystallisation)
  and [Homogenising Exaltation](https://poe2db.tw/us/Omen_of_Homogenising_Exaltation),
  the [physical weapon crafting guide](https://poexile.com/crafting/items/two-hand-physical/)
  and [wand crafting guide](https://poexile.com/crafting/items/wands/),
  plus the [desecration guide](https://poe2crafting.com/guides/poe2-desecration-abyssal-bones);
  check current in-game descriptions before spending.
* Flagged uncorrupted, unmirrored non-jewel gear also shows how many explicit
  prefix and suffix records were recognized and how many spaces may remain
  under ordinary limits. Crafting panels show the same overview.
  Missing or impossible metadata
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
[movement speed](https://poe2database.com/mods/movement-velocity),
[life](https://poe2database.com/mods/increased-life),
[fire](https://poe2database.com/mods/fire-resistance),
[cold](https://poe2database.com/mods/cold-resistance) and
[lightning](https://poe2database.com/mods/lightning-resistance) tier tables
inform the early-game thresholds. Base-sensitive defence examples include
[pure energy shield](https://poe2database.com/mods/local-energy-shield-percent),
[armour and evasion](https://poe2database.com/mods/local-armour-and-evasion),
[armour applying to elemental damage](https://poe2database.com/mods/armour-applies-to-elemental-damage)
and [evasion applying to deflection](https://poe2database.com/mods/evasion-applies-to-deflection).
The [physical weapon](https://poe2database.com/mods/local-physical-damage-percent),
[wand spell skill](https://poe2database.com/mods/global-increase-spell-skill-gem-level-weapon-prefix)
and [elemental spell skill](https://poe2database.com/mods/global-increase-fire-spell-skill-gem-level-weapon-prefix)
tables inform the supported levelling weapon paths.
The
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
list the three elemental +1% jewel suffixes. The
[Ruby modifier pool](https://poe2db.tw/us/Ruby) lists the supported leech,
regeneration and ordinary resistance ranges.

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

Known fallback translations for effects observed in live item data are limited
to verified values, including [life loss on kill](https://www.poe2wiki.net/wiki/Modifier:UniqueMaximumLifeOnKillPercent2),
[mana loss on kill](https://www.poe2wiki.net/wiki/Modifier:UniqueMaximumManaOnKillPercent1),
[Greentusk's parry effect](https://www.poe2wiki.net/wiki/Modifier:GreentuskUnique),
the [statless buckler parry display](https://www.poe2wiki.net/wiki/Modifier:BucklerImplicitDisplayParry1),
and an observed 27% [flask charge gain](https://poe2db.tw/us/Birthright_Buckle) modifier.
An observed 10% [Skill Speed](https://poe2db.tw/us/Whisper_of_the_Brotherhood)
modifier is also translated.
Unexpected values remain unavailable rather than being guessed.
The [extra fire damage](https://www.poe2wiki.net/wiki/Modifier:UniqueAttackGainAsFire1),
[Molten Gold](https://www.poe2wiki.net/wiki/Modifier:UniqueGoldBuffOnStun1), and
[Jagged Ground](https://www.poe2wiki.net/wiki/Modifier:MaceImplicitSlamJaggedGroundChance1)
fallbacks similarly preserve the verified effects without estimating their damage.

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

NotTrash does not currently simulate your build, comprehensively assess passive
interactions, rank upgrades, or provide a comprehensive crafting planner. Its limited item
comparisons and skill-bar hints are not a replacement for a build calculator.

## Development

With .NET 10, build against an ExCore2 installation:

```powershell
dotnet build NotTrash.csproj -p:exileCore2Package="C:\path\to\ExileCore2"
dotnet run --project Tests\AffixStars.Tests.csproj
```
