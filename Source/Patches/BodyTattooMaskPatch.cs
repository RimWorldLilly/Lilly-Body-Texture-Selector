using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BodyTextureSelector.Patches;

[HarmonyPatch(typeof(TattooDef), nameof(TattooDef.GraphicFor))]
internal static class BodyTattooMaskPatch
{
    private static void Postfix(
        TattooDef __instance,
        Pawn pawn,
        Color color,
        ref Graphic __result)
    {
        BodyTypeDef selectedBodyType = LillyBodyTextureSelectorMod.SelectedBodyType;
        if (__instance.noGraphic
            || __instance.tattooType != TattooType.Body
            || selectedBodyType == null
            || string.IsNullOrWhiteSpace(selectedBodyType.bodyNakedGraphicPath))
            return;

        Shader shader = __instance.overrideShaderTypeDef?.Shader
            ?? ShaderDatabase.CutoutSkinOverlay;

        __result = GraphicDatabase.Get<Graphic_Multi>(
            __instance.texPath,
            shader,
            Vector2.one,
            color,
            Color.white,
            null,
            selectedBodyType.bodyNakedGraphicPath);
    }
}
