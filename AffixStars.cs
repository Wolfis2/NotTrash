using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using ExileCore2;
using ExileCore2.PoEMemory;
using ExileCore2.PoEMemory.Components;
using ExileCore2.PoEMemory.Elements.InventoryElements;
using ExileCore2.Shared.Enums;
using Hexa.NET.ImGui;
using RectangleF = ExileCore2.Shared.RectangleF;

namespace AffixStars;

public sealed class AffixStars : BaseSettingsPlugin<AffixStarsSettings>
{
    private readonly record struct Mark(NormalInventoryItem Item, Element Panel, int Count, int ItemLevel);
    private readonly Stopwatch _scanClock = new();
    private readonly HashSet<string> _reportedMods = [];
    private List<Mark> _marks = [];
    private DateTime _lastError;

    public override bool Initialise()
    {
        Name = "Affix Stars";
        CanUseMultiThreading = false;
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

            if (!_scanClock.IsRunning || _scanClock.ElapsedMilliseconds >= 400)
            {
                _scanClock.Restart();
                var marks = new List<Mark>();
                if (IsOpen(inventory))
                    AddItems(marks, inventory[InventoryIndex.PlayerInventory]?.VisibleInventoryItems, inventory);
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
                if (!IsOpen(mark.Panel) || mark.Item is not { Address: not 0 }) continue;
                var rect = mark.Item.GetClientRect();
                if (rect.Width < 8 || rect.Height < 8) continue;
                if (tooltipRect is { } tip && Intersects(rect, tip)) continue;
                DrawStars(rect, mark.Count, mark.ItemLevel);
            }
        }
        catch (Exception ex)
        {
            _marks.Clear();
            if (DateTime.UtcNow - _lastError > TimeSpan.FromSeconds(30))
            {
                _lastError = DateTime.UtcNow;
                LogError($"Affix Stars: unable to read or draw items: {ex}");
            }
        }
    }

    private static bool IsOpen(Element element) => element is { Address: not 0, IsVisible: true };

    private void AddItems(List<Mark> marks, IEnumerable<NormalInventoryItem> items, Element panel)
    {
        if (items == null) return;
        foreach (var icon in items)
        {
            var item = icon?.Item;
            if (item is not { Address: not 0 } || !item.TryGetComponent<Mods>(out var mods) ||
                !mods.Identified || mods.ItemRarity is not (ItemRarity.Magic or ItemRarity.Rare)) continue;
            var itemClass = GameController.Files.BaseItemTypes.Translate(item.Path)?.ClassName;
            if (string.IsNullOrEmpty(itemClass)) continue;
            var affixes = new List<AffixRules.Modifier>();
            foreach (var mod in mods.ExplicitMods ?? [])
            {
                if (mod == null) continue;
                try
                {
                    var text = mod.Translation;
                    if (text == null && _reportedMods.Add(mod.RawName ?? "<unknown>"))
                        LogMessage($"Affix Stars: modifier translation unavailable: {mod.RawName ?? "<unknown>"}");
                    affixes.Add(new AffixRules.Modifier(text, mod.ModRecord?.MinLevel ?? 0));
                }
                catch (Exception ex)
                {
                    if (_reportedMods.Add(mod.RawName ?? "<unknown>"))
                        LogError($"Affix Stars: could not read modifier {mod.RawName ?? "<unknown>"}: {ex.Message}");
                }
            }
            int score = AffixRules.Score(itemClass, mods.ItemRarity == ItemRarity.Magic, affixes);
            if (score > 0) marks.Add(new Mark(icon, panel, score, mods.ItemLevel));
        }
    }

    private void DrawToggle(RectangleF grid)
    {
        if (grid.Width < 20 || grid.Height < 20) return;
        var screen = ImGui.GetIO().DisplaySize;
        float height = Math.Clamp(grid.Height * 0.12f, 30, 50);
        float width = height * 3.8f;
        var pos = new Vector2(Math.Clamp(grid.X - width - 8, 0, Math.Max(0, screen.X - width)),
            Math.Clamp(grid.Y + 8, 0, Math.Max(0, screen.Y - height)));
        ImGui.SetNextWindowPos(pos, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 5f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1.5f);
        ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(0.85f, 0.60f, 0.25f, 1));
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.13f, 0.09f, 0.05f, 0.98f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(0.35f, 0.25f, 0.12f, 0.96f));
        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.88f, 0.57f, 1));
        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.AlwaysAutoResize |
                    ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing |
                    ImGuiWindowFlags.NoNav;
        if (ImGui.Begin("Affix Stars toggle###AffixStarsToggle", flags))
        {
            if (ImGui.Button(Settings.ShowStars ? "STARS  ON" : "STARS  OFF", new Vector2(width, height)))
            {
                Settings.ShowStars.Value = !Settings.ShowStars.Value;
                _scanClock.Reset();
                _SaveSettings();
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip("Show or hide Affix Stars. Open the ExCore menu to click.");
        }
        ImGui.End();
        ImGui.PopStyleColor(4);
        ImGui.PopStyleVar(3);
    }

    private void DrawStars(RectangleF rect, int count, int itemLevel)
    {
        float radius = Math.Min(Math.Clamp(rect.Width * 0.15f * Settings.StarScale.Value / 100f, 4f, 12f),
            Math.Min((rect.Width - 7) / (count * 2.3f), (rect.Height - 8) / 2));
        if (radius <= 0) return;
        float step = radius * 2.3f;
        float width = count * step + 5;
        float height = radius * 2 + 6;
        var topLeft = new Vector2(rect.X + rect.Width - width - 1, rect.Y + 1);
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
                draw.AddRectFilled(labelPos, labelPos + size + new Vector2(6, 3),
                    ImGui.GetColorU32(new Vector4(0.02f, 0.08f, 0.1f, 0.95f)), 3f);
                draw.AddText(labelPos + new Vector2(3, 1), ImGui.GetColorU32(new Vector4(0.35f, 0.96f, 1f, 1f)), label);
            }
        }
    }

    private static bool Intersects(RectangleF a, RectangleF b) =>
        a.X < b.X + b.Width && a.X + a.Width > b.X && a.Y < b.Y + b.Height && a.Y + a.Height > b.Y;
}
