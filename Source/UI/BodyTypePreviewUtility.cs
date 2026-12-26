using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BodyTextureSelector;

internal static class BodyTypePreviewUtility
{
    public static Texture2D GetTexture(BodyTypeDef bodyType, BodyPreviewFacing facing)
    {
        if (bodyType == null || string.IsNullOrWhiteSpace(bodyType.bodyNakedGraphicPath))
            return null;

        string suffix = facing switch
        {
            BodyPreviewFacing.Side => "_east",
            BodyPreviewFacing.Back => "_north",
            _ => "_south"
        };

        return ContentFinder<Texture2D>.Get(bodyType.bodyNakedGraphicPath + suffix, false);
    }
}
