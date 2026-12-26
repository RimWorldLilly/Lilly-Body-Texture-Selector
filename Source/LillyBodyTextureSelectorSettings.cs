using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.BodyTextureSelector;

public sealed class LillyBodyTextureSelectorSettings : ModSettings
{
    public string SelectedBodyTypeDefName = string.Empty;
    public bool UseSelectedBodyTypeFirst = true;
    public List<string> ApparelBodyTypeFallbackDefNames = new();
    public bool UsePawnBodyTypeAsLastFallback = true;
    public bool UseBaseGraphicPathAsFallback = true;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref SelectedBodyTypeDefName, "selectedBodyTypeDefName", string.Empty);
        Scribe_Values.Look(ref UseSelectedBodyTypeFirst, "useSelectedBodyTypeFirst", true);
        Scribe_Collections.Look(ref ApparelBodyTypeFallbackDefNames, "apparelBodyTypeFallbackDefNames", LookMode.Value);
        Scribe_Values.Look(ref UsePawnBodyTypeAsLastFallback, "usePawnBodyTypeAsLastFallback", true);
        Scribe_Values.Look(ref UseBaseGraphicPathAsFallback, "useBaseGraphicPathAsFallback", true);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            ApparelBodyTypeFallbackDefNames ??= new List<string>();
            ApparelBodyTypeFallbackDefNames = ApparelBodyTypeFallbackDefNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
