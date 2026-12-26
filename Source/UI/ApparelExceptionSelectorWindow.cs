using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BodyTextureSelector;

public sealed class ApparelExceptionSelectorWindow : Window
{
    private const float ModPanelWidth = 248f;
    private const float PanelGap = 12f;
    private const float TileWidth = 138f;
    private const float TileHeight = 148f;
    private const float TileGap = 8f;

    private readonly LillyBodyTextureSelectorMod mod;
    private readonly List<ThingDef> apparelDefs;
    private readonly List<ModEntry> mods;
    private string selectedModPackageId = string.Empty;
    private string modSearch = string.Empty;
    private string apparelSearch = string.Empty;
    private Vector2 modScrollPosition;
    private Vector2 apparelScrollPosition;
    private List<ThingDef> filteredApparelCache = new();
    private string cachedSelectedModPackageId = string.Empty;
    private string cachedModSearch = string.Empty;
    private string cachedApparelSearch = string.Empty;
    private int cachedExceptionCount;
    private bool hasFilteredApparelCache;

    public override Vector2 InitialSize => new(1160f, 790f);

    public ApparelExceptionSelectorWindow(LillyBodyTextureSelectorMod mod)
    {
        this.mod = mod;
        doCloseX = true;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = true;

        apparelDefs = DefDatabase<ThingDef>.AllDefsListForReading
            .Where(def => def?.apparel != null)
            .OrderBy(GetModName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.defName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        mods = apparelDefs
            .GroupBy(GetModPackageId)
            .Select(group => new ModEntry(group.Key, GetModName(group.First()), group.Count()))
            .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public override void DoWindowContents(Rect inRect)
    {
        const float headerHeight = 42f;
        const float footerHeight = 34f;

        Widgets.Label(
            new Rect(inRect.x, inRect.y, inRect.width, headerHeight),
            "LillyBodyTextureSelector_ApparelExceptionWindowDescription".Translate());

        Rect contentRect = new(
            inRect.x,
            inRect.y + headerHeight,
            inRect.width,
            inRect.height - headerHeight - footerHeight);
        Rect modRect = new(contentRect.x, contentRect.y, ModPanelWidth, contentRect.height);
        Rect apparelRect = new(
            modRect.xMax + PanelGap,
            contentRect.y,
            contentRect.width - ModPanelWidth - PanelGap,
            contentRect.height);

        DrawModPanel(modRect);
        DrawApparelPanel(apparelRect);

        Rect footerRect = new(inRect.x, inRect.yMax - footerHeight, inRect.width, footerHeight);
        Widgets.DrawLineHorizontal(footerRect.x, footerRect.y + 2f, footerRect.width);
        int activeCount = LillyBodyTextureSelectorMod.Settings?.ExcludedApparelDefNames?.Count ?? 0;
        Widgets.Label(
            new Rect(footerRect.x, footerRect.y + 8f, footerRect.width, 24f),
            "LillyBodyTextureSelector_ApparelExceptionCount".Translate(activeCount));
    }

    private void DrawModPanel(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(8f);
        Widgets.Label(
            new Rect(inner.x, inner.y, inner.width, 24f),
            "LillyBodyTextureSelector_ApparelExceptionModFilter".Translate());

        Rect searchRect = new(inner.x, inner.y + 25f, inner.width, 30f);
        modSearch = Widgets.TextField(searchRect, modSearch);

        Rect listRect = new(
            inner.x,
            searchRect.yMax + 6f,
            inner.width,
            inner.height - 61f);
        const float rowHeight = 32f;
        int visibleCount = 1 + mods.Count(entry =>
            string.IsNullOrEmpty(modSearch)
            || Contains(entry.Name, modSearch)
            || Contains(entry.PackageId, modSearch));
        Rect viewRect = new(0f, 0f, listRect.width - 16f, visibleCount * rowHeight);

        Widgets.BeginScrollView(listRect, ref modScrollPosition, viewRect);
        float y = 0f;
        DrawModButton(
            new Rect(0f, y, viewRect.width, rowHeight),
            string.Empty,
            "LillyBodyTextureSelector_AllMods".Translate().ToString(),
            apparelDefs.Count,
            ref y);

        foreach (ModEntry entry in mods)
        {
            if (!string.IsNullOrEmpty(modSearch)
                && !Contains(entry.Name, modSearch)
                && !Contains(entry.PackageId, modSearch))
                continue;

            DrawModButton(
                new Rect(0f, y, viewRect.width, rowHeight),
                entry.PackageId,
                entry.Name,
                entry.Count,
                ref y);
        }

        Widgets.EndScrollView();
    }

    private void DrawModButton(Rect rect, string packageId, string label, int count, ref float y)
    {
        if (string.Equals(selectedModPackageId, packageId, StringComparison.OrdinalIgnoreCase))
            Widgets.DrawHighlightSelected(rect);

        if (Widgets.ButtonText(rect, string.Format("{0} ({1})", label, count)))
            selectedModPackageId = packageId;

        y = rect.yMax + 1f;
    }

    private void DrawApparelPanel(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(8f);
        const float controlsHeight = 34f;

        Rect searchLabel = new(inner.x, inner.y, 128f, controlsHeight);
        Widgets.Label(searchLabel, "LillyBodyTextureSelector_ApparelExceptionSearch".Translate());

        Rect searchRect = new(
            searchLabel.xMax + 4f,
            inner.y,
            inner.width - searchLabel.width - 4f,
            controlsHeight);
        apparelSearch = Widgets.TextField(searchRect, apparelSearch);

        EnsureFilteredApparelCache();
        List<ThingDef> filtered = filteredApparelCache;
        int activeCount = cachedExceptionCount;
        Rect countRect = new(inner.x, inner.y + controlsHeight + 3f, inner.width, 22f);
        Widgets.Label(
            countRect,
            "LillyBodyTextureSelector_ApparelExceptionFilteredCount".Translate(filtered.Count, activeCount));

        Rect listRect = new(
            inner.x,
            countRect.yMax + 3f,
            inner.width,
            inner.height - controlsHeight - 31f);

        int columns = Mathf.Max(
            1,
            Mathf.FloorToInt((listRect.width - 16f + TileGap) / (TileWidth + TileGap)));
        int rows = Mathf.CeilToInt(filtered.Count / (float)columns);
        float viewHeight = Mathf.Max(listRect.height, rows * (TileHeight + TileGap));
        Rect viewRect = new(0f, 0f, listRect.width - 16f, viewHeight);

        Widgets.BeginScrollView(listRect, ref apparelScrollPosition, viewRect);

        // Only draw tiles in the visible scroll rows. Def lists can contain
        // hundreds or thousands of apparel entries across large mod lists.
        int firstVisibleRow = Mathf.Max(
            0,
            Mathf.FloorToInt(apparelScrollPosition.y / (TileHeight + TileGap)));
        int lastVisibleRow = Mathf.Min(
            rows - 1,
            Mathf.CeilToInt((apparelScrollPosition.y + listRect.height) / (TileHeight + TileGap)));

        for (int row = firstVisibleRow; row <= lastVisibleRow; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                int index = row * columns + column;
                if (index >= filtered.Count)
                    break;

                Rect tileRect = new(
                    column * (TileWidth + TileGap),
                    row * (TileHeight + TileGap),
                    TileWidth,
                    TileHeight);
                DrawApparelTile(tileRect, filtered[index]);
            }
        }

        Widgets.EndScrollView();
    }

    private void EnsureFilteredApparelCache()
    {
        if (hasFilteredApparelCache
            && string.Equals(cachedSelectedModPackageId, selectedModPackageId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(cachedModSearch, modSearch, StringComparison.OrdinalIgnoreCase)
            && string.Equals(cachedApparelSearch, apparelSearch, StringComparison.OrdinalIgnoreCase))
            return;

        filteredApparelCache = apparelDefs.Where(def =>
            (string.IsNullOrEmpty(selectedModPackageId)
                || string.Equals(
                    GetModPackageId(def),
                    selectedModPackageId,
                    StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrEmpty(apparelSearch)
                || Contains(def.defName, apparelSearch)
                || Contains(def.LabelCap.ToString(), apparelSearch)
                || Contains(GetModName(def), apparelSearch)))
            .ToList();

        cachedExceptionCount = filteredApparelCache.Count(ApparelTextureFallbackUtility.IsApparelExcluded);
        cachedSelectedModPackageId = selectedModPackageId;
        cachedModSearch = modSearch;
        cachedApparelSearch = apparelSearch;
        hasFilteredApparelCache = true;
        apparelScrollPosition = Vector2.zero;
    }

    private void DrawApparelTile(Rect rect, ThingDef apparelDef)
    {
        bool active = ApparelTextureFallbackUtility.IsApparelExcluded(apparelDef);
        Widgets.DrawBoxSolid(
            rect,
            active
                ? new Color(0.16f, 0.28f, 0.20f, 1f)
                : new Color(0.12f, 0.13f, 0.15f, 1f));

        Rect iconRect = new(rect.x + 13f, rect.y + 8f, rect.width - 26f, 94f);
        Widgets.ThingIcon(iconRect, apparelDef);

        if (active)
            Widgets.DrawBox(rect, 2);

        Text.Anchor = TextAnchor.MiddleCenter;
        Text.Font = GameFont.Tiny;
        Rect labelRect = new(rect.x + 5f, iconRect.yMax + 2f, rect.width - 10f, 22f);
        Widgets.Label(labelRect, apparelDef.LabelCap.ToString());

        Rect defNameRect = new(rect.x + 5f, labelRect.yMax, rect.width - 10f, 18f);
        Widgets.Label(defNameRect, apparelDef.defName);

        Rect statusRect = new(
            rect.x + 6f,
            rect.yMax - 22f,
            rect.width - 12f,
            17f);
        if (active)
        {
            Widgets.DrawBoxSolid(statusRect, new Color(0.20f, 0.52f, 0.31f, 1f));
            Widgets.Label(statusRect, "LillyBodyTextureSelector_ApparelExceptionActive".Translate());
        }
        else
        {
            Widgets.Label(statusRect, "LillyBodyTextureSelector_ApparelExceptionInactive".Translate());
        }

        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        TooltipHandler.TipRegion(
            rect,
            string.Format(
                "{0}\n{1}\n{2}",
                apparelDef.LabelCap,
                apparelDef.defName,
                "LillyBodyTextureSelector_ApparelExceptionToggleTooltip".Translate()));

        if (Widgets.ButtonInvisible(rect))
        {
            mod.SetApparelExceptionActive(apparelDef.defName, !active);
            cachedExceptionCount += active ? -1 : 1;
        }
    }

    private static bool Contains(string source, string value)
    {
        return !string.IsNullOrEmpty(source)
            && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string GetModPackageId(ThingDef def)
    {
        return def.modContentPack?.PackageId ?? "ludeon.rimworld";
    }

    private static string GetModName(ThingDef def)
    {
        return def.modContentPack?.Name ?? "Core";
    }

    private sealed class ModEntry
    {
        public string PackageId { get; }
        public string Name { get; }
        public int Count { get; }

        public ModEntry(string packageId, string name, int count)
        {
            PackageId = packageId;
            Name = name;
            Count = count;
        }
    }
}
