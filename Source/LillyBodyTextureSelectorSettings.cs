using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.BodyTextureSelector;

public sealed class LillyBodyTextureSelectorSettings : ModSettings
{
    public const string OriginalPawnBodyTypeFallbackToken = "__LILLY_ORIGINAL_PAWN_BODY_TYPE__";

    public string SelectedBodyTypeDefName = string.Empty;
    public bool UseSelectedBodyTypeFirst = true;
    public List<string> ApparelBodyTypeFallbackDefNames = new();
    public List<string> ExcludedApparelDefNames = new();
    public bool UseBaseGraphicPathAsFallback = true;

    // Reads the old checkbox setting once and migrates it into the ordered fallback list.
    private bool LegacyUsePawnBodyTypeAsLastFallback = true;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref SelectedBodyTypeDefName, "selectedBodyTypeDefName", string.Empty);
        Scribe_Values.Look(ref UseSelectedBodyTypeFirst, "useSelectedBodyTypeFirst", true);
        Scribe_Collections.Look(ref ApparelBodyTypeFallbackDefNames, "apparelBodyTypeFallbackDefNames", LookMode.Value);
        Scribe_Collections.Look(ref ExcludedApparelDefNames, "excludedApparelDefNames", LookMode.Value);
        Scribe_Values.Look(ref UseBaseGraphicPathAsFallback, "useBaseGraphicPathAsFallback", true);
        Scribe_Values.Look(ref LegacyUsePawnBodyTypeAsLastFallback, "usePawnBodyTypeAsLastFallback", true);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            ApparelBodyTypeFallbackDefNames ??= new List<string>();
            ApparelBodyTypeFallbackDefNames = ApparelBodyTypeFallbackDefNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            ExcludedApparelDefNames ??= new List<string>();
            ExcludedApparelDefNames = ExcludedApparelDefNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (LegacyUsePawnBodyTypeAsLastFallback
                && !ApparelBodyTypeFallbackDefNames.Contains(
                    OriginalPawnBodyTypeFallbackToken,
                    StringComparer.OrdinalIgnoreCase))
            {
                ApparelBodyTypeFallbackDefNames.Add(OriginalPawnBodyTypeFallbackToken);
            }

            // Prevent the legacy default from re-adding the special row after a user removes it.
            LegacyUsePawnBodyTypeAsLastFallback = false;
        }
    }
}
