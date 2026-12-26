using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BodyTextureSelector;

public sealed class BodyTypeSelectorWindow : Window
{
    private const float ModPanelWidth = 238f;
    private const float FooterHeight = 72f;
    private const float PanelGap = 12f;
    private const float TileWidth = 168f;
    private const float TileHeight = 194f;
    private const float TileGap = 10f;

    private readonly LillyBodyTextureSelectorMod mod;
    private readonly List<BodyTypeDef> bodyTypes;
    private readonly List<ModEntry> mods;
    private string selectedModPackageId = string.Empty;
    private string modSearch = string.Empty;
    private string bodySearch = string.Empty;
    private string pendingBodyTypeDefName;
    private BodyPreviewFacing previewFacing = BodyPreviewFacing.Front;
    private Vector2 modScrollPosition;
    private Vector2 bodyScrollPosition;

    public override Vector2 InitialSize => new(1120f, 760f);

    public BodyTypeSelectorWindow(LillyBodyTextureSelectorMod mod)
    {
        this.mod = mod;
        doCloseX = true;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = true;
        bodyTypes = DefDatabase<BodyTypeDef>.AllDefsListForReading
            .Where(def => def != null)
            .OrderBy(GetModName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.defName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        mods = bodyTypes
            .GroupBy(GetModPackageId)
            .Select(group => new ModEntry(group.Key, GetModName(group.First()), group.Count()))
            .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        pendingBodyTypeDefName = LillyBodyTextureSelectorMod.Settings?.SelectedBodyTypeDefName ?? string.Empty;
    }

    public override void DoWindowContents(Rect inRect)
    {
        const float headerHeight = 38f;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, headerHeight),
            "LillyBodyTextureSelector_WindowDescription".Translate());
        Rect contentRect = new(inRect.x, inRect.y + headerHeight, inRect.width,
            inRect.height - headerHeight - FooterHeight);
        Rect modRect = new(contentRect.x, contentRect.y, ModPanelWidth, contentRect.height);
        Rect bodyRect = new(modRect.xMax + PanelGap, contentRect.y,
            contentRect.width - ModPanelWidth - PanelGap, contentRect.height);
        DrawModPanel(modRect);
        DrawBodyPanel(bodyRect);
        DrawFooter(new Rect(inRect.x, inRect.yMax - FooterHeight, inRect.width, FooterHeight));
    }

    private void DrawModPanel(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(8f);
        Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f),
            "LillyBodyTextureSelector_ModFilter".Translate());
        Rect searchRect = new(inner.x, inner.y + 25f, inner.width, 30f);
        modSearch = Widgets.TextField(searchRect, modSearch);
        Rect listRect = new(inner.x, searchRect.yMax + 6f, inner.width, inner.height - 61f);
        const float rowHeight = 30f;
        int visibleCount = 1 + mods.Count(entry => string.IsNullOrEmpty(modSearch)
            || Contains(entry.Name, modSearch) || Contains(entry.PackageId, modSearch));
        Rect viewRect = new(0f, 0f, listRect.width - 16f, visibleCount * rowHeight);
        Widgets.BeginScrollView(listRect, ref modScrollPosition, viewRect);
        float y = 0f;
        DrawModButton(new Rect(0f, y, viewRect.width, rowHeight), string.Empty,
            "LillyBodyTextureSelector_AllMods".Translate().ToString(), bodyTypes.Count, ref y);
        foreach (ModEntry entry in mods)
        {
            if (!string.IsNullOrEmpty(modSearch) && !Contains(entry.Name, modSearch)
                && !Contains(entry.PackageId, modSearch))
                continue;
            DrawModButton(new Rect(0f, y, viewRect.width, rowHeight), entry.PackageId,
                entry.Name, entry.Count, ref y);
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

    private void DrawBodyPanel(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(8f);
        const float controlsHeight = 34f;
        Rect searchRect = new(inner.x, inner.y, inner.width - 196f, controlsHeight);
        bodySearch = Widgets.TextField(searchRect, bodySearch);
        Rect rotateRect = new(searchRect.xMax + 8f, inner.y, 188f, controlsHeight);
        if (Widgets.ButtonText(rotateRect,
            "LillyBodyTextureSelector_Rotate".Translate(GetFacingLabel())))
            previewFacing = (BodyPreviewFacing)(((int)previewFacing + 1) % 3);

        List<BodyTypeDef> filtered = bodyTypes.Where(def =>
            (string.IsNullOrEmpty(selectedModPackageId)
             || string.Equals(GetModPackageId(def), selectedModPackageId, StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrEmpty(bodySearch) || Contains(def.defName, bodySearch)
                || Contains(def.LabelCap.ToString(), bodySearch) || Contains(GetModName(def), bodySearch)))
            .ToList();
        Widgets.Label(new Rect(inner.x, inner.y + controlsHeight + 4f, inner.width, 22f),
            "LillyBodyTextureSelector_BodyCount".Translate(filtered.Count));
        Rect listRect = new(inner.x, inner.y + controlsHeight + 28f, inner.width,
            inner.height - controlsHeight - 28f);
        int columns = Mathf.Max(1, Mathf.FloorToInt((listRect.width - 16f + TileGap) / (TileWidth + TileGap)));
        int rows = Mathf.CeilToInt(filtered.Count / (float)columns);
        float viewHeight = Mathf.Max(listRect.height, rows * (TileHeight + TileGap));
        Rect viewRect = new(0f, 0f, listRect.width - 16f, viewHeight);
        Widgets.BeginScrollView(listRect, ref bodyScrollPosition, viewRect);
        for (int index = 0; index < filtered.Count; index++)
        {
            int column = index % columns;
            int row = index / columns;
            DrawBodyTile(new Rect(column * (TileWidth + TileGap), row * (TileHeight + TileGap),
                TileWidth, TileHeight), filtered[index]);
        }
        Widgets.EndScrollView();
    }

    private void DrawBodyTile(Rect rect, BodyTypeDef bodyType)
    {
        bool selected = string.Equals(pendingBodyTypeDefName, bodyType.defName,
            StringComparison.OrdinalIgnoreCase);
        Widgets.DrawBoxSolid(rect, selected
            ? new Color(0.24f, 0.31f, 0.39f, 1f)
            : new Color(0.12f, 0.13f, 0.15f, 1f));
        Rect previewRect = new(rect.x + 12f, rect.y + 8f, rect.width - 24f, 132f);
        Texture2D texture = BodyTypePreviewUtility.GetTexture(bodyType, previewFacing);
        if (texture != null)
            Widgets.DrawTextureFitted(previewRect, texture, 1f);
        else
            Widgets.Label(previewRect, "LillyBodyTextureSelector_MissingPreview".Translate());
        Text.Anchor = TextAnchor.MiddleCenter;
        Widgets.Label(new Rect(rect.x + 6f, previewRect.yMax + 2f, rect.width - 12f, 23f),
            bodyType.LabelCap.ToString());
        Text.Font = GameFont.Tiny;
        Widgets.Label(new Rect(rect.x + 6f, previewRect.yMax + 25f, rect.width - 12f, 18f),
            bodyType.defName);
        Widgets.Label(new Rect(rect.x + 6f, previewRect.yMax + 42f, rect.width - 12f, 17f),
            GetModName(bodyType));
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        if (selected) Widgets.DrawBox(rect, 2);
        if (Widgets.ButtonInvisible(rect)) pendingBodyTypeDefName = bodyType.defName;
    }

    private void DrawFooter(Rect rect)
    {
        Widgets.DrawLineHorizontal(rect.x, rect.y + 2f, rect.width);
        BodyTypeDef pending = string.IsNullOrEmpty(pendingBodyTypeDefName) ? null
            : DefDatabase<BodyTypeDef>.GetNamedSilentFail(pendingBodyTypeDefName);
        string pendingLabel = pending == null
            ? "LillyBodyTextureSelector_DefaultSelection".Translate().ToString()
            : string.Format("{0} ({1})", pending.LabelCap, pending.defName);
        Widgets.Label(new Rect(rect.x, rect.y + 12f, rect.width - 440f, 46f),
            "LillyBodyTextureSelector_SelectedBody".Translate(pendingLabel));
        const float buttonWidth = 132f;
        const float buttonGap = 8f;
        float x = rect.xMax - (buttonWidth * 3f + buttonGap * 2f);
        if (Widgets.ButtonText(new Rect(x, rect.y + 15f, buttonWidth, 34f),
            "LillyBodyTextureSelector_Reset".Translate()))
            pendingBodyTypeDefName = string.Empty;
        x += buttonWidth + buttonGap;
        if (Widgets.ButtonText(new Rect(x, rect.y + 15f, buttonWidth, 34f),
            "LillyBodyTextureSelector_Cancel".Translate()))
            Close();
        x += buttonWidth + buttonGap;
        if (Widgets.ButtonText(new Rect(x, rect.y + 15f, buttonWidth, 34f),
            "LillyBodyTextureSelector_Apply".Translate()))
        {
            mod.ApplySelection(pendingBodyTypeDefName);
            Close();
        }
    }

    private string GetFacingLabel()
    {
        return previewFacing switch
        {
            BodyPreviewFacing.Side => "LillyBodyTextureSelector_Side".Translate().ToString(),
            BodyPreviewFacing.Back => "LillyBodyTextureSelector_Back".Translate().ToString(),
            _ => "LillyBodyTextureSelector_Front".Translate().ToString()
        };
    }

    private static bool Contains(string source, string value)
    {
        return !string.IsNullOrEmpty(source)
            && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static string GetModPackageId(BodyTypeDef def)
    {
        return def.modContentPack?.PackageId ?? "ludeon.rimworld";
    }

    private static string GetModName(BodyTypeDef def)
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
