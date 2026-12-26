using System;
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
        new Harmony(PackageId).PatchAll(Assembly.GetExecutingAssembly());
    }

    public override string SettingsCategory() => Content.Name;

    public override void DoSettingsWindowContents(Rect inRect)
    {
        const float buttonHeight = 34f;
        BodyTypeDef selected = SelectedBodyType;
        string selectedLabel = selected == null
            ? (string.IsNullOrEmpty(Settings.SelectedBodyTypeDefName)
                ? "LillyBodyTextureSelector_DefaultSelection".Translate().ToString()
                : "LillyBodyTextureSelector_MissingSelection".Translate(Settings.SelectedBodyTypeDefName).ToString())
            : string.Format("{0} ({1})", selected.LabelCap, selected.defName);

        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 42f),
            "LillyBodyTextureSelector_SettingsDescription".Translate());
        Widgets.Label(new Rect(inRect.x, inRect.y + 46f, inRect.width, 36f),
            "LillyBodyTextureSelector_CurrentSelection".Translate(selectedLabel));

        Rect buttonRect = new(inRect.x, inRect.yMax - buttonHeight, inRect.width, buttonHeight);
        if (Widgets.ButtonText(buttonRect, "LillyBodyTextureSelector_OpenSelector".Translate()))
            Find.WindowStack.Add(new BodyTypeSelectorWindow(this));
    }

    public void ApplySelection(string bodyTypeDefName)
    {
        Settings.SelectedBodyTypeDefName = bodyTypeDefName ?? string.Empty;
        WriteSettings();
        RefreshLoadedApparelGraphics();
    }

    private static void RefreshLoadedApparelGraphics()
    {
        if (Current.Game == null)
            return;

        foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_Alive)
        {
            if (pawn?.apparel == null)
                continue;

            try
            {
                pawn.Drawer?.renderer?.graphics?.ResolveApparelGraphics();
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
