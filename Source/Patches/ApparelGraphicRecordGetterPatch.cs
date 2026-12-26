using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BodyTextureSelector.Patches;

[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
internal static class ApparelGraphicRecordGetterPatch
{
    private static bool Prefix(
        Apparel apparel,
        ref BodyTypeDef bodyType,
        bool forStatue,
        ref ApparelGraphicRecord rec,
        ref bool __result)
    {
        if (apparel == null || string.IsNullOrWhiteSpace(apparel.WornGraphicPath))
            return true;

        // These paths deliberately do not use body-type suffixes in vanilla.
        if (!UsesBodyTypeSuffix(apparel))
            return true;

        // Excluded apparel uses vanilla's original pawn-body-type lookup unchanged.
        if (ApparelTextureFallbackUtility.IsApparelExcluded(apparel.def))
            return true;

        if (bodyType == null)
            bodyType = BodyTypeDefOf.Male;

        if (ApparelTextureFallbackUtility.TryResolveBodyType(apparel, bodyType, out BodyTypeDef resolved))
        {
            // Keep vanilla style shader, draw size, color, and mask behavior.
            bodyType = resolved;
            return true;
        }

        LillyBodyTextureSelectorSettings settings = LillyBodyTextureSelectorMod.Settings;
        if (settings != null
            && settings.UseBaseGraphicPathAsFallback
            && ApparelTextureFallbackUtility.HasGraphicTexture(apparel.WornGraphicPath))
        {
            Shader shader = GetVanillaShader(apparel, forStatue);
            Graphic graphic = GraphicDatabase.Get<Graphic_Multi>(
                apparel.WornGraphicPath,
                shader,
                apparel.def.graphicData.drawSize,
                apparel.DrawColor);

            rec = new ApparelGraphicRecord(graphic, apparel);
            __result = true;
            return false;
        }

        rec = new ApparelGraphicRecord(null, null);
        __result = false;
        return false;
    }

    private static bool UsesBodyTypeSuffix(Apparel apparel)
    {
        if (apparel.def?.apparel == null)
            return false;

        ApparelLayerDef layer = apparel.def.apparel.LastLayer;
        if (layer == ApparelLayerDefOf.Overhead
            || layer == ApparelLayerDefOf.EyeCover
            || apparel.RenderAsPack()
            || apparel.WornGraphicPath == BaseContent.PlaceholderImagePath
            || apparel.WornGraphicPath == BaseContent.PlaceholderGearImagePath)
            return false;

        return true;
    }

    private static Shader GetVanillaShader(Apparel apparel, bool forStatue)
    {
        Shader shader = ShaderDatabase.Cutout;
        if (forStatue)
            return shader;

        ThingStyleDef styleDef = apparel.StyleDef;
        if (styleDef?.graphicData?.shaderType != null)
        {
            shader = styleDef.graphicData.shaderType.Shader;
        }
        else if ((styleDef == null && apparel.def.apparel.useWornGraphicMask)
            || (styleDef != null && styleDef.UseWornGraphicMask))
        {
            shader = ShaderDatabase.CutoutComplex;
        }

        return shader;
    }
}
