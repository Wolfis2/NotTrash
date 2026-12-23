using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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
        IReadOnlyList<AffixRules.InsightLine> Reasons, string Title, int ComparisonStart = -1);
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
    private AffixRules.Attributes? _characterAttributes;
    private AffixRules.SkillBarKinds? _skillBarKinds;
    private IReadOnlyList<string> _skillBarNames;
    private bool _skillBarRead;
    private int? _characterLevel;
    private IReadOnlyList<AffixRules.ResistanceReading> _swapResistances;
    private int? _unreservedSpirit;
    private bool _spiritRead;
    private int? _activeWeaponSet;
    private DateTime _lastError;
    private IntPtr _toggleIcon;
    private bool _toggleMouseDown;
    private bool _comparisonAlt;
    private Vector2 _altAnchor;
    private Element _heldTooltip;
    private int _weaponSetScroll;
    private bool _altWeaponTarget;
    private Element _altWeaponItem;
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
        const string iconName = "AffixStarsToggle.png";
        if (Graphics.InitImage(iconName, Path.Combine(DirectoryFullName, "Images", iconName)))
            _toggleIcon = Graphics.GetTextureId(iconName);
        else
            LogError("NotTrash: unable to load the toggle icon; using a text button.");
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
                    _altWeaponTarget = false;
                    _altWeaponItem = null;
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
                _altWeaponTarget = false;
                _altWeaponItem = null;
                if (Settings.ShowHints) ReadWornState(activeWeaponSet);
                else
                {
                    _wornMods.Clear();
                    _emptySlots.Clear();
                    _wornRequirements.Clear();
                    _characterAttributes = null;
                    _skillBarKinds = null;
                    _skillBarNames = null;
                    _skillBarRead = false;
                    _characterLevel = null;
                }
                if (IsOpen(inventory))
                {
                    AddItems(marks, inventory[InventoryIndex.PlayerInventory]?.VisibleInventoryItems, inventory);
                    AddEquippedItems(marks, ui, activeWeaponSet);
                }
                if (Settings.ShowStash)
                {
                    if (IsOpen(stash)) AddItems(marks, stash.VisibleStash?.VisibleInventoryItems, stash);
                    if (IsOpen(guild)) AddItems(marks, guild.VisibleStash?.VisibleInventoryItems, guild);
                }
                _marks = marks;
            }

            UpdateWheelListener(altCompare && _altWeaponTarget && _altWeaponItem is { Address: not 0 } &&
                _altWeaponItem.GetClientRect().Contains(Input.MousePosition) &&
                GameController.Window.IsForeground() && !ImGui.GetIO().WantCaptureMouse);
            RectangleF? tooltipRect = VisibleTooltipRect(altCompare);
            foreach (var mark in _marks)
            {
                if (!IsOpen(mark.Panel) || mark.Item is not { Address: not 0 } ||
                    (mark.CheckItemVisibility && !IsOpen(mark.Item))) continue;
                var rect = mark.Item.GetClientRect();
                if (rect.Width < 8 || rect.Height < 8) continue;
                var starsRect = mark.Count > 0 ? DrawStars(rect, mark.Count, mark.ItemLevel, tooltipRect) : null;
                bool hovered = (starsRect is { } badge && badge.Contains(Input.MousePosition)) ||
                               (altCompare && rect.Contains(_altAnchor));
                if (hovered && GameController.Window.IsForeground() && !ImGui.GetIO().WantCaptureMouse)
                {
                    bool comparing = altCompare && rect.Contains(_altAnchor) && mark.ComparisonStart >= 0;
                    var reasons = comparing ? mark.Reasons.Skip(mark.ComparisonStart).ToArray()
                        : Settings.AltCompare && mark.ComparisonStart >= 0
                            ? mark.Reasons.Take(mark.ComparisonStart).ToArray() : mark.Reasons;
                    DrawReasons(rect, tooltipRect, reasons, comparing ? "Compare with equipped" : mark.Title);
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
        _characterAttributes = null;
        _skillBarKinds = null;
        _skillBarNames = null;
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
        bool inactiveResistanceNote = false;
        foreach (var plan in AffixRules.WeaponSwapPlans(itemClass, main, offhand))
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
                !(plan.RemoveOffhand && r.Slot == offSlot.ToString()));
            if (TryReadRequirements(item, out var candidateRequirements))
                requirements = requirements.Append(new AffixRules.GearRequirement("<candidate>", "new item", candidateRequirements));
            reasons.AddRange(AffixRules.SwapSection(plan.Label, "", oldMods, candidateMods,
                readings, active ? _unreservedSpirit : null, active ? _characterAttributes : null, requirements,
                showResistances));
            reasons.AddRange(AffixRules.SkillBarGainHints(oldMods, candidateMods, ReadSkillBarKinds())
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
        var requirements = _wornRequirements.AsEnumerable();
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
                reasons.AddRange(AffixRules.SwapSection(label, slot.ToString(), worn, candidateMods,
                    _swapResistances, _unreservedSpirit, _characterAttributes, requirements,
                    emptySlot: _emptySlots.Contains(slot)));
                reasons.AddRange(AffixRules.SkillBarGainHints(worn, candidateMods, ReadSkillBarKinds())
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
            _altWeaponTarget = true;
            _altWeaponItem = icon;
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
            else if (baseType.BaseName is not ("Ruby" or "Emerald" or "Sapphire" or "Diamond"))
                return;
        }
        var affixes = new List<AffixRules.Modifier>();
        var affixSides = new List<AffixRules.CraftAffix?>();
        foreach (var mod in mods.ExplicitMods ?? [])
        {
            if (mod == null)
            {
                affixSides.Add(null);
                continue;
            }
            try
            {
                var text = ReadModTranslation(mod);
                if (text == null && _reportedMods.Add(mod.RawName ?? "<unknown>"))
                    LogMessage($"NotTrash: modifier translation unavailable: {mod.RawName ?? "<unknown>"}");
                var record = mod.ModRecord;
                affixes.Add(new AffixRules.Modifier(text, record?.MinLevel ?? 0));
                affixSides.Add(record?.AffixType switch
                {
                    ModType.Prefix => AffixRules.CraftAffix.Prefix,
                    ModType.Suffix => AffixRules.CraftAffix.Suffix,
                    _ => null
                });
            }
            catch (Exception ex)
            {
                affixSides.Add(null);
                if (_reportedMods.Add(mod.RawName ?? "<unknown>"))
                    LogError($"NotTrash: could not read modifier {mod.RawName ?? "<unknown>"}: {ex.Message}");
            }
        }
        AffixRules.BaseStats? baseStats = null;
        if (mods.ItemRarity != ItemRarity.Unique && itemClass is ("Body Armour" or "Two Hand Sword"))
        {
            int? quality = item.TryGetComponent<Quality>(out var q) ? q.ItemQuality : null;
            int armour = item.TryGetComponent<Armour>(out var a) ? a.ArmourScore : 0;
            item.TryGetComponent<Weapon>(out var weapon);
            if (quality == null && _reportedMods.Add("<missing quality>"))
                LogMessage("NotTrash: quality component unavailable; armour and physical DPS estimates may be skipped.");
            if (itemClass == "Body Armour" && armour <= 0 && _reportedMods.Add("<missing armour>"))
                LogMessage("NotTrash: body armour base defence unavailable; armour estimates may be skipped.");
            if (itemClass == "Two Hand Sword" && (weapon == null || weapon.DamageMin <= 0 || weapon.AttackTime <= 0) &&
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
        bool magic = mods.ItemRarity == ItemRarity.Magic;
        bool? canCraft = null;
        if (magic && itemClass == "Boots")
            canCraft = mods.IsMirrored ? false : item.TryGetComponent<Base>(out var itemBase)
                ? !itemBase.isCorrupted : null;
        var evaluation = mods.ItemRarity == ItemRarity.Unique
            ? Settings.ShowUniques ? AffixRules.EvaluateUnique(mods.UniqueName, itemClass, affixes) : new AffixRules.Evaluation(0, [])
            : AffixRules.Evaluate(itemClass, magic, affixes, baseStats, mods.ItemLevel, mods.RequiredLevel, profile,
                canCraft, affixSides);
        if (evaluation.Stars > 0)
        {
            var reasons = evaluation.Reasons
                .Where(reason => Settings.ShowHints || !reason.StartsWith("Builds:", StringComparison.Ordinal))
                .Select(reason => new AffixRules.InsightLine(reason))
                .ToList();
            if (Settings.ShowHints && mods.ItemRarity != ItemRarity.Unique)
            {
                if (!magic || itemClass != "Boots")
                    canCraft = mods.IsMirrored ? false : item.TryGetComponent<Base>(out var itemBase)
                        ? !itemBase.isCorrupted : null;
                reasons.AddRange(AffixRules.ItemHints(itemClass, magic, affixes, canCraft, mods.ItemLevel)
                    .Select(text => new AffixRules.InsightLine(text)));
                if (itemClass is "Amulet" or "Two Hand Sword" or "Bow" or "Crossbow" or "Dagger")
                    reasons.AddRange(AffixRules.SkillBarHints(affixes, ReadSkillBarKinds())
                        .Select(text => new AffixRules.InsightLine(text)));
                if (canCraft == true && itemClass is not ("Jewel" or "Time-Lost Jewel"))
                    reasons.AddRange(AffixRules.CraftAffixOverview(magic, affixSides)
                        .Select(text => new AffixRules.InsightLine(text)));
                reasons.Add(new("Price-check: compare the base, item level and relevant rolls."));
            }
            if (Settings.ShowHints && itemClass == "Jewel" && IsNamedUnique(mods, "Prism of Belief"))
            {
                ReadSkillBarKinds();
                reasons.AddRange(AffixRules.PrismSkillBarHints(affixes, _skillBarNames)
                    .Select(text => new AffixRules.InsightLine(text)));
            }
            int comparisonStart = -1;
            if (Settings.ShowHints && !checkItemVisibility &&
                (ComparisonSlots(itemClass).Length > 0 || AffixRules.IsWeaponComparisonClass(itemClass)))
            {
                comparisonStart = reasons.Count;
                if (!AddSwapWarnings(reasons, itemClass, item, mods))
                    reasons.Add(new("Comparison unavailable; check equipped gear and item translations.", AffixRules.InsightTone.Warning));
            }
            if (Settings.ShowHints && checkItemVisibility && _characterAttributes is { } character &&
                TryReadRequirements(item, out var req) && (req.Strength > 0 || req.Dexterity > 0 || req.Intelligence > 0))
                reasons.Add(new($"Requirements S/D/I: {req.Strength}/{req.Dexterity}/{req.Intelligence}; current: {character.Strength}/{character.Dexterity}/{character.Intelligence}."));
            marks.Add(new Mark(icon, panel, checkItemVisibility, evaluation.Stars, mods.ItemLevel, reasons, "Why this item?", comparisonStart));
        }
        else if (altTarget)
        {
            var reasons = new List<AffixRules.InsightLine>();
            int comparisonStart = -1;
            if (checkItemVisibility)
            {
                if (_characterAttributes is not { } character || !TryReadRequirements(item, out var req) ||
                    (req.Strength == 0 && req.Dexterity == 0 && req.Intelligence == 0)) return;
                reasons.Add(new($"Requirements S/D/I: {req.Strength}/{req.Dexterity}/{req.Intelligence}; current: {character.Strength}/{character.Dexterity}/{character.Intelligence}."));
            }
            else
            {
                if (itemClass == "Jewel" && IsNamedUnique(mods, "Prism of Belief"))
                {
                    reasons.Add(new("Unstarred jewel; this is not a price or upgrade rating."));
                    ReadSkillBarKinds();
                    var skillHints = AffixRules.PrismSkillBarHints(affixes, _skillBarNames);
                    if (skillHints.Count > 0) reasons.AddRange(skillHints.Select(text => new AffixRules.InsightLine(text)));
                    else reasons.Add(new("Named skill or skill-bar match unavailable; check the exact skill in game."));
                    reasons.Add(new("Price-check the exact skill, level roll and current league."));
                }
                else
                {
                    if (ComparisonSlots(itemClass).Length == 0 && !AffixRules.IsWeaponComparisonClass(itemClass)) return;
                    comparisonStart = reasons.Count;
                    if (!AddSwapWarnings(reasons, itemClass, item, mods))
                        reasons.Add(new("Comparison unavailable; check equipped gear and item translations.", AffixRules.InsightTone.Warning));
                }
            }
            if (_reportedMods.Add("<alt comparison item>"))
                LogMessage($"NotTrash: prepared an Alt-hover comparison for {itemClass}.");
            string title = checkItemVisibility ? "Equipped item" : itemClass == "Jewel" ? "Jewel skill check" : "Compare with equipped";
            marks.Add(new Mark(icon, panel, checkItemVisibility, 0, mods.ItemLevel, reasons, title, comparisonStart));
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
            var tint = Settings.ShowStars ? Vector4.One : new Vector4(0.45f, 0.45f, 0.45f, 0.65f);
            bool clicked = _toggleIcon != IntPtr.Zero
                ? ImGui.ImageButton("##AffixStarsIcon", new ImTextureRef { TexID = _toggleIcon }, new Vector2(size), Vector2.Zero, Vector2.One, Vector4.Zero, tint)
                : ImGui.Button(Settings.ShowStars ? "ON" : "OFF", new Vector2(size));
            if (clicked || directClick)
            {
                Settings.ShowStars.Value = !Settings.ShowStars.Value;
                _scanClock.Reset();
                _SaveSettings();
            }
            bool imguiHovered = ImGui.IsItemHovered();
            if (imguiHovered || (hovered && GameController.Window.IsForeground() && !ImGui.GetIO().WantCaptureMouse))
            {
                if (!imguiHovered)
                    ImGui.SetNextWindowPos(new Vector2(Math.Clamp(Input.MousePosition.X + 16, 0, Math.Max(0, screen.X - 380)),
                        Math.Clamp(Input.MousePosition.Y + 20, 0, Math.Max(0, screen.Y - 290))), ImGuiCond.Always);
                if (ImGui.BeginTooltip())
                {
                    ImGui.PushFont(ImGui.GetFont(), ImGui.GetFontSize() * 1.25f);
                    ImGui.PushTextWrapPos(380);
                    ImGui.TextUnformatted(Settings.ShowStars ? "NotTrash: ON - click to hide stars." : "NotTrash: OFF - click to show stars.");
                    if (Settings.ShowHints)
                    {
                        ImGui.Separator();
                        foreach (var line in ReadResistanceHints()) ImGui.TextUnformatted(line);
                        foreach (var line in ReadEmptyGearHints()) ImGui.TextUnformatted(line);
                    }
                    ImGui.PopTextWrapPos();
                    ImGui.PopFont();
                    ImGui.EndTooltip();
                }
            }
        }
        ImGui.End();
        ImGui.PopStyleColor(3);
        ImGui.PopStyleVar(2);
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
        return
        [
            new("Fire", Read(GameStat.FireDamageResistancePct), Read(GameStat.MaximumFireDamageResistancePct), Read(GameStat.UncappedFireDamageResistancePct)),
            new("Cold", Read(GameStat.ColdDamageResistancePct), Read(GameStat.MaximumColdDamageResistancePct), Read(GameStat.UncappedColdDamageResistancePct)),
            new("Lightning", Read(GameStat.LightningDamageResistancePct), Read(GameStat.MaximumLightningDamageResistancePct), Read(GameStat.UncappedLightningDamageResistancePct)),
            new("Chaos", Read(GameStat.ChaosDamageResistancePct), Read(GameStat.MaximumChaosDamageResistancePct), Read(GameStat.UncappedChaosDamageResistancePct))
        ];
    }

    private RectangleF? DrawStars(RectangleF rect, int count, int itemLevel, RectangleF? tooltipRect)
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
        draw.AddRectFilled(topLeft, topLeft + new Vector2(width, height), ImGui.GetColorU32(new Vector4(0.025f, 0.015f, 0.01f, 0.96f)), height / 2);
        bool highItemLevel = itemLevel >= 83;
        var border = highItemLevel
            ? new Vector4(0.20f, 0.90f, 1f, 1f)
            : new Vector4(1f, 0.32f + 0.35f * pulse, 0.08f, 0.95f);
        draw.AddRect(topLeft, topLeft + new Vector2(width, height), ImGui.GetColorU32(border), height / 2);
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
            if (size.X + 6 <= rect.Width && size.Y + height + 5 <= rect.Height)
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

    private static void DrawReasons(RectangleF item, RectangleF? gameTooltip, IReadOnlyList<AffixRules.InsightLine> reasons, string title)
    {
        ImGui.PushFont(ImGui.GetFont(), Math.Max(15f, ImGui.GetFontSize() * 1.25f));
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
                Math.Min(480, potentialRows.Prepend(title).Max(r => ImGui.CalcTextSize(r).X) + 32));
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
            var positions = new[]
            {
                new Vector2(item.Right + 8, item.Y),
                new Vector2(item.X - width - 8, item.Y),
                new Vector2(item.X, item.Y + item.Height + 8),
                new Vector2(item.X, item.Y - height - 8),
                Vector2.Zero,
                new Vector2(screen.X - width, 0),
                new Vector2(0, screen.Y - height),
                new Vector2(screen.X - width, screen.Y - height)
            };
            Vector2? position = null;
            foreach (var candidate in positions)
            {
                var clamped = new Vector2(Math.Clamp(candidate.X, 0, Math.Max(0, screen.X - width)),
                    Math.Clamp(candidate.Y, 0, Math.Max(0, screen.Y - height)));
                var bounds = new RectangleF(clamped.X, clamped.Y, width, height);
                if (Intersects(bounds, item) || (gameTooltip is { } tip && Intersects(bounds, tip))) continue;
                position = clamped;
                break;
            }
            var target = position ?? new Vector2(Math.Max(0, screen.X - width), 0);
            ImGui.SetNextWindowPos(target, ImGuiCond.Always);
            if (ImGui.BeginTooltip())
            {
                ImGui.PushTextWrapPos(width - 16);
                ImGui.TextUnformatted(title);
                ImGui.Separator();
                for (int i = 0; i < reasons.Count; i++)
                {
                    var line = reasons[i];
                    if (i > 0 && line.Tone == AffixRules.InsightTone.Heading) ImGui.Separator();
                    if (sameRow[i]) ImGui.SameLine(0, 16);
                    var colour = line.Tone switch
                    {
                        AffixRules.InsightTone.Heading => new Vector4(1f, 0.8f, 0.42f, 1f),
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
                    ImGui.PushStyleColor(ImGuiCol.Text, colour);
                    ImGui.TextUnformatted(line.Text);
                    ImGui.PopStyleColor();
                }
                ImGui.PopTextWrapPos();
                ImGui.EndTooltip();
            }
        }
        finally
        {
            ImGui.PopFont();
        }
    }

    private static bool Intersects(RectangleF a, RectangleF b) =>
        a.X < b.X + b.Width && a.X + a.Width > b.X && a.Y < b.Y + b.Height && a.Y + a.Height > b.Y;
}
