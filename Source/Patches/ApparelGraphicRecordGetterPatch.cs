using HarmonyLib;
using RimWorld;

namespace Lilly.BodyTextureSelector.Patches;

[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
internal static class ApparelGraphicRecordGetterPatch
{
    private static void Prefix(ref BodyTypeDef bodyType)
    {
        BodyTypeDef selectedBodyType = LillyBodyTextureSelectorMod.SelectedBodyType;
        if (selectedBodyType != null)
        {
            // Replace only the lookup argument. Pawn story/body type stays unchanged.
            bodyType = selectedBodyType;
        }
    }
}
