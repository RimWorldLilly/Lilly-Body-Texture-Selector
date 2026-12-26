$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$checks = [System.Collections.Generic.List[string]]::new()

function Assert-Check([bool]$condition, [string]$message) {
    if (-not $condition) {
        throw "Validation failed: $message"
    }
    $script:checks.Add($message)
}

$aboutPath = Join-Path $modRoot "About/About.xml"
$projectPath = Join-Path $modRoot "Source/LillyBodyTextureSelector.csproj"
$buildPath = Join-Path $modRoot "Build.bat"
$iconPath = Join-Path $modRoot "Textures/Lilly_64.png"

Assert-Check (Test-Path $aboutPath) "About/About.xml exists"
Assert-Check (Test-Path $projectPath) "Source project exists"
Assert-Check (Test-Path $buildPath) "Build.bat exists"
Assert-Check (Test-Path $iconPath) "Textures/Lilly_64.png exists"
Assert-Check (Test-Path (Join-Path $modRoot "LICENSE")) "LICENSE exists"
Assert-Check (Test-Path (Join-Path $modRoot "README.ko.md")) "Korean documentation exists"
Assert-Check (Test-Path (Join-Path $modRoot "README.en.md")) "English documentation exists"

[xml]$about = Get-Content -LiteralPath $aboutPath -Raw
Assert-Check ($about.ModMetaData.packageId -eq "Lilly.BodyTextureSelector") "PackageId matches"
Assert-Check ($about.ModMetaData.supportedVersions.li -contains "1.7") "RimWorld 1.7 is declared"
Assert-Check ($about.ModMetaData.modIconPath -eq "Lilly_64") "Mod icon path is correct"
Assert-Check ($about.ModMetaData.modDependencies.li.packageId -contains "brrainz.harmony") "Harmony dependency is declared"
$description = [string]$about.ModMetaData.description
$descriptionBytes = [System.Text.Encoding]::UTF8.GetByteCount($description)
Assert-Check ($descriptionBytes -le 8000) "About description is within 8000 UTF-8 bytes"

$project = Get-Content -LiteralPath $projectPath -Raw
Assert-Check ($project.Contains("Assembly-CSharp.dll")) "Assembly-CSharp reference is present"
Assert-Check ($project.Contains("UnityStubs.dll")) "UnityStubs reference is present"
Assert-Check ($project.Contains("0Harmony.dll")) "Harmony reference is present"
Assert-Check (-not ($project -match "[A-Za-z]:\\")) "No hard-coded drive path"
$buildScript = Get-Content -LiteralPath $buildPath -Raw
Assert-Check ($buildScript.Contains("%~dp0")) "Build script anchors paths to the mod root"

foreach ($languagePath in @(
    (Join-Path $modRoot "Languages/Korean/Keyed/LillyBodyTextureSelector.xml"),
    (Join-Path $modRoot "Languages/English/Keyed/LillyBodyTextureSelector.xml")
)) {
    [xml]$language = Get-Content -LiteralPath $languagePath -Raw
    Assert-Check ($language.LanguageData -ne $null) "Localization XML parses: $languagePath"
}

$patchPath = Join-Path $modRoot "Source/Patches/ApparelGraphicRecordGetterPatch.cs"
$patch = Get-Content -LiteralPath $patchPath -Raw
Assert-Check ($patch.Contains("ref BodyTypeDef bodyType")) "Patch can select an apparel lookup body type"
Assert-Check ($patch.Contains("TryResolveBodyType")) "Apparel resolver uses ordered fallback selection"
Assert-Check ($patch.Contains("UseBaseGraphicPathAsFallback")) "Apparel resolver supports the base texture path fallback"
Assert-Check (-not ($patch -match "pawn\.story\.bodyType\s*=")) "Patch does not assign pawn body type"

$utilityPath = Join-Path $modRoot "Source/ApparelTextureFallbackUtility.cs"
$utility = Get-Content -LiteralPath $utilityPath -Raw
Assert-Check ($utility.Contains("ContentFinder<Texture2D>.Get")) "Fallback checks actual texture assets"
Assert-Check ($utility.Contains("OriginalPawnBodyTypeFallbackToken")) "Original pawn body type is a movable special fallback entry"
Assert-Check ($utility.Contains("IsApparelExcluded")) "Apparel exception entries bypass the shared fallback resolver"
Assert-Check ($utility.Contains('wornGraphicPath + "_" + candidate.defName')) "Fallback constructs body-specific apparel paths from the shared path resolver"
Assert-Check ($utility.Contains("TextureAvailabilityCache")) "Texture availability checks are cached"

$settingsPath = Join-Path $modRoot "Source/LillyBodyTextureSelectorSettings.cs"
$settings = Get-Content -LiteralPath $settingsPath -Raw
Assert-Check ($settings.Contains("Scribe_Collections.Look")) "Ordered fallback list and exception names are saved"
Assert-Check ($settings.Contains("excludedApparelDefNames")) "Apparel exception list is persisted"
Assert-Check ($settings.Contains("OriginalPawnBodyTypeFallbackToken")) "Original pawn body type fallback migration is present"
Assert-Check ($settings.Contains("useBaseGraphicPathAsFallback")) "Base path fallback setting is persisted"

$modPath = Join-Path $modRoot "Source/LillyBodyTextureSelectorMod.cs"
$mod = Get-Content -LiteralPath $modPath -Raw
Assert-Check ($mod.Contains("OpenFallbackBodyTypeMenu")) "Fallback list can add BodyTypeDefs"
Assert-Check ($mod.Contains("TooltipHandler.TipRegion")) "Fallback controls have tooltips"
Assert-Check ($mod.Contains("ResetFallbackSettings")) "Fallback list can restore defaults"
Assert-Check ($mod.Contains("RefreshLoadedApparelGraphics")) "Settings changes refresh loaded pawn graphics"
Assert-Check ($mod.Contains("Widgets.DrawLineVertical")) "Mod Options uses a vertical two-column split"
Assert-Check ($mod.Contains("ReapplyApparelGraphicsNow")) "Manual apparel reapply action exists"
Assert-Check ($mod.Contains("ApparelExceptionSelectorWindow")) "Main settings open a dedicated apparel exception window"
Assert-Check ($mod.Contains("SetApparelExceptionActive")) "Apparel exception toggles are immediately persisted"
Assert-Check ($mod.Contains("SetApparelExceptionsActive")) "Bulk apparel exception changes are persisted once per action"
Assert-Check (-not ($mod.Contains("UsePawnBodyTypeAsLastFallback"))) "Legacy actual-body fallback checkbox is removed from the main UI"

$exceptionWindowPath = Join-Path $modRoot "Source/UI/ApparelExceptionSelectorWindow.cs"
Assert-Check (Test-Path $exceptionWindowPath) "Dedicated apparel exception selector window exists"
$exceptionWindow = Get-Content -LiteralPath $exceptionWindowPath -Raw
Assert-Check ($exceptionWindow.Contains("Widgets.ThingIcon")) "Exception selector displays apparel icons in a tile grid"
Assert-Check ($exceptionWindow.Contains("Widgets.ButtonInvisible")) "Clicking an apparel tile toggles its exception"
Assert-Check ($exceptionWindow.Contains("Widgets.TextField")) "Exception selector supports apparel search"
Assert-Check ($exceptionWindow.Contains("GroupBy(GetModPackageId)")) "Exception selector groups apparel by source mod"
Assert-Check ($exceptionWindow.Contains("Listing_Standard")) "Mod choices use the vanilla selectable list instead of button-styled rows"
Assert-Check (-not ($exceptionWindow.Contains("DrawModButton"))) "Mod list entries are not rendered as buttons"
Assert-Check ($exceptionWindow.Contains("SelectVisibleApparel")) "Exception selector provides visible-item bulk selection"
Assert-Check ($exceptionWindow.Contains("ApplyExceptionToVisibleApparel")) "Bulk selection is limited to the filtered visible result set"
Assert-Check ($exceptionWindow.Contains("ExceptionFilter.Active")) "Exception selector can filter active exceptions"
Assert-Check ($exceptionWindow.Contains("ExceptionFilter.Inactive")) "Exception selector can filter inactive exceptions"
Assert-Check ($exceptionWindow.Contains("EnsureExceptionNameCache")) "Exception state lookups use a cached HashSet"
Assert-Check ($exceptionWindow.Contains("HashSet<string>")) "Exception state membership checks are constant-time set lookups"
Assert-Check ($exceptionWindow.Contains("firstVisibleRow")) "Exception selector only renders visible apparel grid rows"
Assert-Check ($exceptionWindow.Contains("EnsureFilteredApparelCache")) "Exception selector caches filtered apparel lists"

$renderPatchPath = Join-Path $modRoot "Source/Patches/PawnRenderNodeApparelGraphicsPatch.cs"
$renderPatch = Get-Content -LiteralPath $renderPatchPath -Raw
Assert-Check ($renderPatch.Contains("PawnRenderNode_Apparel")) "RimWorld 1.7 apparel render tree is patched"
Assert-Check ($renderPatch.Contains("TryGetGraphicApparel")) "Render-tree patch uses the canonical apparel graphic resolver"

$characterEditorPatchPath = Join-Path $modRoot "Source/Patches/CharacterEditorApparelPathPatch.cs"
Assert-Check (Test-Path $characterEditorPatchPath) "Optional Character Editor apparel path patch exists"
$characterEditorPatch = Get-Content -LiteralPath $characterEditorPatchPath -Raw
Assert-Check ($characterEditorPatch.Contains("CharacterEditor.ApparelTool")) "Character Editor is located by reflection"
Assert-Check ($characterEditorPatch.Contains('"GetApparelPath"')) "Character Editor apparel path helper is patched"
Assert-Check ($characterEditorPatch.Contains("TryResolveBodyType")) "Character Editor uses the shared ordered fallback resolver"
Assert-Check ($characterEditorPatch.Contains("IsApparelExcluded")) "Character Editor bypasses fallback for excluded apparel"
Assert-Check ($characterEditorPatch.Contains("UseBaseGraphicPathAsFallback")) "Character Editor supports the base apparel path fallback"

$bodyPatchPath = Join-Path $modRoot "Source/Patches/PawnRenderNodeBodyGraphicPatch.cs"
$bodyPatch = Get-Content -LiteralPath $bodyPatchPath -Raw
Assert-Check ($bodyPatch.Contains("PawnRenderNode_Body")) "Pawn body render node is patched"
Assert-Check ($bodyPatch.Contains("bodyNakedGraphicPath")) "Selected naked body texture path is applied"
Assert-Check ($bodyPatch.Contains("bodyDessicatedGraphicPath")) "Selected dessicated body texture path is applied"
Assert-Check (-not ($bodyPatch -match "pawn\.story\.bodyType\s*=")) "Body patch does not modify pawn body type"
$tattooPatchPath = Join-Path $modRoot "Source/Patches/BodyTattooMaskPatch.cs"
Assert-Check (Test-Path $tattooPatchPath) "Body tattoo mask patch exists"

Write-Host "Validation passed: $($checks.Count) checks."
$checks | ForEach-Object { Write-Host " - $_" }
