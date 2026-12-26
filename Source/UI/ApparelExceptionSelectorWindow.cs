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
    private List<ModEntry> filteredModsCache = new();
    private string cachedModSearch = string.Empty;
    private bool hasFilteredModsCache;
    private List<ThingDef> filteredApparelCache = new();
    private string cachedSelectedModPackageId = string.Empty;
    private string cachedApparelSearch = string.Empty;
    private ExceptionFilter cachedExceptionFilter;
    private ExceptionFilter exceptionFilter;
    private HashSet<string> cachedExceptionNames = new(StringComparer.OrdinalIgnoreCase);
    private bool hasExceptionNameCache;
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
        const float headingHeight = 22f;
        const float searchHeight = 30f;

        Widgets.Label(
            new Rect(inner.x, inner.y, inner.width, headingHeight),
            "LillyBodyTextureSelector_ApparelExceptionModFilter".Translate());

        Rect searchLabelRect = new(inner.x, inner.y + headingHeight, 58f, searchHeight);
        Widgets.Label(searchLabelRect, "LillyBodyTextureSelector_SearchLabel".Translate());
        Rect searchRect = new(
            searchLabelRect.xMax + 3f,
            searchLabelRect.y,
            inner.width - searchLabelRect.width - 3f,
            searchHeight);
        string previousSearch = modSearch;
        modSearch = Widgets.TextField(searchRect, modSearch);
        if (!string.Equals(previousSearch, modSearch, StringComparison.Ordinal))
            hasFilteredModsCache = false;

        EnsureFilteredModsCache();

        Rect listRect = new(
            inner.x,
            searchRect.yMax + 5f,
            inner.width,
            inner.height - headingHeight - searchHeight - 5f);
        const float rowHeight = 21f;
        int visibleCount = filteredModsCache.Count + 1;
        Rect viewRect = new(0f, 0f, listRect.width - 16f, visibleCount * rowHeight + 2f);

        Widgets.BeginScrollView(listRect, ref modScrollPosition, viewRect);
        Listing_Standard listing = new();
        listing.Begin(new Rect(0f, 0f, viewRect.width, viewRect.height));

        if (listing.SelectableDef(
            string.Format("{0} ({1})", "LillyBodyTextureSelector_AllMods".Translate(), apparelDefs.Count),
            string.IsNullOrEmpty(selectedModPackageId),
            null))
        {
            SelectMod(string.Empty);
        }

        foreach (ModEntry entry in filteredModsCache)
        {
            if (listing.SelectableDef(
                string.Format("{0} ({1})", entry.Name, entry.Count),
                string.Equals(selectedModPackageId, entry.PackageId, StringComparison.OrdinalIgnoreCase),
                null))
            {
                SelectMod(entry.PackageId);
            }
        }

        listing.End();
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.WordWrap = true;
        Widgets.EndScrollView();
    }

    private void EnsureFilteredModsCache()
    {
        if (hasFilteredModsCache
            && string.Equals(cachedModSearch, modSearch, StringComparison.OrdinalIgnoreCase))
            return;

        filteredModsCache = mods
            .Where(entry => string.IsNullOrEmpty(modSearch)
                || Contains(entry.Name, modSearch)
                || Contains(entry.PackageId, modSearch))
            .ToList();

        cachedModSearch = modSearch;
        hasFilteredModsCache = true;
        modScrollPosition = Vector2.zero;
    }

    private void SelectMod(string packageId)
    {
        if (string.Equals(selectedModPackageId, packageId, StringComparison.OrdinalIgnoreCase))
            return;

        selectedModPackageId = packageId;
        hasFilteredApparelCache = false;
        apparelScrollPosition = Vector2.zero;
    }

    private void DrawApparelPanel(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(8f);

        const float searchHeight = 30f;
        const float filterHeight = 25f;
        const float actionHeight = 32f;
        const float countHeight = 22f;
        const float rowGap = 4f;

        Rect searchLabelRect = new(inner.x, inner.y, 58f, searchHeight);
        Widgets.Label(searchLabelRect, "LillyBodyTextureSelector_SearchLabel".Translate());
        Rect searchRect = new(
            searchLabelRect.xMax + 3f,
            inner.y,
            inner.width - searchLabelRect.width - 3f,
            searchHeight);
        string previousSearch = apparelSearch;
        apparelSearch = Widgets.TextField(searchRect, apparelSearch);
        if (!string.Equals(previousSearch, apparelSearch, StringComparison.Ordinal))
            hasFilteredApparelCache = false;

        float filterY = searchRect.yMax + rowGap;
        float filterWidth = inner.width / 3f;
        if (Widgets.RadioButtonLabeled(
            new Rect(inner.x, filterY, filterWidth, filterHeight),
            "LillyBodyTextureSelector_ApparelExceptionFilterAll".Translate(),
            exceptionFilter == ExceptionFilter.All))
        {
            SetExceptionFilter(ExceptionFilter.All);
        }
        else if (Widgets.RadioButtonLabeled(
            new Rect(inner.x + filterWidth, filterY, filterWidth, filterHeight),
            "LillyBodyTextureSelector_ApparelExceptionFilterActive".Translate(),
            exceptionFilter == ExceptionFilter.Active))
        {
            SetExceptionFilter(ExceptionFilter.Active);
        }
        else if (Widgets.RadioButtonLabeled(
            new Rect(inner.x + filterWidth * 2f, filterY, filterWidth, filterHeight),
            "LillyBodyTextureSelector_ApparelExceptionFilterInactive".Translate(),
            exceptionFilter == ExceptionFilter.Inactive))
        {
            SetExceptionFilter(ExceptionFilter.Inactive);
        }

        EnsureFilteredApparelCache();

        float actionY = filterY + filterHeight + rowGap;
        float actionGap = 6f;
        float actionWidth = (inner.width - actionGap) * 0.5f;
        Rect selectVisibleRect = new(inner.x, actionY, actionWidth, actionHeight);
        Rect deselectVisibleRect = new(selectVisibleRect.xMax + actionGap, actionY, actionWidth, actionHeight);

        if (Widgets.ButtonText(
            selectVisibleRect,
            "LillyBodyTextureSelector_SelectVisibleApparel".Translate()))
        {
            ApplyExceptionToVisibleApparel(true);
        }
        TooltipHandler.TipRegion(
            selectVisibleRect,
            "LillyBodyTextureSelector_SelectVisibleApparelTooltip".Translate());

        if (Widgets.ButtonText(
            deselectVisibleRect,
            "LillyBodyTextureSelector_DeselectVisibleApparel".Translate()))
        {
            ApplyExceptionToVisibleApparel(false);
        }
        TooltipHandler.TipRegion(
            deselectVisibleRect,
            "LillyBodyTextureSelector_DeselectVisibleApparelTooltip".Translate());

        float countY = actionY + actionHeight + rowGap;
        Rect countRect = new(inner.x, countY, inner.width, countHeight);
        Widgets.Label(
            countRect,
            "LillyBodyTextureSelector_ApparelExceptionFilteredCount".Translate(
                filteredApparelCache.Count,
                cachedExceptionCount));

        Rect listRect = new(
            inner.x,
            countRect.yMax + rowGap,
            inner.width,
            inner.yMax - (countRect.yMax + rowGap));

        int columns = Mathf.Max(
            1,
            Mathf.FloorToInt((listRect.width - 16f + TileGap) / (TileWidth + TileGap)));
        int rows = Mathf.CeilToInt(filteredApparelCache.Count / (float)columns);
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
                if (index >= filteredApparelCache.Count)
                    break;

                Rect tileRect = new(
                    column * (TileWidth + TileGap),
                    row * (TileHeight + TileGap),
                    TileWidth,
                    TileHeight);
                DrawApparelTile(tileRect, filteredApparelCache[index]);
            }
        }

        Widgets.EndScrollView();
    }

    private void SetExceptionFilter(ExceptionFilter filter)
    {
        if (exceptionFilter == filter)
            return;

        exceptionFilter = filter;
        hasFilteredApparelCache = false;
        apparelScrollPosition = Vector2.zero;
    }

    private void EnsureFilteredApparelCache()
    {
        if (hasFilteredApparelCache
            && string.Equals(cachedSelectedModPackageId, selectedModPackageId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(cachedApparelSearch, apparelSearch, StringComparison.OrdinalIgnoreCase)
            && cachedExceptionFilter == exceptionFilter)
            return;

        filteredApparelCache = apparelDefs.Where(def =>
        {
            bool matchesMod = string.IsNullOrEmpty(selectedModPackageId)
                || string.Equals(GetModPackageId(def), selectedModPackageId, StringComparison.OrdinalIgnoreCase);
            if (!matchesMod)
                return false;

            bool matchesSearch = string.IsNullOrEmpty(apparelSearch)
                || Contains(def.defName, apparelSearch)
                || Contains(def.LabelCap.ToString(), apparelSearch)
                || Contains(GetModName(def), apparelSearch);
            if (!matchesSearch)
                return false;

            bool isExceptionActive = IsExceptionActive(def);
            return exceptionFilter switch
            {
                ExceptionFilter.Active => isExceptionActive,
                ExceptionFilter.Inactive => !isExceptionActive,
                _ => true
            };
        }).ToList();

        cachedExceptionCount = filteredApparelCache.Count(IsExceptionActive);
        cachedSelectedModPackageId = selectedModPackageId;
        cachedApparelSearch = apparelSearch;
        cachedExceptionFilter = exceptionFilter;
        hasFilteredApparelCache = true;
        apparelScrollPosition = Vector2.zero;
    }

    private void ApplyExceptionToVisibleApparel(bool active)
    {
        if (filteredApparelCache.Count == 0)
            return;

        string[] visibleDefNames = filteredApparelCache
            .Select(def => def.defName)
            .ToArray();

        if (mod.SetApparelExceptionsActive(visibleDefNames, active))
        {
            hasExceptionNameCache = false;
            hasFilteredApparelCache = false;
        }
    }

    private void EnsureExceptionNameCache()
    {
        if (hasExceptionNameCache)
            return;

        List<string> names = LillyBodyTextureSelectorMod.Settings?.ExcludedApparelDefNames;
        cachedExceptionNames = names == null
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(
                names.Where(name => !string.IsNullOrWhiteSpace(name)),
                StringComparer.OrdinalIgnoreCase);
        hasExceptionNameCache = true;
    }

    private bool IsExceptionActive(ThingDef apparelDef)
    {
        if (apparelDef == null || string.IsNullOrWhiteSpace(apparelDef.defName))
            return false;

        EnsureExceptionNameCache();
        return cachedExceptionNames.Contains(apparelDef.defName);
    }

    private void DrawApparelTile(Rect rect, ThingDef apparelDef)
    {
        bool active = IsExceptionActive(apparelDef);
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
            hasExceptionNameCache = false;
            hasFilteredApparelCache = false;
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

    private enum ExceptionFilter
    {
        All,
        Active,
        Inactive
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
