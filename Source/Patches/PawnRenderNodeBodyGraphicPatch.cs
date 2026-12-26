using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BodyTextureSelector.Patches;

[HarmonyPatch(typeof(PawnRenderNode_Body), nameof(PawnRenderNode_Body.GraphicFor))]
internal static class PawnRenderNodeBodyGraphicPatch
{
    private static bool Prefix(
        PawnRenderNode_Body __instance,
        Pawn pawn,
        ref Graphic __result)
    {
        BodyTypeDef selectedBodyType = LillyBodyTextureSelectorMod.SelectedBodyType;
        if (selectedBodyType == null || pawn?.story == null)
            return true;

        // Keep form-specific graphics for mutants and creep joiners. Their
        // body texture selection is supplied by the form definition instead.
        if (pawn.IsMutant
            && !pawn.mutant.Def.bodyTypeGraphicPaths.NullOrEmpty<BodyTypeGraphicData>())
            return true;

        if (ModsConfig.AnomalyActive
            && pawn.IsCreepJoiner
            && !pawn.creepjoiner.form.bodyTypeGraphicPaths.NullOrEmpty<BodyTypeGraphicData>())
            return true;

        Shader shader = __instance.ShaderFor(pawn);
        if (shader == null)
        {
            __result = null;
            return false;
        }

        if (pawn.Drawer.renderer.CurRotDrawMode == RotDrawMode.Dessicated)
        {
            string dessicatedPath = selectedBodyType.bodyDessicatedGraphicPath;
            if (string.IsNullOrWhiteSpace(dessicatedPath))
                return true;

            __result = GraphicDatabase.Get<Graphic_Multi>(dessicatedPath, shader);
            return false;
        }

        string bodyPath = selectedBodyType.bodyNakedGraphicPath;
        if (string.IsNullOrWhiteSpace(bodyPath))
            return true;

        __result = GraphicDatabase.Get<Graphic_Multi>(
            bodyPath,
            shader,
            Vector2.one,
            __instance.ColorFor(pawn));
        return false;
    }
}
