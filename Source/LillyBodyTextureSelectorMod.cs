using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BodyTextureSelector;

public sealed class LillyBodyTextureSelectorMod : Mod
{
    public const string PackageId = "Lilly.BodyTextureSelector";
    public static LillyBodyTextureSelectorMod Instance { get; private set; }
    public static LillyBodyTextureSelectorSettings Settings { get; private set; }

    private Vector2 apparelFallbackScrollPosition;

    public static BodyTypeDef SelectedBodyType
    {
        get
        {
            string defName = Settings?.SelectedBodyTypeDefName;
            return string.IsNullOrEmpty(defName) ? null : DefDatabase<BodyTypeDef>.GetNamedSilentFail(defName);
        }
    }

    public LillyBodyTextureSelectorMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<LillyBodyTextureSelectorSettings>();
        Settings.ApparelBodyTypeFallbackDefNames ??= new List<string>();
        new Harmony(PackageId).PatchAll(Assembly.GetExecutingAssembly());
    }

    public override string SettingsCategory() => Content.Name;

    public override void DoSettingsWindowContents(Rect inRect)
    {
        bool settingsChanged = false;
        const float descriptionHeight = 38f;
        const float selectionRowHeight = 32f;
        const float selectedFirstHeight = 28f;
        const float headerHeight = 28f;
        const float footerHeight = 58f;

        float y = inRect.y;
        Widgets.Label(new Rect(inRect.x, y, inRect.width, descriptionHeight),
            "LillyBodyTextureSelector_SettingsDescription".Translate());
        y += descriptionHeight + 2f;

        BodyTypeDef selected = SelectedBodyType;
        string selectedLabel = selected == null
            ? (string.IsNullOrEmpty(Settings.SelectedBodyTypeDefName)
                ? "LillyBodyTextureSelector_DefaultSelection".Translate().ToString()
                : "LillyBodyTextureSelector_MissingSelection".Translate(Settings.SelectedBodyTypeDefName).ToString())
            : string.Format("{0} ({1})", selected.LabelCap, selected.defName);

        float openButtonWidth = Mathf.Min(220f, inRect.width * 0.38f);
        Rect currentSelectionRect = new(inRect.x, y, inRect.width - openButtonWidth - 8f, selectionRowHeight);
        Widgets.Label(currentSelectionRect, "LillyBodyTextureSelector_CurrentSelection".Translate(selectedLabel));

        Rect openButtonRect = new(currentSelectionRect.xMax + 8f, y, openButtonWidth, selectionRowHeight);
        if (Widgets.ButtonText(openButtonRect, "LillyBodyTextureSelector_OpenSelector".Translate()))
            Find.WindowStack.Add(new BodyTypeSelectorWindow(this));
        y += selectionRowHeight + 4f;

        bool selectedFirstBefore = Settings.UseSelectedBodyTypeFirst;
        Widgets.CheckboxLabeled(new Rect(inRect.x, y, inRect.width, selectedFirstHeight),
            "LillyBodyTextureSelector_UseSelectedBodyTypeFirst".Translate(),
            ref Settings.UseSelectedBodyTypeFirst);
        settingsChanged |= selectedFirstBefore != Settings.UseSelectedBodyTypeFirst;
        y += selectedFirstHeight + 2f;

        Rect fallbackHeader = new(inRect.x, y, inRect.width - 132f, headerHeight);
        Widgets.Label(fallbackHeader, "LillyBodyTextureSelector_FallbackOrder".Translate());
        Rect addButton = new(inRect.xMax - 124f, y, 124f, headerHeight);
        if (Widgets.ButtonText(addButton, "LillyBodyTextureSelector_AddFallbackBodyType".Translate()))
            OpenFallbackBodyTypeMenu();
        y += headerHeight + 2f;

        float listHeight = Mathf.Max(52f, inRect.yMax - y - footerHeight);
        Rect listRect = new(inRect.x, y, inRect.width, listHeight);
        DrawFallbackBodyTypeList(listRect, ref settingsChanged);

        float footerY = listRect.yMax + 4f;
        bool actualBodyBefore = Settings.UsePawnBodyTypeAsLastFallback;
        Widgets.CheckboxLabeled(new Rect(inRect.x, footerY, inRect.width, 25f),
            "LillyBodyTextureSelector_UsePawnBodyTypeAsLastFallback".Translate(),
            ref Settings.UsePawnBodyTypeAsLastFallback);
        settingsChanged |= actualBodyBefore != Settings.UsePawnBodyTypeAsLastFallback;

        bool basePathBefore = Settings.UseBaseGraphicPathAsFallback;
        float resetWidth = Mathf.Min(190f, inRect.width * 0.34f);
        Rect basePathRect = new(inRect.x, footerY + 27f, inRect.width - resetWidth - 8f, 27f);
        Widgets.CheckboxLabeled(basePathRect,
            "LillyBodyTextureSelector_UseBaseGraphicPathAsFallback".Translate(),
            ref Settings.UseBaseGraphicPathAsFallback);
        settingsChanged |= basePathBefore != Settings.UseBaseGraphicPathAsFallback;

        Rect resetRect = new(inRect.xMax - resetWidth, footerY + 27f, resetWidth, 27f);
        if (Widgets.ButtonText(resetRect, "LillyBodyTextureSelector_ResetFallbackSettings".Translate()))
        {
            Settings.UseSelectedBodyTypeFirst = true;
            Settings.ApparelBodyTypeFallbackDefNames.Clear();
            Settings.UsePawnBodyTypeAsLastFallback = true;
            Settings.UseBaseGraphicPathAsFallback = true;
            settingsChanged = true;
        }

        if (settingsChanged)
            SaveAndRefreshApparelSettings();
    }

    private void DrawFallbackBodyTypeList(Rect rect, ref bool settingsChanged)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(6f);
        const float rowHeight = 31f;
        List<string> fallbackNames = Settings.ApparelBodyTypeFallbackDefNames
            ?? (Settings.ApparelBodyTypeFallbackDefNames = new List<string>());
        float viewHeight = Mathf.Max(inner.height, fallbackNames.Count * rowHeight);
        Rect viewRect = new(0f, 0f, inner.width - 16f, viewHeight);

        Widgets.BeginScrollView(inner, ref apparelFallbackScrollPosition, viewRect);
        if (fallbackNames.Count == 0)
        {
            Widgets.Label(new Rect(4f, 3f, viewRect.width - 8f, rowHeight),
                "LillyBodyTextureSelector_FallbackOrderEmpty".Translate());
        }
        else
        {
            for (int index = 0; index < fallbackNames.Count; index++)
            {
                Rect rowRect = new(0f, index * rowHeight, viewRect.width, rowHeight);
                const float buttonWidth = 30f;
                const float buttonGap = 4f;
                float buttonsWidth = buttonWidth * 3f + buttonGap * 2f;
                float labelWidth = Mathf.Max(60f, rowRect.width - buttonsWidth - 38f);

                Widgets.Label(new Rect(rowRect.x + 2f, rowRect.y, 27f, rowHeight),
                    (index + 1).ToString() + ".");

                string defName = fallbackNames[index];
                BodyTypeDef bodyType = string.IsNullOrWhiteSpace(defName)
                    ? null
                    : DefDatabase<BodyTypeDef>.GetNamedSilentFail(defName);
                string label = bodyType == null
                    ? "LillyBodyTextureSelector_MissingFallbackBodyType".Translate(defName).ToString()
                    : string.Format("{0} ({1}) - {2}",
                        bodyType.LabelCap, bodyType.defName, bodyType.modContentPack?.Name ?? "Core");

                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(rowRect.x + 30f, rowRect.y, labelWidth, rowHeight), label);
                Text.Font = GameFont.Small;

                float controlsX = rowRect.xMax - buttonsWidth;
                Rect upRect = new(controlsX, rowRect.y + 1f, buttonWidth, rowHeight - 2f);
                Rect downRect = new(controlsX + buttonWidth + buttonGap, rowRect.y + 1f, buttonWidth, rowHeight - 2f);
                Rect removeRect = new(controlsX + (buttonWidth + buttonGap) * 2f, rowRect.y + 1f, buttonWidth, rowHeight - 2f);

                if (Widgets.ButtonText(upRect, index > 0 ? "▲" : " ") && index > 0)
                {
                    (fallbackNames[index - 1], fallbackNames[index]) = (fallbackNames[index], fallbackNames[index - 1]);
                    settingsChanged = true;
                    break;
                }
                TooltipHandler.TipRegion(upRect, "LillyBodyTextureSelector_MoveFallbackUp".Translate());

                if (Widgets.ButtonText(downRect, index < fallbackNames.Count - 1 ? "▼" : " ")
                    && index < fallbackNames.Count - 1)
                {
                    (fallbackNames[index + 1], fallbackNames[index]) = (fallbackNames[index], fallbackNames[index + 1]);
                    settingsChanged = true;
                    break;
                }
                TooltipHandler.TipRegion(downRect, "LillyBodyTextureSelector_MoveFallbackDown".Translate());

                if (Widgets.ButtonText(removeRect, "X"))
                {
                    fallbackNames.RemoveAt(index);
                    settingsChanged = true;
                    break;
                }
                TooltipHandler.TipRegion(removeRect, "LillyBodyTextureSelector_RemoveFallback".Translate());
            }
        }

        Widgets.EndScrollView();
    }

    private void OpenFallbackBodyTypeMenu()
    {
        List<string> existing = Settings.ApparelBodyTypeFallbackDefNames
            ?? (Settings.ApparelBodyTypeFallbackDefNames = new List<string>());
        BodyTypeDef selected = SelectedBodyType;

        List<FloatMenuOption> options = DefDatabase<BodyTypeDef>.AllDefsListForReading
            .Where(def => def != null
                && !existing.Contains(def.defName, StringComparer.OrdinalIgnoreCase)
                && !(Settings.UseSelectedBodyTypeFirst && selected != null
                    && string.Equals(def.defName, selected.defName, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(def => def.modContentPack?.Name ?? "Core", StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
            .Select(def => new FloatMenuOption(
                string.Format("{0} ({1}) - {2}", def.LabelCap, def.defName, def.modContentPack?.Name ?? "Core"),
                () => AddFallbackBodyType(def.defName)))
            .ToList();

        if (options.Count > 0)
            Find.WindowStack.Add(new FloatMenu(options));
    }

    private void AddFallbackBodyType(string defName)
    {
        Settings.ApparelBodyTypeFallbackDefNames ??= new List<string>();
        if (Settings.ApparelBodyTypeFallbackDefNames.Contains(defName, StringComparer.OrdinalIgnoreCase))
            return;

        Settings.ApparelBodyTypeFallbackDefNames.Add(defName);
        SaveAndRefreshApparelSettings();
    }

    private void SaveAndRefreshApparelSettings()
    {
        WriteSettings();
        ApparelTextureFallbackUtility.ClearTextureCache();
        RefreshLoadedApparelGraphics();
    }

    public void ApplySelection(string bodyTypeDefName)
    {
        Settings.SelectedBodyTypeDefName = bodyTypeDefName ?? string.Empty;
        WriteSettings();
        ApparelTextureFallbackUtility.ClearTextureCache();
        RefreshLoadedApparelGraphics();
    }

    private static void RefreshLoadedApparelGraphics()
    {
        if (Current.Game == null)
            return;

        foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_Alive)
        {
            if (pawn == null)
                continue;

            try
            {
                pawn.Drawer?.renderer?.SetAllGraphicsDirty();
            }
            catch (Exception exception)
            {
                Log.Warning(string.Format(
                    "[Lilly Body Texture Selector] Could not refresh apparel graphics for {0}: {1}",
                    pawn.LabelShort, exception));
            }
        }
    }
}
