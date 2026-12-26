using Verse;

namespace Lilly.BodyTextureSelector;

public sealed class LillyBodyTextureSelectorSettings : ModSettings
{
    public string SelectedBodyTypeDefName = string.Empty;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref SelectedBodyTypeDefName, "selectedBodyTypeDefName", string.Empty);
    }
}
