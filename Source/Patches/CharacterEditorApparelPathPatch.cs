using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.BodyTextureSelector.Patches;

/// <summary>
/// Character Editor performs its own apparel texture check before it allows an apparel item
/// to be equipped. That check normally builds a path from pawn.story.bodyType and therefore
/// ignores this mod's selected body type and configured fallback order.
/// Patch its path helper only when Character Editor is installed; no hard dependency is added.
/// </summary>
[HarmonyPatch]
internal static class CharacterEditorApparelPathPatch
{
    private const string ApparelToolTypeName = "CharacterEditor.ApparelTool";

    private static MethodBase TargetMethod()
    {
        System.Type apparelToolType = AccessTools.TypeByName(ApparelToolTypeName);
        return apparelToolType == null
            ? null
            : AccessTools.Method(
                apparelToolType,
                "GetApparelPath",
                new[] { typeof(ThingDef), typeof(Pawn) });
    }

    private static bool Prepare()
    {
        return TargetMethod() != null;
    }

    private static bool Prefix(ThingDef a, Pawn p, ref string __result)
    {
        LillyBodyTextureSelectorSettings settings = LillyBodyTextureSelectorMod.Settings;
        if (settings == null || a?.apparel == null)
            return true;

        // Let Character Editor perform its native pawn-body-type check for excluded apparel.
        if (ApparelTextureFallbackUtility.IsApparelExcluded(a))
            return true;

        // Keep Character Editor's and vanilla's special no-suffix cases unchanged.
        if (a.apparel.layers != null
            && (a.apparel.layers.Contains(ApparelLayerDefOf.Overhead)
                || a.apparel.layers.Contains(ApparelLayerDefOf.EyeCover)
                || a.apparel.layers.Contains(ApparelLayerDefOf.Belt)))
            return true;

        ApparelLayerDef lastLayer = a.apparel.LastLayer;
        if (lastLayer != null
            && lastLayer.IsUtilityLayer
            && (a.apparel.wornGraphicData == null || a.apparel.wornGraphicData.renderUtilityAsPack))
            return true;

        string basePath = a.apparel.wornGraphicPath;
        if (string.IsNullOrWhiteSpace(basePath)
            || basePath == BaseContent.PlaceholderImagePath
            || basePath == BaseContent.PlaceholderGearImagePath)
            return true;

        BodyTypeDef pawnBodyType = p?.story?.bodyType;
        if (ApparelTextureFallbackUtility.TryResolveBodyType(
            basePath,
            pawnBodyType,
            out BodyTypeDef resolvedBodyType))
        {
            __result = basePath + "_" + resolvedBodyType.defName;
            return false;
        }

        if (settings.UseBaseGraphicPathAsFallback
            && ApparelTextureFallbackUtility.HasGraphicTexture(basePath))
        {
            __result = basePath;
            return false;
        }

        // Make Character Editor reject the same item that our renderer cannot resolve.
        // Returning the pawn's normal path here would let the editor accept an item that
        // this mod intentionally resolves to no graphic.
        __result = basePath + "_LillyNoCompatibleBodyTexture";
        return false;
    }
}
