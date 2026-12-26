# Lilly Body Texture Selector

A RimWorld 1.7 mod that discovers installed BodyTypeDef definitions and lets the player choose the global body-type reference used when resolving apparel texture variants.

## Features

- Automatically discovers body types supplied by Core and installed mods.
- Groups the available body types by their source mod.
- Displays a tile grid of body previews.
- Starts with the front view and rotates previews through side and back views.
- Searches by mod name, body label, or Def name.
- Replaces the actual body texture and body-tattoo mask with the selected BodyTypeDef paths.
- Uses the same selected body type as the global apparel texture reference.
- Invalidates loaded pawns' render graphics immediately after applying a selection, whether or not they wear apparel.
- Restores native per-pawn behavior when the default option is selected.

## Scope and implementation

When RimWorld resolves body-type-specific apparel graphics from an apparel wornGraphicPath, it appends the BodyTypeDef.defName as the variant suffix (for example, MyApparel_Thin or MyApparel_Female).

The actual body texture is replaced at PawnRenderNode_Body.GraphicFor using the selected BodyTypeDef.bodyNakedGraphicPath, and its bodyDessicatedGraphicPath when available. Body-tattoo masks use the same selected body texture path.

This mod also patches RimWorld 1.7's active worn-apparel path, PawnRenderNode_Apparel.GraphicsFor, and builds its graphic through ApparelGraphicRecordGetter. Only the BodyTypeDef argument passed to that lookup is replaced. The legacy graphic-record lookup path is patched too, covering callers such as outfit stands. It does not modify pawn.story.bodyType, gender, or body structure. The pawn's displayed body texture itself is intentionally changed. The selected name is used only for apparel texture lookup.

For example, when Thin is selected, pawns whose actual body type is Female, Male, or Hulk will use apparel variants ending in _Thin wherever the apparel uses body-type-specific graphics. This mod does not create, convert, or resize apparel textures. Apparel without a matching variant for the selected Def name may be missing or misaligned; apparel authors must provide the corresponding texture variant.

Overhead and EyeCover layers (typically hats and headgear), RenderAsPack apparel, and placeholder graphics do not use a body-type suffix in the vanilla lookup and are therefore unaffected. Compatibility should be checked with race or graphics mods that fully replace apparel graphic resolution.

All BodyTypeDef entries are listed even when a body preview path is not defined. Such entries remain selectable, but their preview area will be empty.

## Use

1. Open this mod's settings and choose Choose body texture reference.
2. Select the source mod in the left pane.
3. Select a body type from the tile grid.
4. Rotate the preview to inspect front, side, and back textures.
5. Press Apply.

Use default clears the global selection and restores each pawn's actual body type. Cancel discards the pending selection.

## Build

Requirements:
- RimWorld 1.7
- .NET SDK 10
- Harmony 3.0 (Steam Workshop ID 2009463077, 1.7 Assemblies)
- Assembly-CSharp.dll and UnityStubs.dll from the RimWorld game root

Run Build.bat from the mod root. All local paths are relative to the mod root; no drive letter is hard-coded.

GitHub Actions checks out reference assemblies from RimWorldModBase, builds with .NET 10, and commits Assemblies/Lilly.BodyTextureSelector.dll.

## License

Original project code and documentation are licensed under GPL-3.0-only. See LICENSE.
