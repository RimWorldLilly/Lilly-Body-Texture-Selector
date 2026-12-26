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
        Settings.ExcludedApparelDefNames ??= new List<string>();
        new Harmony(PackageId).PatchAll(Assembly.GetExecutingAssembly());
    }

    public override string SettingsCategory() => Content.Name;

    public override void DoSettingsWindowContents(Rect inRect)
    {
        bool settingsChanged = false;
        const float columnGap = 12f;
        const float panelPadding = 9f;

        float columnWidth = (inRect.width - columnGap) * 0.5f;
        Rect leftColumn = new(inRect.x, inRect.y, columnWidth, inRect.height);
        Rect rightColumn = new(leftColumn.xMax + columnGap, inRect.y, columnWidth, inRect.height);

        Widgets.DrawMenuSection(leftColumn);
        Widgets.DrawMenuSection(rightColumn);
        Widgets.DrawLineVertical(
            leftColumn.xMax + columnGap * 0.5f,
            inRect.y + 4f,
            inRect.height - 8f);

        DrawPrimarySettings(leftColumn.ContractedBy(panelPadding), ref settingsChanged);
        DrawFallbackSettings(rightColumn.ContractedBy(panelPadding));

        if (settingsChanged)
            SaveAndRefreshApparelSettings();
    }

    private void DrawPrimarySettings(Rect rect, ref bool settingsChanged)
    {
        float y = rect.y;
        const float rowGap = 7f;
        const float descriptionHeight = 55f;
        const float selectionHeight = 48f;
        const float selectorButtonHeight = 34f;
        const float checkboxHeight = 42f;

        Widgets.Label(
            new Rect(rect.x, y, rect.width, descriptionHeight),
            "LillyBodyTextureSelector_SettingsDescription".Translate());
        y += descriptionHeight + rowGap;

        BodyTypeDef selected = SelectedBodyType;
        string selectedLabel = selected == null
            ? (string.IsNullOrEmpty(Settings.SelectedBodyTypeDefName)
                ? "LillyBodyTextureSelector_DefaultSelection".Translate().ToString()
                : "LillyBodyTextureSelector_MissingSelection".Translate(Settings.SelectedBodyTypeDefName).ToString())
            : string.Format("{0} ({1})", selected.LabelCap, selected.defName);

        Rect currentSelectionRect = new(rect.x, y, rect.width, selectionHeight);
        Widgets.Label(
            currentSelectionRect,
            "LillyBodyTextureSelector_CurrentSelection".Translate(selectedLabel));
        TooltipHandler.TipRegion(currentSelectionRect, selectedLabel);
        y += selectionHeight;

        Rect selectorButtonRect = new(rect.x, y, rect.width, selectorButtonHeight);
        if (Widgets.ButtonText(
            selectorButtonRect,
            "LillyBodyTextureSelector_OpenSelector".Translate()))
        {
            Find.WindowStack.Add(new BodyTypeSelectorWindow(this));
        }
        y += selectorButtonHeight + rowGap * 2f;

        bool selectedFirstBefore = Settings.UseSelectedBodyTypeFirst;
        Rect selectedFirstRect = new(rect.x, y, rect.width, checkboxHeight);
        Widgets.CheckboxLabeled(
            selectedFirstRect,
            "LillyBodyTextureSelector_UseSelectedBodyTypeFirst".Translate(),
            ref Settings.UseSelectedBodyTypeFirst);
        TooltipHandler.TipRegion(
            selectedFirstRect,
            "LillyBodyTextureSelector_UseSelectedBodyTypeFirstTooltip".Translate());
        settingsChanged |= selectedFirstBefore != Settings.UseSelectedBodyTypeFirst;
        y += checkboxHeight + rowGap;

        bool basePathBefore = Settings.UseBaseGraphicPathAsFallback;
        Rect basePathRect = new(rect.x, y, rect.width, checkboxHeight);
        Widgets.CheckboxLabeled(
            basePathRect,
            "LillyBodyTextureSelector_UseBaseGraphicPathAsFallback".Translate(),
            ref Settings.UseBaseGraphicPathAsFallback);
        TooltipHandler.TipRegion(
            basePathRect,
            "LillyBodyTextureSelector_UseBaseGraphicPathAsFallbackTooltip".Translate());
        settingsChanged |= basePathBefore != Settings.UseBaseGraphicPathAsFallback;
        y += checkboxHeight + rowGap * 2f;

        Rect reapplyRect = new(rect.x, y, rect.width, selectorButtonHeight);
        if (Widgets.ButtonText(
            reapplyRect,
            "LillyBodyTextureSelector_ReapplyApparelNow".Translate()))
        {
            ReapplyApparelGraphicsNow();
        }
        TooltipHandler.TipRegion(
            reapplyRect,
            "LillyBodyTextureSelector_ReapplyApparelNowTooltip".Translate());
        y += selectorButtonHeight + rowGap;

        Rect exceptionButtonRect = new(rect.x, y, rect.width, selectorButtonHeight);
        if (Widgets.ButtonText(
            exceptionButtonRect,
            "LillyBodyTextureSelector_OpenApparelExceptionSelector".Translate()))
        {
            Find.WindowStack.Add(new ApparelExceptionSelectorWindow(this));
        }
        TooltipHandler.TipRegion(
            exceptionButtonRect,
            "LillyBodyTextureSelector_OpenApparelExceptionSelectorTooltip".Translate());
    }

    private void DrawFallbackSettings(Rect rect)
    {
        const float headerHeight = 32f;
        const float descriptionHeight = 48f;
        const float resetHeight = 34f;
        const float gap = 6f;

        float addButtonWidth = Mathf.Min(104f, rect.width * 0.44f);
        Rect headerLabel = new(rect.x, rect.y, rect.width - addButtonWidth - gap, headerHeight);
        Widgets.Label(headerLabel, "LillyBodyTextureSelector_FallbackOrder".Translate());

        Rect addButton = new(rect.xMax - addButtonWidth, rect.y, addButtonWidth, headerHeight);
        if (Widgets.ButtonText(addButton, "LillyBodyTextureSelector_AddFallbackBodyType".Translate()))
            OpenFallbackBodyTypeMenu();

        Rect descriptionRect = new(
            rect.x,
            headerLabel.yMax + 2f,
            rect.width,
            descriptionHeight);
        Widgets.Label(descriptionRect, "LillyBodyTextureSelector_FallbackOrderHint".Translate());

        float resetY = rect.yMax - resetHeight;
        Rect resetRect = new(rect.x, resetY, rect.width, resetHeight);
        if (Widgets.ButtonText(resetRect, "LillyBodyTextureSelector_ResetFallbackSettings".Translate()))
        {
            Settings.UseSelectedBodyTypeFirst = true;
            Settings.ApparelBodyTypeFallbackDefNames.Clear();
            Settings.ApparelBodyTypeFallbackDefNames.Add(
                LillyBodyTextureSelectorSettings.OriginalPawnBodyTypeFallbackToken);
            Settings.UseBaseGraphicPathAsFallback = true;
            SaveAndRefreshApparelSettings();
        }
        TooltipHandler.TipRegion(
            resetRect,
            "LillyBodyTextureSelector_ResetFallbackSettingsTooltip".Translate());

        float listY = descriptionRect.yMax + gap;
        float listHeight = Mathf.Max(48f, resetY - gap - listY);
        DrawFallbackBodyTypeList(new Rect(rect.x, listY, rect.width, listHeight));
    }

    private void DrawFallbackBodyTypeList(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect inner = rect.ContractedBy(5f);
        const float rowHeight = 32f;
        List<string> fallbackNames = Settings.ApparelBodyTypeFallbackDefNames
            ?? (Settings.ApparelBodyTypeFallbackDefNames = new List<string>());
        float viewHeight = Mathf.Max(inner.height, fallbackNames.Count * rowHeight);
        Rect viewRect = new(0f, 0f, inner.width - 16f, viewHeight);

        Widgets.BeginScrollView(inner, ref apparelFallbackScrollPosition, viewRect);
        if (fallbackNames.Count == 0)
        {
            Widgets.Label(
                new Rect(4f, 3f, viewRect.width - 8f, rowHeight * 2f),
                "LillyBodyTextureSelector_FallbackOrderEmpty".Translate());
        }
        else
        {
            for (int index = 0; index < fallbackNames.Count; index++)
            {
                Rect rowRect = new(0f, index * rowHeight, viewRect.width, rowHeight);
                const float buttonWidth = 24f;
                const float buttonGap = 3f;
                float controlsWidth = buttonWidth * 3f + buttonGap * 2f;
                float labelWidth = Mathf.Max(40f, rowRect.width - controlsWidth - 30f);

                Widgets.Label(
                    new Rect(rowRect.x + 1f, rowRect.y, 25f, rowHeight),
                    (index + 1).ToString() + ".");

                string defName = fallbackNames[index];
                bool originalPawnBodyType = string.Equals(
                    defName,
                    LillyBodyTextureSelectorSettings.OriginalPawnBodyTypeFallbackToken,
                    StringComparison.OrdinalIgnoreCase);
                BodyTypeDef bodyType = originalPawnBodyType || string.IsNullOrWhiteSpace(defName)
                    ? null
                    : DefDatabase<BodyTypeDef>.GetNamedSilentFail(defName);
                string label = originalPawnBodyType
                    ? "LillyBodyTextureSelector_OriginalPawnBodyType".Translate().ToString()
                    : bodyType == null
                        ? "LillyBodyTextureSelector_MissingFallbackBodyType".Translate(defName).ToString()
                        : string.Format("{0} ({1})", bodyType.LabelCap, bodyType.defName);

                Rect labelRect = new(rowRect.x + 26f, rowRect.y, labelWidth, rowHeight);
                Text.Font = GameFont.Tiny;
                Widgets.Label(labelRect, label);
                Text.Font = GameFont.Small;
                TooltipHandler.TipRegion(labelRect, label);

                float controlsX = rowRect.xMax - controlsWidth;
                Rect upRect = new(controlsX, rowRect.y + 2f, buttonWidth, rowHeight - 4f);
                Rect downRect = new(controlsX + buttonWidth + buttonGap, rowRect.y + 2f, buttonWidth, rowHeight - 4f);
                Rect removeRect = new(controlsX + (buttonWidth + buttonGap) * 2f, rowRect.y + 2f, buttonWidth, rowHeight - 4f);

                if (Widgets.ButtonText(upRect, "▲") && index > 0)
                {
                    (fallbackNames[index - 1], fallbackNames[index]) =
                        (fallbackNames[index], fallbackNames[index - 1]);
                    SaveAndRefreshApparelSettings();
                    break;
                }
                TooltipHandler.TipRegion(upRect, "LillyBodyTextureSelector_MoveFallbackUp".Translate());

                if (Widgets.ButtonText(downRect, "▼") && index < fallbackNames.Count - 1)
                {
                    (fallbackNames[index + 1], fallbackNames[index]) =
                        (fallbackNames[index], fallbackNames[index + 1]);
                    SaveAndRefreshApparelSettings();
                    break;
                }
                TooltipHandler.TipRegion(downRect, "LillyBodyTextureSelector_MoveFallbackDown".Translate());

                if (Widgets.ButtonText(removeRect, "X"))
                {
                    fallbackNames.RemoveAt(index);
                    SaveAndRefreshApparelSettings();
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

    public void SetApparelExceptionActive(string apparelDefName, bool active)
    {
        if (string.IsNullOrWhiteSpace(apparelDefName))
            return;

        SetApparelExceptionsActive(new[] { apparelDefName }, active);
    }

    public bool SetApparelExceptionsActive(IEnumerable<string> apparelDefNames, bool active)
    {
        if (apparelDefNames == null)
            return false;

        Settings.ExcludedApparelDefNames ??= new List<string>();
        HashSet<string> targetNames = new(
            apparelDefNames.Where(name => !string.IsNullOrWhiteSpace(name)),
            StringComparer.OrdinalIgnoreCase);
        if (targetNames.Count == 0)
            return false;

        bool changed = false;
        if (active)
        {
            HashSet<string> existingNames = new(
                Settings.ExcludedApparelDefNames,
                StringComparer.OrdinalIgnoreCase);
            foreach (string defName in targetNames)
            {
                if (existingNames.Add(defName))
                {
                    Settings.ExcludedApparelDefNames.Add(defName);
                    changed = true;
                }
            }
        }
        else
        {
            changed = Settings.ExcludedApparelDefNames.RemoveAll(
                name => targetNames.Contains(name)) > 0;
        }

        if (changed)
            SaveAndRefreshApparelSettings();

        return changed;
    }

    private void SaveAndRefreshApparelSettings()
    {
        WriteSettings();
        ApparelTextureFallbackUtility.ClearTextureCache();
        RefreshLoadedApparelGraphics();
    }

    private void ReapplyApparelGraphicsNow()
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
