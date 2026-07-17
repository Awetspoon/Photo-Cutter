# Photo Cutter Behaviour Contract

This document freezes the product intent while the internal code is rebuilt.
Refactoring may change file ownership, dependency direction, and implementation
details. It must not silently change these user-visible outcomes.

## Product Intent

Photo Cutter is a focused Windows editor for turning parts of a source image
into accurate transparent PNG cut-outs.

The core journey is:

1. Open one source image or a saved workspace.
2. create an outline with Draw Around, Click Around, or Shape Cut;
3. position or refine that outline against the original image;
4. save it as a committed cut-out;
5. optionally save its exact geometry as a reusable shape;
6. review, name, order, and export cut-outs as transparent PNG files.

Photo Cutter is not a photo enhancer. Zoom, smoothing, the precision magnifier,
themes, and previews may change how the image is displayed, but they must never
alter source pixels or saved geometry.

## Non-negotiable Data Rules

- Source images are decoded once at their oriented pixel dimensions.
- All geometry is stored in original source-image pixel coordinates.
- Display scale and pan are never written into cut-out or saved-shape geometry.
- A committed cut-out owns an independent copy of its geometry and export
  options.
- A reusable shape preserves its exact saved width, height, and proportions.
- Placing a reusable shape translates it; placement does not silently resize it.
- Built-in shapes are protected application definitions. User-saved shapes are
  workspace data and can be renamed or deleted.
- Preview and export use the same crop, mask, padding, scaling, and outline
  rules.
- Original-size export preserves the source pixels inside the cut-out mask.
- Transparent areas remain transparent.
- Invalid or fully off-image geometry is rejected with a clear result instead
  of producing a misleading 1 × 1 or blank export.

## Selection and Editing Rules

- Only one unfinished active outline exists at a time.
- An active outline and committed cut-out selection are mutually exclusive.
- Select & Move changes the position of an active outline or selected committed
  cut-outs without changing their size.
- Draw Around creates a closed freehand outline from a held pointer gesture.
- Click Around creates a point-by-point outline and can be finalised explicitly.
- Shape Cut creates either a built-in shape or an exact-size saved shape.
- Add to Edge and Remove from Edge refine one target: the active outline or one
  selected committed cut-out.
- Multiple selected cut-outs are never merged into one brush target.
- Discard Selection removes only the unfinished outline.
- Save Cut-out is the single normal route from an unfinished outline to a
  committed cut-out.
- Delete removes selected committed cut-outs, not the source image.
- The up and down ordering controls change list and export order only; they do
  not move geometry on the image.
- Undo and redo cover geometry edits, placement, naming, ordering, reusable
  shape changes, and export-setting changes that affect the workspace.

## Reusable Shape Rules

- A shape can be saved from the current active outline or one selected cut-out.
- Saving creates a user-owned shape with its own geometry copy.
- A saved shape appears under My Saved Shapes in the Shape Cut selector.
- Selecting and placing it creates an unfinished exact-size outline at the
  chosen image position.
- The placed outline can be moved, refined, and saved as a new cut-out.
- Renaming updates the shape library and selector immediately.
- Deleting removes only the selected user-saved shape.
- Right-click deletion is available only for user-saved shapes.
- Reusable shapes stay in the workspace when its source image is replaced.

## Naming and Ordering Rules

- Committed cut-outs can be explicitly renamed.
- Saved shapes can be explicitly renamed.
- Blank or conflicting names are repaired to a usable unique name.
- Cut-out names are used by the gallery, workspace, and named-export mode.
- Ordering controls are enabled only when the selected cut-out can move in the
  requested direction.
- Export All follows the visible committed cut-out order.

## View Rules

- Fit shows the whole image and does not enlarge a small image beyond native
  100% scale.
- 100% shows one source pixel as one display pixel.
- Zoom changes only the view and is centred predictably.
- Smooth enlarged preview affects display filtering only.
- Exact-pixel viewing remains available for inspecting source pixels.
- The precision magnifier follows the pointer, supports the five configured
  levels, and shows the active cutting line as well as source pixels.
- Cutting-line colour is a view preference and does not alter exported PNGs.
- Focus Preview hides side panels without changing the project.
- Dark and light appearances expose the same controls and behaviour.

## Workspace Rules

- Opening an image starts a new image project while retaining the reusable shape
  library as designed.
- Opening a workspace restores its image reference, cut-outs, saved shapes,
  ordering, display options, and export options.
- A missing or invalid source image prevents an unusable workspace from being
  applied.
- Cancelling an Open dialog leaves the current work untouched.
- Replacing or closing dirty work asks the user to save, discard, or cancel.
- An unfinished outline is included in the unsaved-work decision.
- Workspace and settings writes use replace-safe files.
- Supported older workspace fields may remain for backward compatibility even
  when they are no longer displayed.
- Corrupt optional entries are contained or repaired without allowing extreme
  geometry into rendering and history.

## Export Rules

- Export Selected processes the selected committed cut-outs.
- Export All processes every valid committed cut-out in visible order.
- The chosen export folder is used directly.
- Original and fixed-size presets share the same rendering pipeline.
- Naming mode supports automatic numbering and cut-out names.
- Invalid Windows filename characters are removed safely.
- Existing files receive a unique name instead of being overwritten silently.
- One invalid cut-out does not prevent other valid cut-outs from exporting.
- Export reports completed, skipped, and failed items honestly.

## Refactoring Gate

A structural change is acceptable only when:

1. the solution builds without warnings or errors;
2. the relevant behaviour checks pass;
3. XAML handlers and bindings still resolve;
4. workspace compatibility is preserved;
5. preview and export still share one render path; and
6. any intentional visible change fixes a documented defect or improves wording
   without changing the product intent.
