using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.BodyTextureSelector.Patches;

[HarmonyPatch(typeof(PawnRenderNode_Apparel), "GraphicsFor")]
internal static class PawnRenderNodeApparelGraphicsPatch
{
    private static bool Prefix(
        PawnRenderNode_Apparel __instance,
        Pawn pawn,
        ref IEnumerable<Graphic> __result)
    {
        // Apparel render nodes are the active worn-apparel path in RimWorld 1.7.
        // Nodes without an Apparel instance are not changed.
        Apparel apparel = __instance.apparel;
        if (apparel == null || pawn?.story == null)
            return true;

        if (ApparelGraphicRecordGetter.TryGetGraphicApparel(
            apparel,
            pawn.story.bodyType,
            false,
            out ApparelGraphicRecord record)
            && record.graphic != null)
        {
            __result = new[] { record.graphic };
        }
        else
        {
            __result = Array.Empty<Graphic>();
        }

        return false;
    }
}
