# Changelog

All notable changes to this project are documented in this file.

The format is based on Keep a Changelog and this project follows Semantic Versioning.

## [Unreleased]

## [1.3.1] - 2026-12-03

### Fixed
- Made cut-out outlines match between the Inspector preview and the exported PNG.

### Improved
- Removed an unnecessary image render and bitmap copy from the normal Inspector preview.

## [1.3.0] - 2026-08-06

### Added
- Added remembered Precise, Balanced, and Direct freehand response choices plus Low, Medium, and High line smoothing, with **Shift** as a temporary precision override.
- Added cancellable background PNG export with visible per-cut-out progress while retaining files that completed before cancellation.
- Added source-image SHA-256 fingerprints to workspaces so a same-size but different replacement picture can be detected.
- Added a central supported-image-format catalogue and clear guidance for unsupported files.
- Stored each workspace's export preset, naming mode, and filename prefix with the workspace instead of borrowing them from the last-opened project.

### Improved
- Made freehand point spacing consistent at every zoom level and kept the live pointer endpoint visible in both the canvas and precision magnifier.
- Added explicit service and workflow contracts for settings, projects, images, previews, and export coordination, allowing the editor to be tested without writing user settings.
- Split asynchronous command state, export results, progress, and operation state into focused files.
- Expanded regression coverage for high-resolution edges, image identity, workspace repair limits, cancellation, dependency boundaries, and thread-safe image/workspace transfer.
- Pinned CI and release workflow actions to reviewed commit revisions.

### Fixed
- Rejected committed outlines that do not overlap the source image and preserved transparent export padding for cut-outs touching image edges.
- Cancelled interrupted Draw Around gestures cleanly instead of committing partial geometry.
- Restored project path and timestamp state when a workspace save fails.
- Added a geometry-point budget to undo history and aggregate limits to workspace loading to prevent avoidable memory exhaustion.
- Bounded loaded cut-out preview memory, stopped tiny previews being enlarged, and repaired unsafe workspace padding without aborting the open operation.
- Kept image and workspace opening on WPF's owning interface thread after a background-loading experiment caused cross-thread access errors.
- Prevented dropped files from replacing the source image during export, and made cancellation interrupt the in-progress PNG write while cleaning its temporary file.
- Enforced the same 500 cut-out safety limit in the editor, workspace save path, and workspace loader so an over-limit workspace cannot be created accidentally.
- Removed the duplicate-looking visible **100%** toolbar button; native one-pixel viewing remains available with **Ctrl+1**.

### Documentation
- Refreshed the README, architecture notes, release guide, release notes, and application screenshot for the current interface.

## [1.2.0] - 2026-07-17

### Added
- Professional GitHub workflows for CI and release publishing
- Public project documentation and community templates
- Replace-safe project and settings persistence to prevent partial JSON files
- Added a product-intent behaviour contract and structural regression gates so internal reorganisation cannot silently change exact-size shapes, source-pixel geometry, commit, preview, or export behaviour

### Changed
- Release pipeline now tests the complete solution before publishing the single `PhotoCutter.exe` download
- Repository structure cleaned for a public app-facing layout
- Cutout geometry validation, fractional bounds, export size limits, and Windows filename handling are hardened
- Malformed project geometry, names, and duplicate IDs are repaired during load
- Renamed the user-facing Lasso and Polygon tools to the clearer `Draw Around` and `Click Around` labels
- Added a cursor-following precision magnifier with five remembered levels (5x, 6x, 7x, 8x, and 10x), pixel grid, and crosshair
- Simplified the first-use workflow with plain-English editing labels, visible Undo/Redo, an unobstructed canvas, and collapsed advanced export options
- Unified image and saved-workspace opening, added original-resolution export, allowed true fit-to-view for very large images, and capped preview-only memory use
- Standardized button, text-field, and dropdown geometry and fixed clipped selected values in narrow dropdowns
- Split the left pane into Cut-outs and Reusable Shapes tabs, with outcome-based copy and shape-library actions
- Reworked the left panel tabs into a full-width segmented switch with equal options and a clear content separator
- Removed duplicated side-panel spacing and added dedicated scrollbar gutters so content no longer overlaps panel edges
- Added remembered cutting-line colours, magnified line rendering, and a light appearance mode for the interface and canvas
- Changed Fit so small images remain at native 100% instead of being automatically enlarged to fill the canvas
- Rebuilt the command bar into clear cutting and view controls with zoom out, zoom percentage, zoom in, Fit, 100%, Focus Preview, and a themed View Settings panel
- Added smooth enlarged previews with a switchable exact-pixel mode; 100% remains pixel-aligned and unfiltered
- Removed obsolete canvas guidance, stats overlays, duplicate actions, clipped preview status, unreachable automatic/AI detection branches, and stale settings
- Fixed canvas hit-testing outside the image, reciprocal zoom steps, persistent Fit behaviour, pixel-aligned magnifier grids, and no-op undo entries
- Changed exports to use the folder selected by the user directly and enabled high-quality resampling only for resized exports
- Added image-size preflight, single-pass decoding, EXIF orientation handling, and a clear 64 MP memory-safety limit
- Corrected light appearance across native controls and the Cut-out Gallery
- Added unfinished-cut-out protection before opening another image or closing the app
- Rebuilt reusable shapes around exact-size copies with rename, place, move, and save-as-new-cut-out actions, and retained the shape library when switching images
- Added an explicit, undoable rename action for committed cut-outs with unique-name protection and immediate list, gallery, workspace, and named-export updates
- Unified built-in and user-saved shapes in the Shape Cut selector; saved shapes place at their exact size and alone provide right-click deletion
- Removed the duplicated saved-shape placement panel and stale paste path, shortened crowded labels, and hardened collection subscriptions during undo and project changes
- Split the canvas controller and main editor view model into focused responsibility files while preserving one shared selection, commit, preview, and export pipeline
- Centralized built-in shape metadata, export presets, export defaults, and brush geometry so labels and output behavior no longer drift across UI and processing code
- Revalidated and recalculated selection geometry during commit, corrected shape/refinement mode labels, and protected workspace saves from silently excluding unfinished outlines
- Corrected the edge-refinement boolean operation so Add to Edge and Remove from Edge use the selected outline and brush as inputs instead of an empty result path
- Added an architecture guide covering file ownership, exact-size saved shapes, and the shared-output rules for future tools
- Reduced header and command-bar height, padding, label width, button spacing, dropdown chrome, and branding scale for a cleaner compact layout
- Rebuilt Saved Shapes management around directly selectable cards, an honest empty state, visible source readiness, and explicit rename/delete actions
- Allowed exact-size shapes to be saved from an active outline or one selected cut-out, and added undo/redo for saved-shape creation, renaming, and deletion
- Fixed full-image cuts losing the last pixel row/column and rejected off-image outlines instead of exporting transparent 1 × 1 files
- Fixed split preview transparency and aligned it to a clear left-before/right-after comparison
- Made high-resolution circles, rounded corners, and brush contours adaptive instead of using visibly coarse fixed point counts
- Fixed brush targeting, active-outline history, saved-shape selector synchronization, export-default history, and resilient multi-file export
- Repaired custom scrollbar geometry, editor shortcut focus, source-resolution display, gallery refresh, and real-confidence visibility
- Added automated geometry, rendering, brush, selection, and saved-shape regression checks to CI
- Split the main window coordinator into appearance, editor-command, and workspace files and delayed unsaved-change prompts until a valid replacement file is ready
- Rebuilt the main editor XAML as a small layout shell with focused header, cut-out library, inspector, and export-bar components
- Moved shared shape, validation, crop, translation, and movement rules into `Core/Geometry`, and moved shape-selector options and WPF preview types into their presentation-facing folders
- Added a canvas editor contract so `CanvasController` no longer depends directly on `MainViewModel`
- Extracted ordered selected/all export execution into `ExportBatchCoordinator` while retaining the existing render and file-writing pipeline
- Split dark/light palettes from reusable button, input, collection, and scrollbar templates, with parity checks for both appearances
- Replaced the wide cut-out order labels with compact up/down arrows while retaining explicit tooltips and the same list/export-order commands
- Added a clear chooser when several images are dropped, with Cancel leaving the current workspace untouched
- Locked original source dimensions and native-size Fit behavior with regression checks so display zoom cannot alter image data
- Split canvas input/rendering, the WPF canvas adapter, window opening/saving/keyboard actions, and view-model state into focused files without changing command routes
- Replaced the legacy Windows Forms folder picker with the .NET 8 WPF folder dialog and removed the unused Windows Forms dependency
- Removed unused icon PNG exports and the obsolete Image UI Slicer wordmarks while retaining the packaged application icon
- Removed global WPF type aliases so view and canvas files declare their UI dependencies directly
- Darkened light-appearance accent text to readable contrast, constrained side-pane splitters so the preview cannot collapse, and aligned saved-shape/copy/refinement wording with the visible controls
- Flattened the oversized header into a compact title row and shared Cut Tools/View row, with shorter slightly wider tool buttons and grouped wrapping that returns substantially more height to large-photo previews
- Compacted both side panels and reset the previous oversized saved layout once; resize handles now keep Cut-outs at 208–260 px, Inspector at 220–280 px, and preserve at least 400 px for the photo preview
- Matched side-panel tabs, actions, fields, ordering arrows, cards, and Inspector controls to the compact 28 px toolbar scale, with shorter wrapping help text that remains readable at the minimum pane widths

## [1.1.0] - 2026-03-11

### Changed
- Reorganized the public repository, documentation, and automated Windows release flow

## [1.0.1] - 2026-03-11

### Changed
- Release pipeline updated to upload only `PhotoCutter.exe`

## [1.0.0] - 2026-03-11

### Added
- Initial public release
- Core cutout workflow with select/lasso/polygon/shapes
- Saved shape reuse, gallery, inspector, and export pipeline
