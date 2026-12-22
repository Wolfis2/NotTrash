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
    private readonly record struct Mark(Element Item, Element Panel, bool CheckItemVisibility, int Count, int ItemLevel, IReadOnlyList<string> Reasons);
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
    private readonly Stopwatch _scanClock = new();
    private readonly HashSet<string> _reportedMods = [];
    private List<Mark> _marks = [];
    private int? _activeWeaponSet;
    private DateTime _lastError;
    private IntPtr _toggleIcon;
    private bool _toggleMouseDown;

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
            _marks.Clear();
            _scanClock.Reset();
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
                _marks.Clear();
                _scanClock.Reset();
                return;
            }

            if (IsOpen(inventory) && inventory[2] is { Address: not 0 } grid)
                DrawToggle(grid.GetClientRect());
            if (!Settings.ShowStars) return;

            int? activeWeaponSet = IsOpen(inventory) ? GameController.Player?.GetComponent<Stats>()?.ActiveWeaponSetIndex : null;
            if (_activeWeaponSet != activeWeaponSet)
            {
                _activeWeaponSet = activeWeaponSet;
                _scanClock.Reset();
            }
            if (!_scanClock.IsRunning || _scanClock.ElapsedMilliseconds >= 400)
            {
                _scanClock.Restart();
                var marks = new List<Mark>();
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

            var hover = GameController.IngameState.UIHover;
            var tooltip = hover?.Tooltip;
            RectangleF? tooltipRect = IsOpen(tooltip) ? tooltip.GetClientRect() : null;
            foreach (var mark in _marks)
            {
                if (!IsOpen(mark.Panel) || mark.Item is not { Address: not 0 } ||
                    (mark.CheckItemVisibility && !IsOpen(mark.Item))) continue;
                var rect = mark.Item.GetClientRect();
                if (rect.Width < 8 || rect.Height < 8) continue;
                var starsRect = DrawStars(rect, mark.Count, mark.ItemLevel, tooltipRect);
                if (starsRect is { } badge && badge.Contains(Input.MousePosition) && GameController.Window.IsForeground() &&
                    !ImGui.GetIO().WantCaptureMouse)
                    DrawReasons(rect, tooltipRect, mark.Reasons);
            }
        }
        catch (Exception ex)
        {
            _marks.Clear();
            if (DateTime.UtcNow - _lastError > TimeSpan.FromSeconds(30))
            {
                _lastError = DateTime.UtcNow;
                LogError($"NotTrash: unable to read or draw items: {ex}");
            }
        }
    }

    private static bool IsOpen(Element element) => element is { Address: not 0, IsVisible: true };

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
        if (item is not { Address: not 0 } || !item.TryGetComponent<Mods>(out var mods) ||
            !mods.Identified || mods.ItemRarity is not (ItemRarity.Magic or ItemRarity.Rare)) return;
        var baseType = GameController.Files.BaseItemTypes.Translate(item.Path);
        var itemClass = baseType?.ClassName;
        if (string.IsNullOrEmpty(itemClass)) return;
        if (itemClass == "Jewel")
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
        foreach (var mod in mods.ExplicitMods ?? [])
        {
            if (mod == null) continue;
            try
            {
                var text = mod.Translation;
                if (text == null && _reportedMods.Add(mod.RawName ?? "<unknown>"))
                    LogMessage($"NotTrash: modifier translation unavailable: {mod.RawName ?? "<unknown>"}");
                affixes.Add(new AffixRules.Modifier(text, mod.ModRecord?.MinLevel ?? 0));
            }
            catch (Exception ex)
            {
                if (_reportedMods.Add(mod.RawName ?? "<unknown>"))
                    LogError($"NotTrash: could not read modifier {mod.RawName ?? "<unknown>"}: {ex.Message}");
            }
        }
        AffixRules.BaseStats? baseStats = null;
        if (itemClass is "Body Armour" or "Two Hand Sword")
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
        var evaluation = AffixRules.Evaluate(itemClass, mods.ItemRarity == ItemRarity.Magic, affixes, baseStats,
            mods.ItemLevel, mods.RequiredLevel, profile);
        if (evaluation.Stars > 0)
            marks.Add(new Mark(icon, panel, checkItemVisibility, evaluation.Stars, mods.ItemLevel, evaluation.Reasons));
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
                    ImGui.SetNextWindowPos(new Vector2(Math.Clamp(Input.MousePosition.X + 16, 0, Math.Max(0, screen.X - 220)),
                        Math.Clamp(Input.MousePosition.Y + 20, 0, Math.Max(0, screen.Y - 60))), ImGuiCond.Always);
                ImGui.SetTooltip(Settings.ShowStars ? "NotTrash: ON\nClick to hide stars." : "NotTrash: OFF\nClick to show stars.");
            }
        }
        ImGui.End();
        ImGui.PopStyleColor(3);
        ImGui.PopStyleVar(2);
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

    private static void DrawReasons(RectangleF item, RectangleF? gameTooltip, IReadOnlyList<string> reasons)
    {
        var screen = ImGui.GetIO().DisplaySize;
        float width = Math.Min(Math.Max(100, screen.X - 20), Math.Min(420, reasons.Prepend("Why this item?").Max(r => ImGui.CalcTextSize(r).X) + 32));
        float textWidth = Math.Max(1, width - 32);
        float lines = reasons.Sum(r => Math.Max(1, (int)Math.Ceiling(ImGui.CalcTextSize(r).X / textWidth)));
        float height = (lines + 2) * ImGui.GetTextLineHeightWithSpacing() + 24;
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
        if (position is not { } target) return;
        ImGui.SetNextWindowPos(target, ImGuiCond.Always);
        if (ImGui.BeginTooltip())
        {
            ImGui.PushTextWrapPos(width - 16);
            ImGui.TextUnformatted("Why this item?");
            ImGui.Separator();
            foreach (var reason in reasons) ImGui.TextUnformatted("- " + reason);
            ImGui.PopTextWrapPos();
            ImGui.EndTooltip();
        }
    }

    private static bool Intersects(RectangleF a, RectangleF b) =>
        a.X < b.X + b.Width && a.X + a.Width > b.X && a.Y < b.Y + b.Height && a.Y + a.Height > b.Y;
}
