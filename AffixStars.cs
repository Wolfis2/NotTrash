using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using ExileCore2;
using ExileCore2.PoEMemory;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.Elements.InventoryElements;
using ExileCore2.PoEMemory.MemoryObjects;
using ExileCore2.Shared.Enums;
using Hexa.NET.ImGui;
using RectangleF = ExileCore2.Shared.RectangleF;

namespace AffixStars;

public sealed class AffixStars : BaseSettingsPlugin<AffixStarsSettings>
{
    private readonly record struct Mark(Element Item, Element Panel, bool CheckItemVisibility, int Count, int ItemLevel,
        IReadOnlyList<AffixRules.InsightLine> Reasons, string Title, int ComparisonStart = -1,
        AffixRules.CraftingAdvice Crafting = null);
    private static readonly Dictionary<InventoryNameE, InventoryIndex> EquippedSlots = new()
    {
        [InventoryNameE.Weapon1] = InventoryIndex.LWeapon,
        [InventoryNameE.Offhand1] = InventoryIndex.RWeapon,
        [InventoryNameE.Weapon2] = InventoryIndex.LWeaponSwap,
        [InventoryNameE.Offhand2] = InventoryIndex.RWeaponSwap,
        [InventoryNameE.Helm1] = InventoryIndex.Helm,
        [InventoryNameE.Amulet1] = InventoryIndex.Amulet,
        [InventoryNameE.BodyArmour1] = InventoryIndex.Chest,
        [InventoryNameE.Ring1] = InventoryIndex.LRing,
        [InventoryNameE.Ring2] = InventoryIndex.RRing,
        [InventoryNameE.Gloves1] = InventoryIndex.Gloves,
        [InventoryNameE.Belt1] = InventoryIndex.Belt,
        [InventoryNameE.Boots1] = InventoryIndex.Boots
    };
    private static readonly (InventoryNameE Slot, string Label)[] GearHintSlots =
    [
        (InventoryNameE.Helm1, "helmet"), (InventoryNameE.BodyArmour1, "body armour"),
        (InventoryNameE.Gloves1, "gloves"), (InventoryNameE.Boots1, "boots"),
        (InventoryNameE.Amulet1, "amulet"), (InventoryNameE.Ring1, "left ring"),
        (InventoryNameE.Ring2, "right ring"), (InventoryNameE.Belt1, "belt")
    ];
    private readonly Stopwatch _scanClock = new();
    private readonly Stopwatch _resistanceClock = new();
    private readonly Stopwatch _gearHintClock = new();
    private readonly Stopwatch _passiveClock = new();
    private IReadOnlyList<string> _emptyGearHints = [];
    private readonly HashSet<string> _reportedMods = [];
    private List<Mark> _marks = [];
    private IReadOnlyList<string> _resistanceHints = ["Resistances unavailable; check your character sheet."];
    private Dictionary<InventoryNameE, IReadOnlyList<AffixRules.Modifier>> _wornMods = [];
    private HashSet<InventoryNameE> _emptySlots = [];
    private Dictionary<InventorySlotE, AffixRules.WeaponHand> _wornHands = [];
    private Dictionary<InventoryNameE, bool> _ringReflection = [];
    private bool? _wornIngenuity;
    private List<AffixRules.GearRequirement> _wornRequirements = [];
    private List<AffixRules.GearRequirement> _skillRequirements = [];
    private AffixRules.Attributes? _characterAttributes;
    private AffixRules.SkillBarKinds? _skillBarKinds;
    private IReadOnlyList<string> _skillBarNames;
    private IReadOnlyList<AffixRules.SkillBarEntry> _skillBarEntries;
    private bool _skillBarRead;
    private bool? _giantsBlood;
    private long _passivePlayerAddress;
    private int? _characterLevel;
    private IReadOnlyList<AffixRules.ResistanceReading> _swapResistances;
    private int? _unreservedSpirit;
    private bool _spiritRead;
    private int? _activeWeaponSet;
    private DateTime _lastError;
    private bool _toggleMouseDown;
    private bool _comparisonAlt;
    private Vector2 _altAnchor;
    private Element _heldTooltip;
    private int _weaponSetScroll;
    private bool _altCycleTarget;
    private Element _altCycleItem;
    private MouseWheelListener _wheelListener;
    private bool _wheelFailed;
    private int _wheelRemainder;

    public override void OnClose() => StopWheelListener();
    public override void OnUnload() => StopWheelListener();
    public override void OnPluginDestroyForHotReload() => StopWheelListener();

    public override void Dispose()
    {
        StopWheelListener();
        base.Dispose();
    }

    private void StopWheelListener()
    {
        if (_wheelListener == null) return;
        _wheelListener.Dispose();
        if (_wheelListener.Error is { } error && _reportedMods.Add("<wheel listener error>"))
            LogError($"NotTrash: mouse wheel listener: {error}");
        _wheelListener = null;
        _wheelRemainder = 0;
    }

    private void UpdateWheelListener(bool active)
    {
        if (!active)
        {
            StopWheelListener();
            return;
        }
        if (_wheelFailed) return;
        if (_wheelListener != null && !_wheelListener.IsRunning)
        {
            bool failed = _wheelListener.Error != null;
            StopWheelListener();
            if (failed)
            {
                _wheelFailed = true;
                _scanClock.Reset();
                return;
            }
        }
        if (_wheelListener == null)
        {
            _wheelListener = new MouseWheelListener();
            if (!_wheelListener.Start())
            {
                StopWheelListener();
                _wheelFailed = true;
                _scanClock.Reset();
                return;
            }
        }
        _wheelListener.Refresh();
        int steps = AffixRules.WeaponWheelSteps(ref _wheelRemainder, _wheelListener.TakeDelta());
        if (steps == 0) return;
        _weaponSetScroll -= steps;
        _scanClock.Reset();
    }

    public override bool Initialise()
    {
        Name = "NotTrash";
        CanUseMultiThreading = false;
        return true;
    }

    public override void Render()
    {
        if (!Settings.Enable || !GameController.InGame || GameController.IsLoading)
        {
            StopWheelListener();
            _marks.Clear();
            _scanClock.Reset();
            _resistanceClock.Reset();
            _gearHintClock.Reset();
            _comparisonAlt = false;
            _heldTooltip = null;
            return;
        }

        try
        {
            var ui = GameController.IngameState.IngameUi;
            var inventory = ui.InventoryPanel;
            var stash = ui.StashElement;
            var guild = ui.GuildStashElement;
            if (!IsOpen(inventory) && !IsOpen(stash) && !IsOpen(guild))
            {
                StopWheelListener();
                _marks.Clear();
                _scanClock.Reset();
                _resistanceClock.Reset();
                _gearHintClock.Reset();
                _comparisonAlt = false;
                _heldTooltip = null;
                return;
            }

            if (IsOpen(inventory) && inventory[2] is { Address: not 0 } grid)
                DrawToggle(grid.GetClientRect());
            if (!Settings.ShowStars)
            {
                StopWheelListener();
                return;
            }

            bool altCompare = Settings.ShowHints && Settings.AltCompare && Input.IsKeyDown(System.Windows.Forms.Keys.Menu);
            if (altCompare != _comparisonAlt)
            {
                _comparisonAlt = altCompare;
                _heldTooltip = null;
                if (altCompare)
                {
                    _altAnchor = Input.MousePosition;
                    _weaponSetScroll = 0;
                    _altCycleTarget = false;
                    _altCycleItem = null;
                    _wheelFailed = false;
                    if (_reportedMods.Add("<alt comparison>"))
                        LogMessage("NotTrash: Alt-hover comparison activated.");
                }
                _scanClock.Reset();
            }
            int? activeWeaponSet = GameController.Player?.GetComponent<Stats>()?.ActiveWeaponSetIndex;
            if (_activeWeaponSet != activeWeaponSet)
            {
                _activeWeaponSet = activeWeaponSet;
                _scanClock.Reset();
            }
            if (!_scanClock.IsRunning || _scanClock.ElapsedMilliseconds >= 400)
            {
                _scanClock.Restart();
                var marks = new List<Mark>();
                _altCycleTarget = false;
                _altCycleItem = null;
                if (Settings.ShowHints) ReadWornState(activeWeaponSet);
                else
                {
                    _wornMods.Clear();
                    _emptySlots.Clear();
                    _wornRequirements.Clear();
                    _skillRequirements.Clear();
                    _characterAttributes = null;
                    _skillBarKinds = null;
                    _skillBarNames = null;
                    _skillBarEntries = null;
                    _skillBarRead = false;
                    _characterLevel = null;
                    if (Settings.AutoLevelling && GameController.Player?.TryGetComponent<Player>(out var player) == true &&
                        player.Level is > 0 and <= 100)
                        _characterLevel = player.Level;
                    if (Settings.AutoLevelling && !_characterLevel.HasValue && _reportedMods.Add("<character level>"))
                        LogMessage("NotTrash: character level unavailable; automatic levelling screening is not active.");
                }
                if (IsOpen(inventory))
                {
                    AddItems(marks, inventory[InventoryIndex.PlayerInventory]?.VisibleInventoryItems, inventory);
                    AddEquippedItems(marks, ui, activeWeaponSet);
                }
                if (Settings.ShowStash)
                {
                    if (IsOpen(stash))
                    {
                        var visibleItems = stash.VisibleStash?.VisibleInventoryItems?.ToArray();
                        int before = marks.Count;
                        AddItems(marks, visibleItems, stash);
                        if (visibleItems is { Length: > 0 } && _reportedMods.Add("<stash scan summary>"))
                        {
                            var stashMarks = marks.Skip(before).ToArray();
                            LogMessage($"NotTrash: stash scan saw {visibleItems.Length} visible items; " +
                                $"{stashMarks.Count(mark => mark.Count > 0)} starred and " +
                                $"{stashMarks.Count(mark => mark.Crafting?.Opportunity == true)} crafting opportunities.");
                        }
                    }
                    if (IsOpen(guild)) AddItems(marks, guild.VisibleStash?.VisibleInventoryItems, guild);
                }
                _marks = marks;
            }

            UpdateWheelListener(altCompare && _altCycleTarget && _altCycleItem is { Address: not 0 } &&
                _altCycleItem.GetClientRect().Contains(Input.MousePosition) &&
                GameController.Window.IsForeground() && !ImGui.GetIO().WantCaptureMouse);
            RectangleF? tooltipRect = VisibleTooltipRect(altCompare);
            foreach (var mark in _marks)
            {
                if (!IsOpen(mark.Panel) || mark.Item is not { Address: not 0 } ||
                    (mark.CheckItemVisibility && !IsOpen(mark.Item))) continue;
                var rect = mark.Item.GetClientRect();
                if (rect.Width < 8 || rect.Height < 8) continue;
                if (Settings.ShowItemFrames && (mark.Count > 0 || mark.Crafting?.Opportunity == true))
                    DrawItemFrame(rect, mark.Count, tooltipRect);
                var starsRect = mark.Count > 0
                    ? DrawStars(rect, mark.Count, mark.ItemLevel, tooltipRect, mark.Crafting?.Opportunity == true) : null;
                var craftRect = mark.Crafting?.Opportunity == true ? DrawCraftBadge(rect, tooltipRect) : null;
                bool hovered = (starsRect is { } badge && badge.Contains(Input.MousePosition)) ||
                               (altCompare && rect.Contains(_altAnchor));
                bool craftHovered = craftRect is { } craftBadge && craftBadge.Contains(Input.MousePosition);
                if ((hovered || craftHovered) && GameController.Window.IsForeground() && !ImGui.GetIO().WantCaptureMouse)
                {
                    bool comparing = altCompare && rect.Contains(_altAnchor) && mark.ComparisonStart >= 0;
                    if (craftHovered && !comparing)
                    {
                        DrawReasons(rect, tooltipRect, mark.Crafting.Lines, "Crafting opportunity", Settings.PanelScale);
                        continue;
                    }
                    var reasons = comparing ? mark.Reasons.Skip(mark.ComparisonStart).ToArray()
                        : Settings.AltCompare && mark.ComparisonStart >= 0
                            ? mark.Reasons.Take(mark.ComparisonStart).ToArray() : mark.Reasons;
                    DrawReasons(rect, tooltipRect, reasons, comparing ? "Compare with equipped" : mark.Title, Settings.PanelScale);
                }
            }
        }
        catch (Exception ex)
        {
            StopWheelListener();
            _marks.Clear();
            if (DateTime.UtcNow - _lastError > TimeSpan.FromSeconds(30))
            {
                _lastError = DateTime.UtcNow;
                LogError($"NotTrash: unable to read or draw items: {ex}");
            }
        }
    }

    private static bool IsOpen(Element element) => element is { Address: not 0, IsVisible: true };

    private RectangleF? VisibleTooltipRect(bool altHeld)
    {
        var hover = GameController.IngameState.UIHover;
        if (hover is not { Address: not 0 }) hover = GameController.IngameState.UIHoverElement;
        var tooltip = altHeld && IsOpen(_heldTooltip) ? _heldTooltip : hover?.Tooltip;
        _heldTooltip = altHeld && IsOpen(tooltip) ? tooltip : null;
        return IsOpen(tooltip) ? tooltip.GetClientRect() : null;
    }

    private void ReadWornState(int? activeWeaponSet)
    {
        _wornMods = [];
        _emptySlots = [];
        _wornHands = [];
        _ringReflection = [];
        _wornIngenuity = null;
        _wornRequirements = [];
        _skillRequirements = [];
        _characterAttributes = null;
        _skillBarKinds = null;
        _skillBarNames = null;
        _skillBarEntries = null;
        _skillBarRead = false;
        _characterLevel = null;
        _swapResistances = null;
        _unreservedSpirit = null;
        _spiritRead = false;
        try
        {
            if (GameController.Player is { } entity && entity.TryGetComponent<Player>(out var player))
            {
                if (player.Level is > 0 and <= 100) _characterLevel = player.Level;
                if (player.Strength is > 0 and < 10000 && player.Dexterity is > 0 and < 10000 &&
                    player.Intelligence is > 0 and < 10000)
                    _characterAttributes = new(player.Strength, player.Dexterity, player.Intelligence);
            }
            if (!_characterAttributes.HasValue && _reportedMods.Add("<character attributes>"))
                LogMessage("NotTrash: character attributes unavailable; attribute requirement estimates are skipped.");
            if (!_characterLevel.HasValue && _reportedMods.Add("<character level>"))
                LogMessage("NotTrash: character level unavailable; item level requirement checks are skipped.");
        }
        catch (Exception ex)
        {
            if (_reportedMods.Add("<character attributes>"))
                LogError($"NotTrash: unable to read character attributes; requirement estimates are skipped: {ex.Message}");
        }
        foreach (var holder in GameController.IngameState.ServerData?.PlayerInventories ?? [])
        {
            if (holder == null) continue;
            var holderSlot = WeaponHolderSlot(holder.TypeId);
            if (holder.Inventory is not { Address: not 0 } worn)
            {
                if (holderSlot is { } unreadableSlot) _wornHands.TryAdd(unreadableSlot, new(null, null));
                continue;
            }
            if (worn.InventSlot == InventorySlotE.SkillSlots1 &&
                holder.TypeId is not (InventoryNameE.MainInventory1 or InventoryNameE.Cursor1) &&
                worn.ItemCount is > 0 and < 100)
            {
                var skillItems = worn.Items?.ToArray();
                if (skillItems != null && skillItems.Length == worn.ItemCount)
                {
                    int readable = 0, skills = 0;
                    foreach (var skillItem in skillItems)
                    {
                        if (skillItem is not { Address: not 0 } || !AffixRules.IsSocketedSkillGemPath(skillItem.Path)) continue;
                        skills++;
                        if (!skillItem.TryGetComponent<SkillGem>(out _) || !TryReadRequirements(skillItem, out var gemRequired) ||
                            gemRequired is { Strength: 0, Dexterity: 0, Intelligence: 0 }) continue;
                        _skillRequirements.Add(new("<socketed skill>", "a socketed skill gem", gemRequired));
                        readable++;
                    }
                    if (_reportedMods.Add("<socketed skill requirements>"))
                        LogMessage($"NotTrash: skill slots have {skillItems.Length} items, {skills} potential skill gems, and {readable} readable requirements; active state and support gems are not checked.");
                }
                else if (_reportedMods.Add("<socketed skill inventory>"))
                    LogMessage("NotTrash: socketed skill inventory is incomplete; skill requirement checks are skipped.");
            }
            InventorySlotE? weaponSlot = holderSlot ??
                (WeaponSetNumber(worn.InventSlot) >= 0 ? worn.InventSlot : null);
            if (weaponSlot is { } slot &&
                (holderSlot.HasValue || (!EquippedSlots.ContainsKey(holder.TypeId) && !_wornHands.ContainsKey(slot))))
            {
                if (holderSlot.HasValue && worn.InventSlot != slot &&
                    _reportedMods.Add($"<weapon slot mismatch {slot}>"))
                    LogMessage($"NotTrash: {holder.TypeId} reports inventory slot {worn.InventSlot}; using the holder identity.");
                if (worn.ItemCount == 0)
                    _wornHands[slot] = new(null, []);
                else if (worn.ItemCount == 1 && worn.Items?.FirstOrDefault() is { Address: not 0 } handItem)
                {
                    string handClass = GameController.Files.BaseItemTypes.Translate(handItem.Path)?.ClassName;
                    var handMods = !string.IsNullOrEmpty(handClass) &&
                        handItem.TryGetComponent<Mods>(out var handComponent) && handComponent.Identified
                        ? ReadSwapMods(handComponent, IsWeapon(handClass)) : null;
                    _wornHands[slot] = new(handClass, handMods);
                    if (WeaponSetNumber(slot) == 2 && activeWeaponSet == 2 &&
                        TryReadRequirements(handItem, out var thirdRequired))
                        _wornRequirements.Add(new(slot.ToString(), slot.ToString(), thirdRequired));
                }
                else _wornHands[slot] = new(null, null);
            }
            if (!EquippedSlots.ContainsKey(holder.TypeId)) continue;
            bool ringSlot = holder.TypeId is InventoryNameE.Ring1 or InventoryNameE.Ring2;
            if (ringSlot && worn.ItemCount == 0) _ringReflection[holder.TypeId] = false;
            if (holder.TypeId == InventoryNameE.Belt1 && worn.ItemCount == 0) _wornIngenuity = false;
            if (worn.ItemCount == 0 && !holderSlot.HasValue)
            {
                _wornMods[holder.TypeId] = [];
                _emptySlots.Add(holder.TypeId);
            }
            if (worn.ItemCount != 1 || worn.Items?.FirstOrDefault() is not { Address: not 0 } item) continue;
            int? weaponSet = holder.TypeId switch
            {
                InventoryNameE.Weapon1 or InventoryNameE.Offhand1 => 0,
                InventoryNameE.Weapon2 or InventoryNameE.Offhand2 => 1,
                _ => null
            };
            if (weaponSet.HasValue && weaponSet != activeWeaponSet) continue;
            if (TryReadRequirements(item, out var required))
                _wornRequirements.Add(new(holder.TypeId.ToString(), EquippedSlots[holder.TypeId].ToString(), required));
            if (weaponSet.HasValue || !item.TryGetComponent<Mods>(out var mods) || !mods.Identified) continue;
            if (ringSlot)
            {
                if (mods.ItemRarity == ItemRarity.Unique && string.IsNullOrWhiteSpace(mods.UniqueName)) continue;
                _ringReflection[holder.TypeId] = IsKalandrasTouch(mods);
            }
            if (holder.TypeId == InventoryNameE.Belt1)
            {
                if (mods.ItemRarity == ItemRarity.Unique && string.IsNullOrWhiteSpace(mods.UniqueName)) continue;
                _wornIngenuity = IsNamedUnique(mods, "Ingenuity");
            }
            var lines = ReadSwapMods(mods);
            if (lines != null) _wornMods[holder.TypeId] = lines;
        }
    }

    private AffixRules.SkillBarKinds? ReadSkillBarKinds()
    {
        if (_skillBarRead) return _skillBarKinds;
        _skillBarRead = true;
        try
        {
            if (GameController.Player?.TryGetComponent<Actor>(out var actor) != true || actor.ActorSkills is not { Count: > 0 } skills)
            {
                if (_reportedMods.Add("<skill bar>"))
                    LogMessage("NotTrash: skill bar data unavailable; skill-specific build hints are skipped.");
                return null;
            }
            var bar = skills.Where(skill => skill is { Address: not 0, IsOnSkillBar: true } &&
                                            !string.IsNullOrWhiteSpace(skill.Name)).ToArray();
            if (bar.Length == 0) return null;
            _skillBarNames = bar.Select(skill => skill.Name).ToArray();
            _skillBarEntries = bar.Select(skill => new AffixRules.SkillBarEntry(skill.Name, skill.IsSpell, skill.IsAttack)).ToArray();
            _skillBarKinds = new(bar.Any(skill => skill.IsSpell), bar.Any(skill => skill.IsAttack));
            if (_reportedMods.Add("<skill bar coverage>"))
                LogMessage($"NotTrash: read {bar.Length} skill-bar entries; spell: {_skillBarKinds.Value.Spell}, attack: {_skillBarKinds.Value.Attack}. Hints are category-only.");
            return _skillBarKinds;
        }
        catch (Exception ex)
        {
            if (_reportedMods.Add("<skill bar>"))
                LogError($"NotTrash: skill bar data unavailable; skill-specific build hints are skipped: {ex.Message}");
            return null;
        }
    }

    private bool TryReadRequirements(Entity item, out AffixRules.Attributes required)
    {
        required = default;
        try
        {
            if (!item.TryGetComponent<AttributeRequirements>(out var component)) return false;
            int str = component.strength, dex = component.dexterity, intel = component.intelligence;
            if (str is < 0 or >= 10000 || dex is < 0 or >= 10000 || intel is < 0 or >= 10000)
            {
                if (_reportedMods.Add("<item requirements>"))
                    LogMessage("NotTrash: item attribute requirements are invalid; requirement estimates are skipped for that item.");
                return false;
            }
            required = new(str, dex, intel);
            return true;
        }
        catch (Exception ex)
        {
            if (_reportedMods.Add("<item requirements>"))
                LogError($"NotTrash: unable to read item requirements; requirement estimates are skipped: {ex.Message}");
            return false;
        }
    }

    private bool? ReadGiantsBlood()
    {
        var player = GameController.Player;
        if (player is not { Address: not 0 }) return null;
        if (_passivePlayerAddress != player.Address)
        {
            _passivePlayerAddress = player.Address;
            _passiveClock.Reset();
            _giantsBlood = null;
        }
        if (_passiveClock.IsRunning && _passiveClock.ElapsedMilliseconds < 3000) return _giantsBlood;
        _passiveClock.Restart();
        _giantsBlood = null;
        try
        {
            var ids = GameController.IngameState.ServerData?.PassiveSkillIds;
            if (ids == null || ids.Count == 0)
            {
                if (_reportedMods.Add("<passive tree>"))
                    LogMessage("NotTrash: passive tree unavailable; keystone context is skipped.");
                return null;
            }
            foreach (var id in ids)
            {
                var passive = GameController.Files.PassiveSkills.GetPassiveSkillByPassiveId(id);
                if (passive?.IsKeystone == true &&
                    string.Equals(passive.Name?.Replace('\u2019', '\''), "Giant's Blood", StringComparison.OrdinalIgnoreCase))
                {
                    _giantsBlood = true;
                    break;
                }
            }
            return _giantsBlood;
        }
        catch (Exception ex)
        {
            if (_reportedMods.Add("<passive tree>"))
                LogError($"NotTrash: unable to read passive tree; keystone context is skipped: {ex.Message}");
            return null;
        }
    }

    private List<AffixRules.Modifier> ReadSwapMods(Mods mods, bool weaponLocal = false)
    {
        var result = new List<AffixRules.Modifier>();
        ItemMod[] itemMods;
        try
        {
            itemMods = (mods.ExplicitMods ?? []).Concat(mods.ImplicitMods ?? [])
                .Concat(mods.EnchantedMods ?? []).Concat(mods.CorruptionImplicitMods ?? [])
                .Where(mod => mod != null).DistinctBy(mod => mod.Address).ToArray();
        }
        catch (Exception ex)
        {
            if (_reportedMods.Add("<swap modifier lists>"))
                LogError($"NotTrash: swap comparison skipped; could not read modifier lists: {ex.Message}");
            return null;
        }
        foreach (var mod in itemMods)
        {
            try
            {
                if (ReadModTranslation(mod) is not { } text || string.IsNullOrWhiteSpace(text))
                {
                    if (_reportedMods.Add(mod.RawName ?? "<unknown swap mod>"))
                        LogMessage($"NotTrash: swap comparison skipped; modifier translation unavailable: {mod.RawName ?? "<unknown>"}");
                    return null;
                }
                if (text.Contains("<unknown", StringComparison.OrdinalIgnoreCase) &&
                    _reportedMods.Add($"<untranslated swap mod {mod.RawName}>"))
                {
                    var statRecords = mod.ModRecord?.StatNames;
                    var values = mod.Values;
                    var statNames = statRecords?.Select(stat => stat?.Key ?? "<missing>") ?? [];
                    LogMessage($"NotTrash: untranslated swap modifier {mod.RawName ?? "<unknown>"}; " +
                        $"stats: {string.Join(", ", statNames)}; values: {string.Join(", ", values ?? [])}; " +
                        $"stat records: {(statRecords == null ? "unavailable" : statRecords.Count(stat => stat != null).ToString())}; " +
                        $"value count: {(values == null ? "unavailable" : values.Count.ToString())}.");
                }
                result.Add(new AffixRules.Modifier(text, 0, weaponLocal));
            }
            catch (Exception ex)
            {
                if (_reportedMods.Add(mod.RawName ?? "<unknown swap mod>"))
                    LogError($"NotTrash: swap comparison skipped; could not read modifier {mod.RawName ?? "<unknown>"}: {ex.Message}");
                return null;
            }
        }
        return result;
    }

    private static string ReadModTranslation(ItemMod mod)
    {
        var stats = mod.ModRecord?.StatNames;
        if (mod.RawName == "BucklerImplicitDisplayParry1" &&
            AffixRules.TryTranslateStatlessMod(mod.RawName, stats?.Count(stat => stat != null),
                mod.Values?.Count, out var displayText))
            return displayText;
        if (stats is { Length: > 0 } && stats[0] != null && stats.Skip(1).All(stat => stat == null) &&
            AffixRules.TryTranslateKnownStat(stats[0].Key, mod.Values, out var text))
            return text;
        return mod.Translation;
    }

    private static (InventoryNameE Slot, string Label)[] ComparisonSlots(string itemClass) => itemClass switch
    {
        "Helmet" => [(InventoryNameE.Helm1, "Helmet")],
        "Amulet" => [(InventoryNameE.Amulet1, "Amulet")],
        "Body Armour" => [(InventoryNameE.BodyArmour1, "Body armour")],
        "Ring" => [(InventoryNameE.Ring1, "Left ring"), (InventoryNameE.Ring2, "Right ring")],
        "Gloves" => [(InventoryNameE.Gloves1, "Gloves")],
        "Belt" => [(InventoryNameE.Belt1, "Belt")],
        "Boots" => [(InventoryNameE.Boots1, "Boots")],
        _ => []
    };

    private static bool IsNamedUnique(Mods mods, string name) =>
        mods.ItemRarity == ItemRarity.Unique &&
        string.Equals(mods.UniqueName?.Replace('\u2019', '\''), name, StringComparison.OrdinalIgnoreCase);

    private static bool IsKalandrasTouch(Mods mods) => IsNamedUnique(mods, "Kalandra's Touch");

    private static bool IsWeapon(string itemClass) =>
        AffixRules.IsWeaponClass(itemClass);

    private static int WeaponSetNumber(InventorySlotE slot) => slot switch
    {
        InventorySlotE.Weapon1 or InventorySlotE.Offhand1 => 0,
        InventorySlotE.Weapon2 or InventorySlotE.Offhand2 => 1,
        InventorySlotE.Weapon3 or InventorySlotE.Offhand3 => 2,
        _ => -1
    };

    private static InventorySlotE? WeaponHolderSlot(InventoryNameE holder) => holder switch
    {
        InventoryNameE.Weapon1 => InventorySlotE.Weapon1,
        InventoryNameE.Offhand1 => InventorySlotE.Offhand1,
        InventoryNameE.Weapon2 => InventorySlotE.Weapon2,
        InventoryNameE.Offhand2 => InventorySlotE.Offhand2,
        _ => null
    };

    private int[] AvailableWeaponSets() =>
        AffixRules.AvailableWeaponSets(_wornHands.Keys.Select(WeaponSetNumber), _activeWeaponSet);

    private static (InventorySlotE Main, InventorySlotE Offhand) WeaponSetSlots(int set) => set switch
    {
        0 => (InventorySlotE.Weapon1, InventorySlotE.Offhand1),
        1 => (InventorySlotE.Weapon2, InventorySlotE.Offhand2),
        2 => (InventorySlotE.Weapon3, InventorySlotE.Offhand3),
        _ => throw new ArgumentOutOfRangeException(nameof(set))
    };

    private void ReadUnreservedSpirit()
    {
        if (_spiritRead) return;
        _spiritRead = true;
        try
        {
            if (GameController.Player?.Stats?.TryGetValue(GameStat.SpiritUnreserved, out int spirit) == true &&
                spirit is >= 0 and < 10000)
                _unreservedSpirit = spirit;
        }
        catch (Exception ex)
        {
            if (_reportedMods.Add("<unreserved spirit>"))
                LogError($"NotTrash: unable to read unreserved Spirit; check reserved skills manually: {ex.Message}");
        }
    }

    private bool AddJewelComparison(List<AffixRules.InsightLine> reasons, Mods candidate, Element icon)
    {
        var holders = GameController.IngameState.ServerData?.PlayerInventories?
            .Where(holder => holder?.TypeId == InventoryNameE.PassiveJewels1).ToArray();
        if (holders is not { Length: 1 } || holders[0].Inventory is not { Address: not 0 } inventory ||
            inventory.ItemCount is < 0 or >= 100)
        {
            if (_reportedMods.Add("<passive jewel inventory>"))
                LogMessage($"NotTrash: passive jewel inventory unavailable; matching holders: {holders?.Length.ToString() ?? "unavailable"}.");
            return false;
        }
        if (inventory.ItemCount == 0)
        {
            reasons.Add(new("No socketed passive jewels were found.", AffixRules.InsightTone.Note));
            return true;
        }
        var items = inventory.InventorySlotItems?
            .Where(slot => slot?.Item is { Address: not 0 }).ToArray();
        if (items == null || items.Length != inventory.ItemCount ||
            items.Any(slot => slot.PosX < 0) ||
            items.Select(slot => slot.PosX).Distinct().Count() != items.Length)
        {
            if (_reportedMods.Add("<passive jewel slots>"))
                LogMessage($"NotTrash: passive jewel slots are incomplete or ambiguous; inventory count: {inventory.ItemCount}, readable items: {items?.Length.ToString() ?? "unavailable"}.");
            return false;
        }
        var candidateMods = ReadSwapMods(candidate);
        if (candidateMods == null) return false;
        var jewels = new List<(int TreeIndex, string BaseName, Mods Mods)>();
        int excluded = 0;
        foreach (var slot in items)
        {
            var item = slot.Item;
            var baseType = GameController.Files.BaseItemTypes.Translate(item.Path);
            if (baseType?.ClassName != "Jewel" || !AffixRules.IsRegularJewelBase(baseType.BaseName))
            {
                excluded++;
                continue;
            }
            if (!item.TryGetComponent<Mods>(out var mods) || !mods.Identified ||
                mods.ItemRarity is not (ItemRarity.Magic or ItemRarity.Rare))
            {
                excluded++;
                continue;
            }
            jewels.Add((slot.PosX, baseType.BaseName, mods));
        }
        if (jewels.Count == 0)
        {
            reasons.Add(new("No readable regular passive jewels are available for comparison.", AffixRules.InsightTone.Warning));
            return true;
        }
        jewels.Sort((a, b) => a.TreeIndex.CompareTo(b.TreeIndex));
        if (jewels.Count > 1)
        {
            _altCycleTarget = true;
            _altCycleItem = icon;
        }
        int index = AffixRules.SelectJewelIndex(jewels.Count, _weaponSetScroll);
        var selected = jewels[index];
        reasons.Add(new($"Passive jewels: {index + 1} of {jewels.Count}", AffixRules.InsightTone.Heading));
        if (jewels.Count > 1)
            reasons.Add(new(_wheelFailed ? "Mouse wheel unavailable; see NotTrash log."
                : "Mouse wheel: change passive jewel", AffixRules.InsightTone.Note));
        if (excluded > 0)
            reasons.Add(new($"{excluded} unique, special or unreadable jewel(s) not compared.", AffixRules.InsightTone.Warning));
        var equippedMods = ReadSwapMods(selected.Mods);
        if (equippedMods == null)
            reasons.Add(new("Selected jewel modifiers unavailable.", AffixRules.InsightTone.Warning));
        else
        {
            reasons.AddRange(AffixRules.JewelSwapSection(
                new(selected.TreeIndex, selected.BaseName, equippedMods), candidateMods));
            reasons.AddRange(AffixRules.SkillBarGainHints(equippedMods, candidateMods, ReadSkillBarKinds(), _skillBarEntries)
                .Select(text => new AffixRules.InsightLine(text, AffixRules.InsightTone.Note)));
        }
        return true;
    }

    private bool AddWeaponSwapWarnings(List<AffixRules.InsightLine> reasons, string itemClass, Entity item, Mods candidate)
    {
        var sets = AvailableWeaponSets();
        int set = AffixRules.SelectWeaponSet(sets, _activeWeaponSet, _weaponSetScroll);
        if (set < 0) return false;
        var (mainSlot, offSlot) = WeaponSetSlots(set);
        AffixRules.WeaponHand? main = _wornHands.TryGetValue(mainSlot, out var mainHand) ? mainHand : null;
        AffixRules.WeaponHand? offhand = _wornHands.TryGetValue(offSlot, out var offHand) ? offHand : null;
        if ((!main.HasValue || !offhand.HasValue || main.Value.Mods == null || offhand.Value.Mods == null) &&
            _reportedMods.Add($"<unreadable weapon set {set + 1}>"))
            LogMessage($"NotTrash: weapon set {set + 1} has missing or unreadable hand data; its comparison cannot be calculated.");
        var candidateMods = ReadSwapMods(candidate, IsWeapon(itemClass));
        if (candidateMods == null) return false;
        bool active = _activeWeaponSet == set;
        reasons.Add(new($"Weapon set {set + 1}{(active ? " (active)" : "")}", AffixRules.InsightTone.Heading));
        if (sets.Length > 1)
            reasons.Add(new(_wheelFailed ? "Mouse wheel unavailable; see NotTrash log."
                    : Settings.AltCompare ? "Mouse wheel: change weapon set" : "Enable Alt-hover to change weapon set",
                AffixRules.InsightTone.Note));
        IReadOnlyList<AffixRules.ResistanceReading> readings = [];
        if (active)
        {
            ReadUnreservedSpirit();
            if (_swapResistances == null)
            {
                try { _swapResistances = ReadResistanceReadings(); }
                catch (Exception ex)
                {
                    _swapResistances = [];
                    if (_reportedMods.Add("<swap resistances>"))
                        LogError($"NotTrash: unable to read resistances for swap estimates: {ex.Message}");
                }
            }
            readings = _swapResistances;
        }
        reasons.AddRange(AffixRules.LevelRequirementWarnings(_characterLevel, candidate.RequiredLevel)
            .Select(text => new AffixRules.InsightLine(text, AffixRules.InsightTone.Warning)));
        var plans = AffixRules.WeaponSwapPlans(itemClass, main, offhand);
        if (plans.Any(plan => plan.Note?.Contains("Requires Giant's Blood", StringComparison.Ordinal) == true))
            reasons.AddRange(AffixRules.GiantBloodContext(ReadGiantsBlood())
                .Select(text => new AffixRules.InsightLine(text, AffixRules.InsightTone.Warning)));
        bool inactiveResistanceNote = false;
        foreach (var plan in plans)
        {
            if (!plan.RemoveMain && !plan.RemoveOffhand)
            {
                reasons.Add(new(plan.Label, AffixRules.InsightTone.Heading));
                reasons.Add(new(plan.Note, AffixRules.InsightTone.Warning));
                continue;
            }
            var oldMods = (plan.RemoveMain ? main.Value.Mods : [])
                .Concat(plan.RemoveOffhand ? offhand.Value.Mods : []).ToArray();
            bool showResistances = AffixRules.HasResistanceModifier(oldMods, candidateMods);
            if (showResistances && !active && !inactiveResistanceNote)
            {
                reasons.Add(new("Resistance values unavailable for an inactive set.", AffixRules.InsightTone.Note));
                inactiveResistanceNote = true;
            }
            var requirements = _wornRequirements.Where(r =>
                !(plan.RemoveMain && r.Slot == mainSlot.ToString()) &&
                !(plan.RemoveOffhand && r.Slot == offSlot.ToString())).Concat(_skillRequirements);
            if (TryReadRequirements(item, out var candidateRequirements))
                requirements = requirements.Append(new AffixRules.GearRequirement("<candidate>", "new item", candidateRequirements));
            var section = AffixRules.SwapSection(plan.Label, "", oldMods, candidateMods,
                readings, active ? _unreservedSpirit : null, active ? _characterAttributes : null, requirements,
                showResistances);
            reasons.AddRange(section);
            if (active && showResistances) LogUnavailableResistance(section, readings, oldMods, candidateMods);
            reasons.AddRange(AffixRules.SkillBarGainHints(oldMods, candidateMods, ReadSkillBarKinds(), _skillBarEntries)
                .Select(text => new AffixRules.InsightLine(text, AffixRules.InsightTone.Note)));
            if (plan.Note != null) reasons.Add(new(plan.Note, AffixRules.InsightTone.Warning));
        }
        reasons.Add(new("Item-mod estimates only; weapon damage is not DPS.", AffixRules.InsightTone.Note));
        return true;
    }

    private bool AddSwapWarnings(List<AffixRules.InsightLine> reasons, string itemClass, Entity item, Mods candidate)
    {
        if (AffixRules.IsWeaponComparisonClass(itemClass))
            return AddWeaponSwapWarnings(reasons, itemClass, item, candidate);
        var slots = ComparisonSlots(itemClass);
        if (itemClass is "Ring" or "Belt")
        {
            bool? candidateIngenuity = candidate.ItemRarity == ItemRarity.Unique && string.IsNullOrWhiteSpace(candidate.UniqueName)
                ? null : IsNamedUnique(candidate, "Ingenuity");
            if (AffixRules.IngenuityComparisonUnavailable(itemClass, candidateIngenuity, _wornIngenuity) is { } unavailable)
            {
                reasons.Add(new(unavailable, AffixRules.InsightTone.Warning));
                return true;
            }
        }
        if (itemClass == "Ring")
        {
            bool? candidateReflects = candidate.ItemRarity == ItemRarity.Unique && string.IsNullOrWhiteSpace(candidate.UniqueName)
                ? null : IsKalandrasTouch(candidate);
            bool? leftReflects = _ringReflection.TryGetValue(InventoryNameE.Ring1, out bool left) ? left : null;
            bool? rightReflects = _ringReflection.TryGetValue(InventoryNameE.Ring2, out bool right) ? right : null;
            if (AffixRules.RingComparisonUnavailable(candidateReflects, leftReflects, rightReflects) is { } unavailable)
            {
                reasons.Add(new(unavailable, AffixRules.InsightTone.Warning));
                return true;
            }
        }
        if (slots.Length == 0 || !slots.Any(s => _wornMods.ContainsKey(s.Slot))) return false;
        var candidateMods = ReadSwapMods(candidate);
        if (candidateMods == null) return false;
        var requirements = _wornRequirements.Concat(_skillRequirements);
        if (TryReadRequirements(item, out var candidateRequirements))
            requirements = requirements.Append(new AffixRules.GearRequirement("<candidate>", "new item", candidateRequirements));
        if (_swapResistances == null)
        {
            try { _swapResistances = ReadResistanceReadings(); }
            catch (Exception ex)
            {
                _swapResistances = [];
                if (_reportedMods.Add("<swap resistances>"))
                    LogError($"NotTrash: unable to read resistances for swap estimates: {ex.Message}");
            }
        }
        ReadUnreservedSpirit();
        reasons.AddRange(AffixRules.LevelRequirementWarnings(_characterLevel, candidate.RequiredLevel)
            .Select(text => new AffixRules.InsightLine(text, AffixRules.InsightTone.Warning)));
        foreach (var (slot, label) in slots)
            if (_wornMods.TryGetValue(slot, out var worn))
            {
                var section = AffixRules.SwapSection(label, slot.ToString(), worn, candidateMods,
                    _swapResistances, _unreservedSpirit, _characterAttributes, requirements,
                    emptySlot: _emptySlots.Contains(slot));
                reasons.AddRange(section);
                LogUnavailableResistance(section, _swapResistances, worn, candidateMods);
                reasons.AddRange(AffixRules.SkillBarGainHints(worn, candidateMods, ReadSkillBarKinds(), _skillBarEntries)
                    .Select(text => new AffixRules.InsightLine(text, AffixRules.InsightTone.Note)));
            }
            else
            {
                reasons.Add(new(label, AffixRules.InsightTone.Heading));
                reasons.Add(new("Comparison unavailable; slot or item data unreadable.", AffixRules.InsightTone.Warning));
            }
        reasons.Add(new("Estimates only; other effects may change results. Not an upgrade rating.", AffixRules.InsightTone.Note));
        return true;
    }

    private void LogUnavailableResistance(IReadOnlyList<AffixRules.InsightLine> section,
        IReadOnlyList<AffixRules.ResistanceReading> readings, IEnumerable<AffixRules.Modifier> worn,
        IEnumerable<AffixRules.Modifier> candidate)
    {
        var unavailable = section.Where(line => line.Tone is AffixRules.InsightTone.Fire or AffixRules.InsightTone.Cold or
                AffixRules.InsightTone.Lightning or AffixRules.InsightTone.Chaos)
            .Where(line => line.Text.EndsWith(" unavailable", StringComparison.Ordinal)).ToArray();
        if (unavailable.Length == 0 || !_reportedMods.Add("<unavailable swap resistance>")) return;
        LogMessage($"NotTrash: resistance projection unavailable: {string.Join(", ", unavailable.Select(x => x.Text))}; " +
            $"readings: {string.Join("; ", readings)}; removed mods: {string.Join("; ", worn.Select(x => x.Text))}; " +
            $"added mods: {string.Join("; ", candidate.Select(x => x.Text))}.");
    }

    private void AddItems(List<Mark> marks, IEnumerable<NormalInventoryItem> items, Element panel)
    {
        if (items == null) return;
        foreach (var icon in items)
            AddItem(marks, icon, icon?.Item, panel, false);
    }

    private void AddEquippedItems(List<Mark> marks, IngameUIElements ui, int? activeWeaponSet)
    {
        foreach (var holder in GameController.IngameState.ServerData?.PlayerInventories ?? [])
        {
            if (holder == null || !EquippedSlots.TryGetValue(holder.TypeId, out var index) ||
                holder.Inventory is not { Address: not 0, ItemCount: > 0 and < 5 } worn ||
                !IsOpen(ui.InventoryPanel[index])) continue;
            int? slotWeaponSet = holder.TypeId switch
            {
                InventoryNameE.Weapon1 or InventoryNameE.Offhand1 => 0,
                InventoryNameE.Weapon2 or InventoryNameE.Offhand2 => 1,
                _ => null
            };
            if (slotWeaponSet.HasValue)
            {
                if (activeWeaponSet is not (0 or 1) && _reportedMods.Add("<weapon set>"))
                    LogMessage("NotTrash: active weapon set is unavailable or unsupported; equipped weapon stars are skipped.");
                if (slotWeaponSet != activeWeaponSet) continue;
            }
            var item = worn.Items?.FirstOrDefault();
            AddItem(marks, ui.InventoryPanel[index], item, ui.InventoryPanel, true);
        }
    }

    private void AddItem(List<Mark> marks, Element icon, Entity item, Element panel, bool checkItemVisibility)
    {
        bool altTarget = _comparisonAlt && icon is { Address: not 0 } &&
                         icon.GetClientRect().Contains(_altAnchor);
        if (item is not { Address: not 0 } || !item.TryGetComponent<Mods>(out var mods) ||
            !mods.Identified || mods.ItemRarity is not (ItemRarity.Magic or ItemRarity.Rare or ItemRarity.Unique) ||
            (mods.ItemRarity == ItemRarity.Unique && !Settings.ShowUniques && !altTarget)) return;
        var baseType = GameController.Files.BaseItemTypes.Translate(item.Path);
        var itemClass = AffixRules.NormalizeItemClass(baseType?.ClassName);
        if (string.IsNullOrEmpty(itemClass)) return;
        if (altTarget && !checkItemVisibility && AffixRules.IsWeaponComparisonClass(itemClass) &&
            AvailableWeaponSets().Length > 1)
        {
            _altCycleTarget = true;
            _altCycleItem = icon;
        }
        if (itemClass == "Jewel" && mods.ItemRarity != ItemRarity.Unique)
        {
            if (string.IsNullOrWhiteSpace(baseType.BaseName))
            {
                if (_reportedMods.Add("<missing jewel base>"))
                    LogMessage("NotTrash: jewel base name unavailable; jewel screening skipped.");
                return;
            }
            if (baseType.BaseName.StartsWith("Time-Lost ", StringComparison.OrdinalIgnoreCase))
                itemClass = "Time-Lost Jewel";
            else if (!AffixRules.IsRegularJewelBase(baseType.BaseName))
                return;
        }
        bool jewelCompare = itemClass == "Jewel" && mods.ItemRarity is ItemRarity.Magic or ItemRarity.Rare;
        var affixes = new List<AffixRules.Modifier>();
        var affixSides = new List<AffixRules.CraftAffix?>();
        var jewelDiagnostics = altTarget && itemClass == "Jewel" ? new List<string>() : null;
        var explicitMods = mods.ExplicitMods;
        bool affixReadError = false;
        foreach (var mod in explicitMods ?? [])
        {
            if (mod == null)
            {
                affixReadError = true;
                affixSides.Add(null);
                continue;
            }
            string modName = "<unknown>";
            try
            {
                string rawName = mod.RawName;
                if (!string.IsNullOrWhiteSpace(rawName)) modName = rawName;
                var text = ReadModTranslation(mod);
                if (text == null && _reportedMods.Add(modName))
                    LogMessage($"NotTrash: modifier translation unavailable: {modName}");
                var record = mod.ModRecord;
                affixes.Add(new AffixRules.Modifier(text, record?.MinLevel ?? 0));
                affixSides.Add(record?.AffixType switch
                {
                    ModType.Prefix => AffixRules.CraftAffix.Prefix,
                    ModType.Suffix => AffixRules.CraftAffix.Suffix,
                    _ => null
                });
                if (jewelDiagnostics != null)
                {
                    try
                    {
                        var statNames = record?.StatNames?.Where(stat => stat != null).Select(stat => stat.Key) ?? [];
                        jewelDiagnostics.Add($"{modName}: {text ?? "<unavailable>"}; stats: {string.Join(", ", statNames)}; values: {string.Join(", ", mod.Values ?? [])}");
                    }
                    catch (Exception ex)
                    {
                        LogError($"NotTrash: could not read jewel diagnostic details for {modName}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                affixReadError = true;
                affixSides.Add(null);
                if (_reportedMods.Add($"<affix read {modName}>"))
                    LogError($"NotTrash: could not read modifier {modName}: {ex}");
            }
        }
        AffixRules.BaseStats? baseStats = null;
        if (mods.ItemRarity != ItemRarity.Unique && (itemClass == "Body Armour" || AffixRules.IsPhysicalCraftWeapon(itemClass)))
        {
            int? quality = item.TryGetComponent<Quality>(out var q) ? q.ItemQuality : null;
            int armour = item.TryGetComponent<Armour>(out var a) ? a.ArmourScore : 0;
            item.TryGetComponent<Weapon>(out var weapon);
            if (quality == null && _reportedMods.Add("<missing quality>"))
                LogMessage("NotTrash: quality component unavailable; armour and physical DPS estimates may be skipped.");
            if (itemClass == "Body Armour" && armour <= 0 && _reportedMods.Add("<missing armour>"))
                LogMessage("NotTrash: body armour base defence unavailable; armour estimates may be skipped.");
            if (AffixRules.IsPhysicalCraftWeapon(itemClass) && (weapon == null || weapon.DamageMin <= 0 || weapon.AttackTime <= 0) &&
                _reportedMods.Add("<missing weapon>"))
                LogMessage("NotTrash: weapon base damage or attack time unavailable; physical DPS estimates may be skipped.");
            baseStats = new AffixRules.BaseStats(armour, weapon?.DamageMin ?? 0, weapon?.DamageMax ?? 0, weapon?.AttackTime ?? 0, quality);
        }
        var profile = Settings.ValuationProfile.Value switch
        {
            "League start" => AffixRules.Profile.LeagueStart,
            "Levelling" => AffixRules.Profile.Levelling,
            "Endgame" => AffixRules.Profile.Endgame,
            "Uber endgame" => AffixRules.Profile.UberEndgame,
            var value => throw new InvalidOperationException($"Unknown NotTrash valuation profile: {value}")
        };
        profile = AffixRules.EffectiveProfile(profile, _characterLevel, Settings.AutoLevelling);
        if (profile is AffixRules.Profile.Levelling or AffixRules.Profile.LeagueStart &&
            itemClass is "Body Armour" or "Helmet" or "Gloves" or "Boots" &&
            AffixRules.ArmourBaseDefences(baseType.Tags) == null && _reportedMods.Add("<armour base tags>"))
            LogMessage("NotTrash: armour base tags unavailable or unsupported; base-specific levelling rules are skipped.");
        bool magic = mods.ItemRarity == ItemRarity.Magic;
        bool? canCraft = mods.IsMirrored ? false : item.TryGetComponent<Base>(out var itemBase)
            ? !itemBase.isCorrupted : null;
        var evaluation = mods.ItemRarity == ItemRarity.Unique
            ? Settings.ShowUniques ? AffixRules.EvaluateUnique(mods.UniqueName, itemClass, affixes) : new AffixRules.Evaluation(0, [])
            : AffixRules.Evaluate(itemClass, magic, affixes, baseStats, mods.ItemLevel, mods.RequiredLevel, profile,
                canCraft, affixSides, baseType.Tags);
        var crafting = Settings.ShowHints && !checkItemVisibility && mods.ItemRarity != ItemRarity.Unique
            ? AffixRules.CraftingHints(itemClass, magic, affixes, affixSides, canCraft, mods.ItemLevel, baseStats, baseType.Tags)
            : null;
        if (altTarget && itemClass == "Jewel" && evaluation.Stars == 0)
        {
            string details = string.Join(" | ", jewelDiagnostics ?? []);
            if (_reportedMods.Add($"<jewel screening {details}>"))
                LogMessage($"NotTrash: unstarred jewel screening ({profile}): {details}. {evaluation.NotFlaggedReason}");
        }
        if (crafting is { Opportunity: false, Lines.Count: > 0 })
        {
            string reason = crafting.Lines[0].Text;
            if (_reportedMods.Add($"<crafting unavailable {itemClass}: {reason}>"))
                LogMessage($"NotTrash: {itemClass} crafting candidate not marked: {reason}");
        }
        bool modifiersReadable = explicitMods != null && !affixReadError && affixes.Count == affixSides.Count && affixes.All(affix =>
            !string.IsNullOrWhiteSpace(affix.Text) &&
            !affix.Text.Contains("<unknown", StringComparison.OrdinalIgnoreCase));
        if (evaluation.Stars > 0)
        {
            var reasons = evaluation.Reasons
                .Where(reason => Settings.ShowHints || !reason.StartsWith("Builds:", StringComparison.Ordinal))
                .Select(AffixRules.StyleItemReason)
                .ToList();
            if (Settings.ShowHints)
                reasons.Insert(0, AffixRules.ItemVerdict(evaluation.Stars, mods.ItemRarity == ItemRarity.Unique,
                    Settings.ShowUniques, crafting?.Opportunity == true, modifiersReadable));
            if (Settings.ShowHints && mods.ItemRarity != ItemRarity.Unique)
            {
                reasons.AddRange(AffixRules.ItemHints(itemClass, affixes)
                    .Select(text => new AffixRules.InsightLine(text, AffixRules.InsightTone.Note)));
                reasons.AddRange(AffixRules.PriceCheckHints(itemClass, affixes)
                    .Select(text => new AffixRules.InsightLine(text, AffixRules.InsightTone.Note)));
                reasons.AddRange(AffixRules.SkillBarHints(
                        affixes.Select(affix => affix with { WeaponLocal = IsWeapon(itemClass) }), ReadSkillBarKinds())
                    .Select(text => new AffixRules.InsightLine(text)));
                if (canCraft == true && itemClass is not ("Jewel" or "Time-Lost Jewel"))
                    reasons.AddRange(AffixRules.CraftAffixOverview(magic, affixSides)
                        .Select(text => new AffixRules.InsightLine(text, AffixRules.InsightTone.Note)));
                reasons.Add(new("Price-check: compare the base, item level and relevant rolls.", AffixRules.InsightTone.Warning));
                if (crafting?.Opportunity == true)
                    reasons.Add(new("Hover the hammer for crafting options.", AffixRules.InsightTone.Note));
                else if (crafting != null)
                {
                    reasons.AddRange(crafting.Lines);
                    if (canCraft == false && crafting.Lines.Count == 0)
                        reasons.Add(new("Crafting restricted: item is corrupted or mirrored.", AffixRules.InsightTone.Warning));
                }
            }
            if (Settings.ShowHints && itemClass == "Jewel" && IsNamedUnique(mods, "Prism of Belief"))
            {
                ReadSkillBarKinds();
                reasons.AddRange(AffixRules.PrismSkillBarHints(affixes, _skillBarNames)
                    .Select(text => new AffixRules.InsightLine(text)));
            }
            int comparisonStart = -1;
            if (Settings.ShowHints && !checkItemVisibility &&
                (ComparisonSlots(itemClass).Length > 0 || AffixRules.IsWeaponComparisonClass(itemClass) || (jewelCompare && altTarget)))
            {
                comparisonStart = reasons.Count;
                if (!(jewelCompare ? AddJewelComparison(reasons, mods, icon) : AddSwapWarnings(reasons, itemClass, item, mods)))
                    reasons.Add(new("Comparison unavailable; check equipped gear and item translations.", AffixRules.InsightTone.Warning));
            }
            if (Settings.ShowHints && checkItemVisibility && _characterAttributes is { } character &&
                TryReadRequirements(item, out var req) && (req.Strength > 0 || req.Dexterity > 0 || req.Intelligence > 0))
                reasons.Add(new($"Requirements S/D/I: {req.Strength}/{req.Dexterity}/{req.Intelligence}; current: {character.Strength}/{character.Dexterity}/{character.Intelligence}."));
            marks.Add(new Mark(icon, panel, checkItemVisibility, evaluation.Stars, mods.ItemLevel, reasons, "Why this item?", comparisonStart, crafting));
        }
        else if (altTarget || crafting?.Opportunity == true)
        {
            var reasons = new List<AffixRules.InsightLine>();
            int comparisonStart = -1;
            if (!altTarget)
            {
                marks.Add(new Mark(icon, panel, false, 0, mods.ItemLevel, reasons, "Why this item?", Crafting: crafting));
                return;
            }
            if (checkItemVisibility)
            {
                if (_characterAttributes is not { } character || !TryReadRequirements(item, out var req) ||
                    (req.Strength == 0 && req.Dexterity == 0 && req.Intelligence == 0)) return;
                reasons.Add(new($"Requirements S/D/I: {req.Strength}/{req.Dexterity}/{req.Intelligence}; current: {character.Strength}/{character.Dexterity}/{character.Intelligence}."));
            }
            else
            {
                reasons.Add(AffixRules.ItemVerdict(0, mods.ItemRarity == ItemRarity.Unique,
                    Settings.ShowUniques, crafting?.Opportunity == true, modifiersReadable));
                if (modifiersReadable && evaluation.NotFlaggedReason != null)
                    reasons.Add(new(evaluation.NotFlaggedReason, AffixRules.InsightTone.Note));
                if (crafting is { Opportunity: false, Lines.Count: > 0 })
                    reasons.AddRange(crafting.Lines);
                if (jewelCompare)
                {
                    comparisonStart = 0;
                    if (!AddJewelComparison(reasons, mods, icon))
                        reasons.Add(new("Passive jewel comparison unavailable; check the passive tree.", AffixRules.InsightTone.Warning));
                }
                else if (itemClass == "Jewel" && IsNamedUnique(mods, "Prism of Belief"))
                {
                    reasons.Add(new("Unstarred jewel; this is not a price or upgrade rating."));
                    ReadSkillBarKinds();
                    var skillHints = AffixRules.PrismSkillBarHints(affixes, _skillBarNames);
                    if (skillHints.Count > 0) reasons.AddRange(skillHints.Select(text => new AffixRules.InsightLine(text)));
                    else reasons.Add(new("Named skill or skill-bar match unavailable; check the exact skill in game."));
                    reasons.Add(new("Price-check the exact skill, level roll and current league."));
                }
                else if (itemClass is "Jewel" or "Time-Lost Jewel")
                    reasons.Add(new("Passive-tree comparison is unavailable for this jewel; check its socket and effects.",
                        AffixRules.InsightTone.Warning));
                else
                {
                    if (ComparisonSlots(itemClass).Length == 0 && !AffixRules.IsWeaponComparisonClass(itemClass)) return;
                    comparisonStart = 0;
                    if (!AddSwapWarnings(reasons, itemClass, item, mods))
                        reasons.Add(new("Comparison unavailable; check equipped gear and item translations.", AffixRules.InsightTone.Warning));
                }
            }
            if (_reportedMods.Add("<alt comparison item>"))
                LogMessage($"NotTrash: prepared an Alt-hover comparison for {itemClass}.");
            string title = checkItemVisibility ? "Equipped item" : comparisonStart < 0 && itemClass is "Jewel" or "Time-Lost Jewel"
                ? "Jewel screening" : "Compare with equipped";
            marks.Add(new Mark(icon, panel, checkItemVisibility, 0, mods.ItemLevel, reasons, title, comparisonStart, crafting));
        }
    }

    private void DrawToggle(RectangleF grid)
    {
        if (grid.Width < 20 || grid.Height < 20) return;
        var screen = ImGui.GetIO().DisplaySize;
        const float size = 37;
        var pos = new Vector2(Math.Clamp(grid.X + size * 1.5f + 4, 0, Math.Max(0, screen.X - size)),
            Math.Clamp(grid.Y - size, 0, Math.Max(0, screen.Y - size)));
        bool mouseDown = (System.Windows.Forms.Control.MouseButtons & System.Windows.Forms.MouseButtons.Left) != 0;
        bool hovered = new RectangleF(pos.X, pos.Y, size, size).Contains(Input.MousePosition);
        bool directClick = hovered && mouseDown && !_toggleMouseDown &&
                           GameController.Window.IsForeground() && !ImGui.GetIO().WantCaptureMouse;
        _toggleMouseDown = mouseDown;
        ImGui.SetNextWindowPos(pos, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, Vector2.Zero);
        ImGui.PushStyleColor(ImGuiCol.Button, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.5f, 0.3f, 0.1f, 0.3f));
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(0.7f, 0.4f, 0.1f, 0.4f));
        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.AlwaysAutoResize |
                    ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing |
                    ImGuiWindowFlags.NoNav;
        if (ImGui.Begin("NotTrash toggle###AffixStarsToggle", flags))
        {
            bool clicked = ImGui.InvisibleButton("##AffixStarsIcon", new Vector2(size));
            if (clicked || directClick)
            {
                Settings.ShowStars.Value = !Settings.ShowStars.Value;
                _scanClock.Reset();
                _SaveSettings();
            }
            bool imguiHovered = ImGui.IsItemHovered();
            DrawToggleEmblem(pos, size, Settings.ShowStars, hovered || imguiHovered);
            var status = pos + new Vector2(size - 5, size - 5);
            var draw = ImGui.GetWindowDrawList();
            draw.AddCircleFilled(status, 4.5f, ImGui.GetColorU32(new Vector4(0.06f, 0.05f, 0.04f, 1f)));
            draw.AddCircleFilled(status, 2.7f, ImGui.GetColorU32(Settings.ShowStars
                ? new Vector4(0.45f, 0.95f, 0.55f, 1f) : new Vector4(0.48f, 0.45f, 0.40f, 1f)));
            if (imguiHovered || (hovered && GameController.Window.IsForeground() && !ImGui.GetIO().WantCaptureMouse))
            {
                var lines = new List<AffixRules.InsightLine>
                {
                    new(Settings.ShowStars ? "Click to hide item markers." : "Click to show item markers.", AffixRules.InsightTone.Note)
                };
                if (Settings.ShowHints)
                {
                    foreach (var line in ReadResistanceHints())
                    {
                        var tone = line switch
                        {
                            var text when text.StartsWith("Current resistances", StringComparison.Ordinal) => AffixRules.InsightTone.Heading,
                            var text when text.StartsWith("Fire:", StringComparison.Ordinal) => AffixRules.InsightTone.Fire,
                            var text when text.StartsWith("Cold:", StringComparison.Ordinal) => AffixRules.InsightTone.Cold,
                            var text when text.StartsWith("Lightning:", StringComparison.Ordinal) => AffixRules.InsightTone.Lightning,
                            var text when text.StartsWith("Chaos:", StringComparison.Ordinal) => AffixRules.InsightTone.Chaos,
                            _ => AffixRules.InsightTone.Note
                        };
                        lines.Add(new(line, tone));
                    }
                    lines.AddRange(ReadEmptyGearHints().Select(line => new AffixRules.InsightLine(line, AffixRules.InsightTone.Note)));
                    lines.AddRange(AffixRules.AttributeBufferHints(_characterAttributes, _wornRequirements)
                        .Select(line => new AffixRules.InsightLine(line, AffixRules.InsightTone.Warning)));
                }
                DrawReasons(new RectangleF(pos.X, pos.Y, size, size), null, lines,
                    Settings.ShowStars ? "NotTrash  |  ON" : "NotTrash  |  OFF", Settings.PanelScale);
            }
        }
        ImGui.End();
        ImGui.PopStyleColor(3);
        ImGui.PopStyleVar(2);
    }

    private static void DrawToggleEmblem(Vector2 pos, float size, bool enabled, bool hovered)
    {
        var draw = ImGui.GetWindowDrawList();
        var end = pos + new Vector2(size);
        var center = pos + new Vector2(size / 2);
        uint background = ImGui.GetColorU32(hovered
            ? new Vector4(0.19f, 0.14f, 0.10f, 0.99f) : new Vector4(0.09f, 0.075f, 0.06f, 0.99f));
        uint frame = ImGui.GetColorU32(enabled
            ? new Vector4(0.76f, 0.56f, 0.31f, 1f) : new Vector4(0.36f, 0.33f, 0.29f, 1f));
        uint inset = ImGui.GetColorU32(new Vector4(0.34f, 0.25f, 0.17f, 1f));
        uint star = ImGui.GetColorU32(enabled
            ? new Vector4(1f, 0.77f, 0.38f, 1f) : new Vector4(0.48f, 0.45f, 0.39f, 1f));
        draw.AddRectFilled(pos, end, background, 5f);
        draw.AddRect(pos, end, frame, 5f);
        draw.AddRect(pos + new Vector2(3), end - new Vector2(3), inset, 3f);
        float outer = size * 0.29f;
        float inner = outer * 0.43f;
        for (int point = 0; point < 10; point++)
        {
            float a = -MathF.PI / 2 + point * MathF.PI / 5;
            float b = -MathF.PI / 2 + (point + 1) * MathF.PI / 5;
            float r1 = point % 2 == 0 ? outer : inner;
            float r2 = point % 2 == 0 ? inner : outer;
            draw.AddTriangleFilled(center, center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r1,
                center + new Vector2(MathF.Cos(b), MathF.Sin(b)) * r2, star);
        }
        draw.AddCircleFilled(center, size * 0.06f, ImGui.GetColorU32(enabled
            ? new Vector4(1f, 0.94f, 0.73f, 1f) : new Vector4(0.64f, 0.61f, 0.55f, 1f)));
    }

    private IReadOnlyList<string> ReadResistanceHints()
    {
        if (_resistanceClock.IsRunning && _resistanceClock.ElapsedMilliseconds < 1000) return _resistanceHints;
        _resistanceClock.Restart();
        try
        {
            _resistanceHints = AffixRules.ResistanceGuidance(ReadResistanceReadings());
        }
        catch (Exception ex)
        {
            _resistanceHints = ["Resistances unavailable; check your character sheet."];
            if (_reportedMods.Add("<resistances>"))
                LogError($"NotTrash: could not read character resistances: {ex.Message}");
        }
        return _resistanceHints;
    }

    private IReadOnlyList<string> ReadEmptyGearHints()
    {
        if (_gearHintClock.IsRunning && _gearHintClock.ElapsedMilliseconds < 1000) return _emptyGearHints;
        _gearHintClock.Restart();
        try
        {
            var holders = GameController.IngameState.ServerData?.PlayerInventories;
            if (holders == null)
            {
                if (_reportedMods.Add("<empty gear>"))
                    LogMessage("NotTrash: equipment inventories unavailable; empty gear guidance is skipped.");
                return _emptyGearHints = ["Gear slots unavailable."];
            }
            var groups = holders.Where(holder => holder != null).GroupBy(holder => holder.TypeId)
                .ToDictionary(group => group.Key, group => group.ToArray());
            var slots = new List<(string Name, long? ItemCount)>();
            foreach (var (slot, label) in GearHintSlots)
            {
                long? count = groups.TryGetValue(slot, out var matches) && matches.Length == 1 &&
                    matches[0].Inventory is { Address: not 0 } inventory ? inventory.ItemCount : null;
                slots.Add((label, count));
            }
            return _emptyGearHints = AffixRules.EmptyGearHints(slots);
        }
        catch (Exception ex)
        {
            _emptyGearHints = ["Gear slots unavailable."];
            if (_reportedMods.Add("<empty gear>"))
                LogError($"NotTrash: unable to read empty gear slots: {ex.Message}");
            return _emptyGearHints;
        }
    }

    private AffixRules.ResistanceReading[] ReadResistanceReadings()
    {
        var values = GameController.Player?.Stats;
        int? Read(GameStat stat) => values?.TryGetValue(stat, out var value) == true ? value : null;
        AffixRules.ResistanceReading[] raw =
        [
            new("Fire", Read(GameStat.FireDamageResistancePct), Read(GameStat.MaximumFireDamageResistancePct), Read(GameStat.UncappedFireDamageResistancePct)),
            new("Cold", Read(GameStat.ColdDamageResistancePct), Read(GameStat.MaximumColdDamageResistancePct), Read(GameStat.UncappedColdDamageResistancePct)),
            new("Lightning", Read(GameStat.LightningDamageResistancePct), Read(GameStat.MaximumLightningDamageResistancePct), Read(GameStat.UncappedLightningDamageResistancePct)),
            new("Chaos", Read(GameStat.ChaosDamageResistancePct), Read(GameStat.MaximumChaosDamageResistancePct), Read(GameStat.UncappedChaosDamageResistancePct))
        ];
        var resolved = AffixRules.ResolveResistanceZeros(raw).ToArray();
        foreach (var reading in resolved.Where(r => !r.Uncapped.HasValue))
            if (_reportedMods.Add($"<uncapped {reading.Name} resistance>"))
                LogMessage($"NotTrash: {reading.Name} uncapped resistance unavailable (current {reading.Current?.ToString() ?? "missing"}); comparison will not guess.");
        return resolved;
    }

    private static void DrawItemFrame(RectangleF rect, int stars, RectangleF? tooltipRect)
    {
        if (rect.Width < 14 || rect.Height < 14 || (tooltipRect is { } tip && Intersects(rect, tip))) return;
        var draw = ImGui.GetForegroundDrawList();
        var min = new Vector2(rect.X + 2, rect.Y + 2);
        var max = new Vector2(rect.Right - 2, rect.Y + rect.Height - 2);
        Vector4 tint = stars switch
        {
            1 => new Vector4(0.94f, 0.61f, 0.32f, 1f),
            2 => new Vector4(1f, 0.83f, 0.40f, 1f),
            >= 3 => new Vector4(0.84f, 0.55f, 0.96f, 1f),
            _ => new Vector4(0.38f, 0.82f, 0.78f, 1f)
        };
        draw.AddRect(min, max, ImGui.GetColorU32(new Vector4(0.025f, 0.02f, 0.02f, 0.95f)), 2f, 4f, ImDrawFlags.None);
        draw.AddRect(min, max, ImGui.GetColorU32(tint), 2f, 2f, ImDrawFlags.None);
    }

    private static RectangleF? DrawCraftBadge(RectangleF rect, RectangleF? tooltipRect)
    {
        float size = Math.Min(24, Math.Min(rect.Width, rect.Height) * 0.48f);
        if (size < 12) return null;
        var pos = new Vector2(rect.Right - size - 1, rect.Y + rect.Height - size - 1);
        var badge = new RectangleF(pos.X, pos.Y, size, size);
        if (tooltipRect is { } tip && Intersects(badge, tip)) return null;
        var draw = ImGui.GetForegroundDrawList();
        uint background = ImGui.GetColorU32(new Vector4(0.06f, 0.08f, 0.09f, 0.96f));
        uint border = ImGui.GetColorU32(new Vector4(0.62f, 0.45f, 0.24f, 1f));
        uint gold = ImGui.GetColorU32(new Vector4(0.98f, 0.80f, 0.47f, 1f));
        draw.AddRectFilled(pos, pos + new Vector2(size), background, 3f);
        draw.AddRect(pos, pos + new Vector2(size), border, 3f);
        draw.AddLine(pos + new Vector2(size * 0.43f, size * 0.42f),
            pos + new Vector2(size * 0.73f, size * 0.75f), gold, Math.Max(1.5f, size * 0.10f));
        draw.AddLine(pos + new Vector2(size * 0.25f, size * 0.43f),
            pos + new Vector2(size * 0.48f, size * 0.20f), gold, Math.Max(2f, size * 0.19f));
        return badge;
    }

    private RectangleF? DrawStars(RectangleF rect, int count, int itemLevel, RectangleF? tooltipRect, bool hasCraftBadge)
    {
        float radius = Math.Min(Math.Clamp(rect.Width * 0.15f * Settings.StarScale.Value / 100f, 4f, 12f),
            Math.Min((rect.Width - 7) / (count * 2.3f), (rect.Height - 8) / 2));
        if (radius <= 0) return null;
        float step = radius * 2.3f;
        float width = count * step + 5;
        float height = radius * 2 + 6;
        var topLeft = new Vector2(rect.X + rect.Width - width - 1, rect.Y + 1);
        var badge = new RectangleF(topLeft.X, topLeft.Y, width, height);
        if (tooltipRect is { } tip && Intersects(badge, tip)) return null;
        var draw = ImGui.GetForegroundDrawList();
        float pulse = (float)(0.5 + 0.5 * Math.Sin(ImGui.GetTime() * Math.PI));
        var colour = new Vector4(1f, 0.18f + 0.72f * pulse, 0.04f + 0.18f * pulse, 1f);
        draw.AddRectFilled(topLeft + new Vector2(1, 2), topLeft + new Vector2(width + 1, height + 2),
            ImGui.GetColorU32(new Vector4(0, 0, 0, 0.50f)), 4f);
        draw.AddRectFilled(topLeft, topLeft + new Vector2(width, height), ImGui.GetColorU32(new Vector4(0.07f, 0.055f, 0.05f, 0.98f)), 4f);
        bool highItemLevel = itemLevel >= 83;
        var border = highItemLevel
            ? new Vector4(0.20f, 0.90f, 1f, 1f)
            : new Vector4(1f, 0.32f + 0.35f * pulse, 0.08f, 0.95f);
        draw.AddRect(topLeft, topLeft + new Vector2(width, height), ImGui.GetColorU32(border), 4f);
        draw.AddLine(topLeft + new Vector2(3, height - 2), topLeft + new Vector2(width - 3, height - 2),
            ImGui.GetColorU32(new Vector4(border.X, border.Y, border.Z, 0.4f)));
        for (int i = 0; i < count; i++)
        {
            var center = topLeft + new Vector2(3 + radius + i * step, height / 2);
            draw.AddCircleFilled(center, radius * 1.1f, ImGui.GetColorU32(new Vector4(1f, 0.25f + 0.4f * pulse, 0.02f, 0.30f)));
            var gold = ImGui.GetColorU32(colour);
            for (int point = 0; point < 10; point++)
            {
                float a = -MathF.PI / 2 + point * MathF.PI / 5;
                float b = -MathF.PI / 2 + (point + 1) * MathF.PI / 5;
                float r1 = point % 2 == 0 ? radius : radius * 0.43f;
                float r2 = point % 2 == 0 ? radius * 0.43f : radius;
                draw.AddTriangleFilled(center, center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r1,
                    center + new Vector2(MathF.Cos(b), MathF.Sin(b)) * r2, gold);
            }
        }
        if (highItemLevel)
        {
            string label = itemLevel.ToString();
            var size = ImGui.CalcTextSize(label);
            float craftSpace = hasCraftBadge ? Math.Min(24, Math.Min(rect.Width, rect.Height) * 0.48f) + 2 : 0;
            if (size.X + 6 + craftSpace <= rect.Width && size.Y + height + 5 <= rect.Height)
            {
                var labelPos = new Vector2(rect.X + 1, rect.Y + rect.Height - size.Y - 4);
                var labelRect = new RectangleF(labelPos.X, labelPos.Y, size.X + 6, size.Y + 3);
                if (tooltipRect is not { } labelTip || !Intersects(labelRect, labelTip))
                {
                    draw.AddRectFilled(labelPos, labelPos + size + new Vector2(6, 3),
                        ImGui.GetColorU32(new Vector4(0.02f, 0.08f, 0.1f, 0.95f)), 3f);
                    draw.AddText(labelPos + new Vector2(3, 1), ImGui.GetColorU32(new Vector4(0.35f, 0.96f, 1f, 1f)), label);
                }
            }
        }
        return badge;
    }

    private static void DrawReasons(RectangleF item, RectangleF? gameTooltip, IReadOnlyList<AffixRules.InsightLine> reasons, string title, int scale)
    {
        ImGui.PushFont(ImGui.GetFont(), Math.Max(20f, ImGui.GetFontSize() * 1.4f) * scale / 100f);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, new Vector4(0.055f, 0.052f, 0.05f, 0.99f));
        ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(0.55f, 0.39f, 0.23f, 1f));
        ImGui.PushStyleColor(ImGuiCol.Separator, new Vector4(0.43f, 0.32f, 0.21f, 0.9f));
        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.91f, 0.88f, 0.82f, 1f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(14, 11));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 4f);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(8, 5));
        try
        {
            var screen = ImGui.GetIO().DisplaySize;
            var potentialRows = new List<string>();
            foreach (var line in reasons)
            {
                if (line.SameLine && potentialRows.Count > 0) potentialRows[^1] += "    " + line.Text;
                else potentialRows.Add(line.Text);
            }
            float width = Math.Min(Math.Max(100, screen.X - 20),
                Math.Min(520, potentialRows.Prepend(title + "   ").Max(r => ImGui.CalcTextSize(r).X) + 32));
            float textWidth = Math.Max(1, width - 32);
            var rows = new List<string>();
            var sameRow = new bool[reasons.Count];
            for (int i = 0; i < reasons.Count; i++)
            {
                var line = reasons[i];
                sameRow[i] = line.SameLine && rows.Count > 0 &&
                    ImGui.CalcTextSize(rows[^1]).X + 16 + ImGui.CalcTextSize(line.Text).X <= textWidth;
                if (sameRow[i]) rows[^1] += "    " + line.Text;
                else rows.Add(line.Text);
            }
            float height = ImGui.CalcTextSize(title, false, textWidth).Y +
                rows.Sum(r => ImGui.CalcTextSize(r, false, textWidth).Y + ImGui.GetStyle().ItemSpacing.Y) +
                reasons.Skip(1).Count(r => r.Tone == AffixRules.InsightTone.Heading) *
                    (ImGui.GetStyle().ItemSpacing.Y + 1) + 32;
            var itemBounds = new System.Drawing.RectangleF(item.X, item.Y, item.Width, item.Height);
            System.Drawing.RectangleF? tooltipBounds = gameTooltip is { } gameTip
                ? new System.Drawing.RectangleF(gameTip.X, gameTip.Y, gameTip.Width, gameTip.Height) : null;
            var position = AffixRules.InsightPanelPosition(itemBounds, tooltipBounds,
                new System.Drawing.SizeF(width, height), new System.Drawing.SizeF(screen.X, screen.Y));
            var target = position is { } point ? new Vector2(point.X, point.Y)
                : new Vector2(Math.Max(0, screen.X - width), 0);
            ImGui.SetNextWindowPos(target, ImGuiCond.Always);
            if (ImGui.BeginTooltip())
            {
                ImGui.PushTextWrapPos(width - 16);
                var headingPos = ImGui.GetCursorScreenPos();
                float glyphSize = Math.Min(11f, ImGui.GetTextLineHeight() * 0.55f);
                var glyphCenter = headingPos + new Vector2(glyphSize / 2, ImGui.GetTextLineHeight() / 2);
                var draw = ImGui.GetWindowDrawList();
                uint accent = ImGui.GetColorU32(new Vector4(0.94f, 0.73f, 0.38f, 1f));
                draw.AddRectFilled(headingPos - new Vector2(5, 3),
                    headingPos + new Vector2(textWidth + 2, ImGui.GetTextLineHeight() + 3),
                    ImGui.GetColorU32(new Vector4(0.20f, 0.15f, 0.10f, 0.72f)), 2f);
                draw.AddQuadFilled(glyphCenter - new Vector2(0, glyphSize / 2),
                    glyphCenter + new Vector2(glyphSize / 2, 0), glyphCenter + new Vector2(0, glyphSize / 2),
                    glyphCenter - new Vector2(glyphSize / 2, 0), accent);
                ImGui.Dummy(new Vector2(glyphSize, ImGui.GetTextLineHeight()));
                ImGui.SameLine(0, 9);
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.83f, 0.52f, 1f));
                ImGui.TextUnformatted(title);
                ImGui.PopStyleColor();
                ImGui.Separator();
                for (int i = 0; i < reasons.Count; i++)
                {
                    var line = reasons[i];
                    if (i > 0 && line.Tone == AffixRules.InsightTone.Heading) ImGui.Separator();
                    if (sameRow[i]) ImGui.SameLine(0, 16);
                    var linePos = ImGui.GetCursorScreenPos();
                    if (line.Tone == AffixRules.InsightTone.Heading)
                    {
                        float lineHeight = ImGui.CalcTextSize(line.Text, false, textWidth).Y;
                        draw.AddRectFilled(linePos - new Vector2(5, 1),
                            linePos + new Vector2(textWidth + 2, lineHeight + 1),
                            ImGui.GetColorU32(new Vector4(0.19f, 0.15f, 0.11f, 0.75f)), 2f);
                    }
                    var colour = line.Tone switch
                    {
                        AffixRules.InsightTone.Heading => new Vector4(1f, 0.8f, 0.42f, 1f),
                        AffixRules.InsightTone.Highlight => new Vector4(0.94f, 0.82f, 0.58f, 1f),
                        AffixRules.InsightTone.Gain => new Vector4(0.45f, 0.95f, 0.55f, 1f),
                        AffixRules.InsightTone.Loss => new Vector4(1f, 0.42f, 0.42f, 1f),
                        AffixRules.InsightTone.Warning => new Vector4(1f, 0.75f, 0.35f, 1f),
                        AffixRules.InsightTone.Note => new Vector4(0.72f, 0.72f, 0.72f, 1f),
                        AffixRules.InsightTone.Fire => new Vector4(1f, 0.4f, 0.35f, 1f),
                        AffixRules.InsightTone.Cold => new Vector4(0.4f, 0.7f, 1f, 1f),
                        AffixRules.InsightTone.Lightning => new Vector4(0.6f, 0.95f, 1f, 1f),
                        AffixRules.InsightTone.Chaos => new Vector4(1f, 0.5f, 0.85f, 1f),
                        _ => ImGui.GetStyle().Colors[(int)ImGuiCol.Text]
                    };
                    if (!sameRow[i] && line.Tone is AffixRules.InsightTone.Gain or AffixRules.InsightTone.Loss or AffixRules.InsightTone.Warning)
                        draw.AddLine(linePos - new Vector2(6, -2),
                            linePos + new Vector2(-6, ImGui.GetTextLineHeight() - 2),
                            ImGui.GetColorU32(colour), 2f);
                    ImGui.PushStyleColor(ImGuiCol.Text, colour);
                    ImGui.TextUnformatted(line.Text);
                    ImGui.PopStyleColor();
                }
                ImGui.PopTextWrapPos();
                var windowPos = ImGui.GetWindowPos();
                var windowSize = ImGui.GetWindowSize();
                if (windowSize.X > 20 && windowSize.Y > 20)
                    draw.AddRect(windowPos + new Vector2(4), windowPos + windowSize - new Vector2(4),
                        ImGui.GetColorU32(new Vector4(0.38f, 0.28f, 0.18f, 0.6f)), 2f);
                ImGui.EndTooltip();
            }
        }
        finally
        {
            ImGui.PopStyleVar(4);
            ImGui.PopStyleColor(4);
            ImGui.PopFont();
        }
    }

    private static bool Intersects(RectangleF a, RectangleF b) =>
        a.X < b.X + b.Width && a.X + a.Width > b.X && a.Y < b.Y + b.Height && a.Y + a.Height > b.Y;
}
