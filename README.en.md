# Lilly Body Texture Selector

A RimWorld 1.7 mod that discovers installed BodyTypeDef definitions and lets the player choose the global body texture reference used by body and apparel rendering.

## Features

- Automatically discovers body types supplied by Core and installed mods.
- Groups the available body types by their source mod.
- Displays a tile grid of body previews.
- Starts with the front view and rotates previews through side and back views.
- Searches by mod name, body label, or Def name.
- Replaces the rendered body texture and body-tattoo mask with the selected BodyTypeDef paths.
- Uses the same selected body type as the global apparel texture reference.
- Configure an ordered apparel fallback list when an apparel item lacks the selected body-type variant.
- Checks that a candidate texture asset exists before using it.
- When Character Editor is installed, its separate apparel compatibility check uses the same selected body type and fallback order. Character Editor remains optional.
- A dedicated apparel exception window shows mod choices as native selectable list rows and apparel as a mod-filtered icon grid.
- Mod choice rows are not rendered as buttons. Clicking an apparel tile immediately toggles and saves its fallback exception.
- Filters show all apparel, active exceptions, or apparel without exceptions. Select all visible and deselect all visible affect only items matching the current mod, search, and status filters.
- Bulk changes save settings and refresh loaded pawn graphics once per action.
- Filtered results are cached and only visible grid rows are drawn to reduce UI work with large apparel lists.
- Provides the pawn's original body type as a movable special entry in the ordered fallback list, and optionally checks the unsuffixed base apparel path.
- Invalidates loaded pawns' render graphics immediately after applying settings, whether or not they wear apparel.
- Provides a two-column settings layout: body selection and fallback toggles on the left, ordered fallback list on the right.
- Adds a Reapply apparel now button to invalidate loaded pawn render graphics and rebuild apparel graphics immediately.
- Restores native per-pawn behavior when the body type selection is cleared.

## Scope and implementation

When RimWorld resolves body-type-specific apparel graphics from an apparel wornGraphicPath, it appends the BodyTypeDef.defName as the variant suffix (for example, MyApparel_Thin or MyApparel_Female).

The actual body texture is replaced at PawnRenderNode_Body.GraphicFor using the selected BodyTypeDef.bodyNakedGraphicPath, and its bodyDessicatedGraphicPath when available. Body-tattoo masks use the same selected body texture path.

This mod patches RimWorld 1.7's active worn-apparel path, PawnRenderNode_Apparel.GraphicsFor, and the legacy ApparelGraphicRecordGetter lookup. The resolver checks texture assets in this order:

1. Selected body type, when its priority option is enabled.
2. The user-ordered fallback BodyTypeDef list.
3. The original pawn body type: a movable special entry in the ordered list that resolves to each pawn's actual BodyTypeDef.
4. The unsuffixed base wornGraphicPath, when enabled.

A body-type candidate is accepted only when at least one of its north, east, south, west, or unsuffixed texture assets exists. The base-path fallback uses the vanilla style shader, draw size, and color behavior. If no configured candidate exists, the lookup returns false rather than constructing a missing-texture graphic.

Overhead and EyeCover layers, RenderAsPack apparel, and placeholder graphics bypass body-type suffix fallback and retain vanilla handling. The mod also optionally patches Character Editor's `ApparelTool.GetApparelPath` helper so its pre-equip texture check follows the same selected type and fallback order. This integration is discovered through reflection and does not add a hard Character Editor dependency. Excluded apparel bypasses this mod's body-type fallback and uses vanilla apparel lookup with each pawn's actual story.bodyType. Select apparel by clicking its icon tile in the dedicated window; the toggle is saved immediately. Transparent blank PNG files still count as existing textures, so apparel using those files must be added to the exception list manually.

The mod does not create, convert, resize, or modify apparel textures. It does not modify pawn.story.bodyType, gender, or body structure.

## Use

1. Open this mod's settings and choose the body texture reference.
2. Select the source mod in the left pane.
3. Select a body type from the tile grid and press Apply.
4. Add body types to the fallback list in the right column.
5. Use the up and down controls to change priority. The original pawn body type is a special row that can also be moved or removed.
6. Open Apparel exceptions... in the left column. Click an apparel icon tile in the mod-filtered grid to toggle the exception; the change is saved immediately.
7. Use Reapply apparel now in the left column to rebuild loaded pawns' apparel graphics.

The fallback defaults search the selected body type first, then the ordered fallback list, which includes the original pawn body type as a movable special entry by default, and finally the unsuffixed base path. Restoring fallback defaults does not clear the selected body texture reference. Use default in the body selector itself to clear that global selection.

All BodyTypeDef entries are listed even when a body preview path is not defined. Such entries remain selectable, but their preview area will be empty.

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
