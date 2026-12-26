using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.BodyTextureSelector;

internal static class ApparelTextureFallbackUtility
{
    private static readonly Dictionary<string, bool> TextureAvailabilityCache =
        new(StringComparer.OrdinalIgnoreCase);

    public static bool TryResolveBodyType(
        Apparel apparel,
        BodyTypeDef originalBodyType,
        out BodyTypeDef resolvedBodyType)
    {
        resolvedBodyType = null;
        return apparel != null
            && TryResolveBodyType(apparel.WornGraphicPath, originalBodyType, out resolvedBodyType);
    }

    public static bool TryResolveBodyType(
        string wornGraphicPath,
        BodyTypeDef originalBodyType,
        out BodyTypeDef resolvedBodyType)
    {
        resolvedBodyType = null;
        LillyBodyTextureSelectorSettings settings = LillyBodyTextureSelectorMod.Settings;
        if (string.IsNullOrWhiteSpace(wornGraphicPath) || settings == null)
            return false;

        HashSet<string> visitedDefNames = new(StringComparer.OrdinalIgnoreCase);

        if (settings.UseSelectedBodyTypeFirst
            && TryCandidate(wornGraphicPath, LillyBodyTextureSelectorMod.SelectedBodyType,
                visitedDefNames, out resolvedBodyType))
            return true;

        if (settings.ApparelBodyTypeFallbackDefNames != null)
        {
            foreach (string defName in settings.ApparelBodyTypeFallbackDefNames)
            {
                if (string.IsNullOrWhiteSpace(defName))
                    continue;

                BodyTypeDef fallbackBodyType = DefDatabase<BodyTypeDef>.GetNamedSilentFail(defName);
                if (TryCandidate(wornGraphicPath, fallbackBodyType, visitedDefNames, out resolvedBodyType))
                    return true;
            }
        }

        if (settings.UsePawnBodyTypeAsLastFallback
            && TryCandidate(wornGraphicPath, originalBodyType, visitedDefNames, out resolvedBodyType))
            return true;

        return false;
    }

    private static bool TryCandidate(
        string wornGraphicPath,
        BodyTypeDef candidate,
        HashSet<string> visitedDefNames,
        out BodyTypeDef resolvedBodyType)
    {
        resolvedBodyType = null;
        if (candidate == null
            || string.IsNullOrWhiteSpace(candidate.defName)
            || !visitedDefNames.Add(candidate.defName))
            return false;

        string candidatePath = wornGraphicPath + "_" + candidate.defName;
        if (!HasGraphicTexture(candidatePath))
            return false;

        resolvedBodyType = candidate;
        return true;
    }

    public static bool HasGraphicTexture(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        if (TextureAvailabilityCache.TryGetValue(path, out bool cached))
            return cached;

        // Match Graphic_Multi.Init: any directional texture or the unsuffixed
        // texture is sufficient for RimWorld to construct a usable graphic.
        bool found =
            ContentFinder<Texture2D>.Get(path + "_north", false) != null
            || ContentFinder<Texture2D>.Get(path + "_east", false) != null
            || ContentFinder<Texture2D>.Get(path + "_south", false) != null
            || ContentFinder<Texture2D>.Get(path + "_west", false) != null
            || ContentFinder<Texture2D>.Get(path, false) != null;

        TextureAvailabilityCache[path] = found;
        return found;
    }

    public static void ClearTextureCache()
    {
        TextureAvailabilityCache.Clear();
    }
}
