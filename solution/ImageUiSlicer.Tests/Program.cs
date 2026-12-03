using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.CanvasEngine.Freehand;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;
using ImageUiSlicer.ViewModels;
using ImageUiSlicer.Views;
using SkiaSharp;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace ImageUiSlicer.Tests;

internal static partial class Program
{
    [STAThread]
    private static int Main()
    {
        (string Name, Action Run)[] checks =
        [
            ("Full-image geometry exports every pixel", FullImageGeometryExportsEveryPixel),
            ("Image loading preserves original pixel dimensions", ImageLoadingPreservesOriginalPixelDimensions),
            ("Supported picture formats come from one catalogue", SupportedPictureFormatsComeFromOneCatalog),
            ("Background-loaded images transfer safely to the editor", BackgroundLoadedImageTransfersToEditor),
            ("Source fingerprints distinguish same-size images", SourceFingerprintsDistinguishSameSizeImages),
            ("Fit view never enlarges a small source image", FitViewNeverEnlargesSmallSourceImage),
            ("All viewport controls share one zoom step", ViewportControlsShareOneZoomStep),
            ("Off-image geometry is rejected", OffImageGeometryIsRejected),
            ("Split preview preserves before/after transparency", SplitPreviewIsCorrect),
            ("Inspector preview includes export padding", InspectorPreviewIncludesExportPadding),
            ("Inspector outline matches PNG export", InspectorOutlineMatchesPngExport),
            ("Edge cut-outs preserve transparent export padding", EdgeCutoutPreservesTransparentPadding),
            ("Small cut-out previews are not enlarged", SmallCutoutPreviewsAreNotEnlarged),
            ("Large curves use adaptive geometry", LargeCurvesUseAdaptiveGeometry),
            ("Every built-in shape creates valid geometry", EveryBuiltInShapeCreatesValidGeometry),
            ("Interior brush clicks do not resample an edge", InteriorBrushClickIsIgnored),
            ("Malformed workspace geometry is contained", MalformedWorkspaceGeometryIsContained),
            ("Workspace cut-out limit is enforced during save and load", WorkspaceCutoutLimitIsEnforcedDuringSaveAndLoad),
            ("Editor blocks cut-outs beyond the workspace limit", EditorBlocksCutoutsBeyondWorkspaceLimit),
            ("Workspace round-trip preserves compatible project data", WorkspaceRoundTripPreservesCompatibleData),
            ("Workspace export settings stay with their workspace", WorkspaceExportSettingsStayWithWorkspace),
            ("Unsafe workspace padding is repaired", UnsafeWorkspacePaddingIsRepaired),
            ("Background-loaded workspaces transfer safely to the editor", BackgroundLoadedWorkspaceTransfersToEditor),
            ("Failed workspace saves preserve live project state", FailedWorkspaceSavePreservesProjectState),
            ("New active outline clears committed selection", ActiveOutlineClearsCommittedSelection),
            ("Off-image active outlines cannot be committed", OffImageActiveSelectionCannotBeCommitted),
            ("Switching away from an active outline is undoable", ActiveOutlineSwitchIsUndoable),
            ("Undo history applies a geometry memory budget", UndoHistoryAppliesGeometryMemoryBudget),
            ("Saved-shape management and placement stay synchronized", SavedShapeSelectorsStaySynchronized),
            ("Saved-shape placement keeps the exact saved size", SavedShapePlacementKeepsExactSize),
            ("Saved shapes can be renamed and undone", SavedShapeRenameIsUndoable),
            ("Committed cut-outs can be renamed and undone", CutoutRenameIsUndoable),
            ("Multiple cut-outs are not one brush target", MultipleCutoutsAreNotBrushTarget),
            ("Cut-out ordering never moves image geometry", CutoutOrderingDoesNotMoveGeometry),
            ("Movement clamping preserves image boundaries", MovementClampingPreservesImageBoundaries),
            ("Multiple dropped images require a confirmed choice", MultipleDroppedImagesRequireConfirmedChoice),
            ("Busy editor rejects dropped files", BusyEditorRejectsDroppedFiles),
            ("PNG export uses safe unique filenames", PngExportUsesSafeUniqueFilenames),
            ("Batch export preserves project order and skips invalid items", BatchExportPreservesOrderAndSkipsInvalidItems),
            ("Background export supports progress and cancellation", BackgroundExportSupportsProgressAndCancellation),
            ("Ordering controls stay compact and command-bound", OrderingControlsStayCompactAndCommandBound),
            ("Cut tools use plain English and five lens levels", CutToolsUsePlainEnglishAndFiveLensLevels),
            ("Freehand response modes preserve cursor alignment", FreehandResponseModesPreserveCursorAlignment),
            ("Interrupted freehand drawing is cancelled cleanly", InterruptedFreehandGestureIsCancelled),
            ("Compact header protects photo preview space", CompactHeaderProtectsPhotoPreviewSpace),
            ("Light and dark themes expose the same resources", ThemePalettesExposeMatchingResources),
            ("Light appearance accent text stays readable", LightAppearanceAccentTextStaysReadable),
            ("Pane bounds protect the image preview", PaneBoundsProtectImagePreview),
            ("Side-panel controls stay compact", SidePanelControlsStayCompact),
            ("Visible action wording stays consistent", VisibleActionWordingStaysConsistent),
            ("Canvas engine depends on an editor contract, not the main view model", CanvasUsesEditorContract),
            ("View models use injected in-memory settings", ViewModelsUseInjectedInMemorySettings),
            ("Long operations lock and restore editor commands", LongOperationsLockAndRestoreEditorCommands),
            ("Custom scrollbars preserve orientation and range", ScrollBarTemplatePreservesControlState),
            ("Gallery loads in both appearances", GalleryLoadsInBothAppearances),
        ];

        var failures = 0;
        foreach (var check in checks)
        {
            try
            {
                check.Run();
                Console.WriteLine($"PASS: {check.Name}");
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine($"FAIL: {check.Name}");
                Console.Error.WriteLine(ex);
            }
        }

        Console.WriteLine($"{checks.Length - failures}/{checks.Length} regression checks passed.");
        return failures == 0 ? 0 : 1;
    }

    private static void FullImageGeometryExportsEveryPixel()
    {
        using var source = CreateSolidBitmap(100, 100, SKColors.Coral);
        var cutout = CreateCutout(
            "Full image",
            new PointF(0, 0),
            new PointF(100, 0),
            new PointF(100, 100),
            new PointF(0, 100));

        using var result = new CutoutRenderService().RenderCutoutBitmap(source, cutout);
        Require(result.Width == 100 && result.Height == 100, "Expected an exact 100 x 100 export.");
        Require(result.GetPixel(99, 99).Alpha == 255, "The final source pixel was lost.");
    }

    private static void OffImageGeometryIsRejected()
    {
        using var source = CreateSolidBitmap(100, 100, SKColors.Coral);
        var cutout = CreateCutout(
            "Outside",
            new PointF(200, 200),
            new PointF(220, 200),
            new PointF(220, 220),
            new PointF(200, 220));

        try
        {
            using var unexpected = new CutoutRenderService().RenderCutoutBitmap(source, cutout);
        }
        catch (InvalidOperationException ex) when (
            ex.Message.Contains("does not overlap", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new InvalidOperationException("Off-image geometry was not rejected with a clear overlap error.");
    }

    private static void SplitPreviewIsCorrect()
    {
        using var source = CreateSolidBitmap(10, 10, SKColors.Coral);
        var triangularCutout = CreateCutout(
            "Triangle",
            new PointF(0, 0),
            new PointF(10, 0),
            new PointF(0, 10));

        using var preview = new CutoutRenderService().RenderInspectorPreviewBitmap(
            source,
            triangularCutout,
            splitPreview: true,
            splitRatio: 0.5);

        Require(preview is not null, "The split preview was not rendered.");
        Require(preview!.GetPixel(3, 8).Alpha == 255, "The left before side did not retain the source.");
        Require(preview.GetPixel(8, 8).Alpha == 0, "The right after side did not expose transparency.");
    }

    private static void LargeCurvesUseAdaptiveGeometry()
    {
        var circle = ShapeGeometryFactory.Create(
            ShapeCutoutPreset.Circle,
            new PointF(4_000, 4_000),
            new PointF(7_900, 4_000),
            useUniformRadius: true,
            imageWidth: 8_000,
            imageHeight: 8_000);

        Require(circle.Points.Count > 44, "The high-resolution circle still used the old fixed point count.");
        Require(GeometryHelper.IsValidGeometry(circle), "The adaptive circle geometry was invalid.");
    }

    private static void InteriorBrushClickIsIgnored()
    {
        var shape = CreateCutout(
            "Square",
            new PointF(10, 10),
            new PointF(90, 10),
            new PointF(90, 90),
            new PointF(10, 90)).Geometry;

        var result = BrushGeometryService.Refine(
            shape,
            new PointF(50, 50),
            radius: 5,
            addMode: false,
            imageWidth: 100,
            imageHeight: 100);

        Require(result is null, "A brush click wholly inside the shape unexpectedly resampled it.");
    }

    private static void MalformedWorkspaceGeometryIsContained()
    {
        var projectPath = Path.Combine(Path.GetTempPath(), $"photo-cutter-audit-{Guid.NewGuid():N}.iusproj");
        const string projectJson =
            """
            {
              "projectName": "Audit",
              "sourceImage": { "path": "missing.png", "pixelWidth": 100, "pixelHeight": 100 },
              "cutouts": [
                null,
                {
                  "id": "duplicate",
                  "name": "Valid",
                  "geometry": {
                    "type": "path",
                    "mode": "freehand",
                    "closed": true,
                    "points": [
                      { "x": 0, "y": 0 },
                      { "x": 10, "y": 0 },
                      { "x": 0, "y": 10 }
                    ]
                  }
                },
                {
                  "id": "duplicate",
                  "name": "Extreme",
                  "geometry": {
                    "type": "path",
                    "mode": "freehand",
                    "closed": true,
                    "points": [
                      { "x": 2000000, "y": 2000000 },
                      { "x": 2000010, "y": 2000000 },
                      { "x": 2000000, "y": 2000010 }
                    ]
                  }
                }
              ]
            }
            """;

        try
        {
            File.WriteAllText(projectPath, projectJson);
            var loadResult = new ProjectService().LoadWithReport(projectPath);
            var project = loadResult.Project;

            Require(project.Cutouts.Count == 2, "Null workspace entries were not safely removed.");
            Require(loadResult.WasRepaired, "Workspace repairs were not reported to the caller.");
            Require(loadResult.Warnings.Count >= 3, "The workspace repair report omitted destructive repairs.");
            Require(
                project.Cutouts.Select(cutout => cutout.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 2,
                "Duplicate workspace IDs were not repaired.");
            Require(
                project.Cutouts.Single(cutout => cutout.Name == "Extreme").Geometry.Points.Count == 0,
                "Extreme geometry was allowed into rendering/history state.");
        }
        finally
        {
            File.Delete(projectPath);
        }
    }

    private static void WorkspaceCutoutLimitIsEnforcedDuringSaveAndLoad()
    {
        var projectPath = Path.Combine(Path.GetTempPath(), $"photo-cutter-limit-{Guid.NewGuid():N}.iusproj");
        var rejectedPath = Path.Combine(Path.GetTempPath(), $"photo-cutter-over-limit-{Guid.NewGuid():N}.iusproj");
        try
        {
            var project = new ProjectModel
            {
                ProjectName = "Cut-out limit",
                Cutouts = new System.Collections.ObjectModel.ObservableCollection<CutoutModel>(
                    Enumerable.Range(0, WorkspacePolicy.MaxCutouts).Select(index => CreateCutout(
                        $"Cut-out {index + 1}",
                        new PointF(0, 0),
                        new PointF(10, 0),
                        new PointF(10, 10),
                        new PointF(0, 10)))),
            };
            var service = new ProjectService();
            service.Save(project, projectPath);
            var loaded = service.LoadWithReport(projectPath).Project;
            Require(
                loaded.Cutouts.Count == WorkspacePolicy.MaxCutouts,
                "A workspace at the documented cut-out limit did not round-trip.");

            var previousPath = project.ProjectFilePath;
            var previousModifiedUtc = project.ModifiedUtc;
            project.Cutouts.Add(CreateCutout(
                "One too many",
                new PointF(0, 0),
                new PointF(10, 0),
                new PointF(10, 10),
                new PointF(0, 10)));

            var rejected = false;
            try
            {
                service.Save(project, rejectedPath);
            }
            catch (InvalidDataException)
            {
                rejected = true;
            }

            Require(rejected, "A workspace above the cut-out limit was saved.");
            Require(!File.Exists(rejectedPath), "A rejected workspace save still wrote a file.");
            Require(project.ProjectFilePath == previousPath, "A rejected workspace save changed the live project path.");
            Require(project.ModifiedUtc == previousModifiedUtc, "A rejected workspace save changed the live project timestamp.");
        }
        finally
        {
            File.Delete(projectPath);
            File.Delete(rejectedPath);
        }
    }

    private static void EditorBlocksCutoutsBeyondWorkspaceLimit()
    {
        using var source = CreateSolidBitmap(64, 64, SKColors.Coral);
        var viewModel = CreateViewModel();
        viewModel.ApplyImageProject("cutout-limit.png", source.Copy());
        viewModel.Project.Cutouts = new System.Collections.ObjectModel.ObservableCollection<CutoutModel>(
            Enumerable.Range(0, WorkspacePolicy.MaxCutouts - 1).Select(index => CreateCutout(
                $"Cut-out {index + 1}",
                new PointF(0, 0),
                new PointF(10, 0),
                new PointF(10, 10),
                new PointF(0, 10))));

        viewModel.SetActiveSelection(CreateSquareGeometry(20));
        Require(viewModel.CommitSelectionCommand.CanExecute(null), "The final allowed cut-out could not be saved.");
        viewModel.CommitSelectionCommand.Execute(null);
        Require(
            viewModel.Project.Cutouts.Count == WorkspacePolicy.MaxCutouts,
            "The final allowed cut-out was not committed.");

        viewModel.SetActiveSelection(CreateSquareGeometry(30));
        Require(!viewModel.CanCommitOrFinalizeSelection, "The editor still advertised another cut-out at the limit.");
        Require(!viewModel.CommitSelectionCommand.CanExecute(null), "The save command stayed enabled at the cut-out limit.");

        // RelayCommand.Execute can be invoked directly by non-UI callers, so the
        // workflow itself must enforce the same guard as the button state.
        viewModel.CommitSelectionCommand.Execute(null);
        Require(
            viewModel.Project.Cutouts.Count == WorkspacePolicy.MaxCutouts,
            "A direct command invocation created a cut-out above the workspace limit.");
        Require(viewModel.HasActiveSelection, "The blocked outline was discarded instead of remaining editable.");
    }

    private static void ActiveOutlineClearsCommittedSelection()
    {
        var viewModel = CreateViewModel();
        var cutout = CreateCutout(
            "Old cut-out",
            new PointF(5, 5),
            new PointF(15, 5),
            new PointF(15, 15),
            new PointF(5, 15));
        viewModel.Project.Cutouts.Add(cutout);
        viewModel.SelectSingleCutout(cutout);

        viewModel.SetActiveSelection(CreateSquareGeometry(20));

        Require(viewModel.HasActiveSelection, "The active outline was not created.");
        Require(viewModel.SelectedCutouts.Count == 0, "The old committed cut-out remained selected.");
        Require(viewModel.PrimarySelectedCutout is null, "The primary selection still points at the old cut-out.");
    }

    private static void SavedShapeSelectorsStaySynchronized()
    {
        var viewModel = CreateViewModel();
        var first = CreateSavedShape("First", 0);
        var second = CreateSavedShape("Second", 10);
        var third = CreateSavedShape("Third", 20);
        viewModel.Project.SavedShapes.Add(first);
        viewModel.Project.SavedShapes.Add(second);
        viewModel.Project.SavedShapes.Add(third);

        viewModel.SelectedSavedShape = third;
        viewModel.SelectedShapeLibraryOption = viewModel.ShapeLibraryOptions.Single(
            option => option.SavedShape?.Id == third.Id);
        viewModel.DeleteSelectedSavedShapeCommand.Execute(null);

        Require(ReferenceEquals(viewModel.SelectedSavedShape, second), "The manager did not select the adjacent saved shape.");
        Require(
            ReferenceEquals(viewModel.SelectedShapeLibraryOption?.SavedShape, second),
            "The placement list selected a different saved shape.");
    }

    private static void ActiveOutlineSwitchIsUndoable()
    {
        var viewModel = CreateViewModel();
        var cutout = CreateCutout(
            "Committed",
            new PointF(5, 5),
            new PointF(15, 5),
            new PointF(15, 15),
            new PointF(5, 15));
        viewModel.Project.Cutouts.Add(cutout);
        viewModel.SetActiveSelection(CreateSquareGeometry(25));

        viewModel.SelectSingleCutout(cutout);
        Require(!viewModel.HasActiveSelection, "Selecting a committed cut-out did not switch away from the active outline.");

        viewModel.UndoCommand.Execute(null);
        Require(viewModel.HasActiveSelection, "Undo did not restore the active outline.");
        Require(viewModel.PrimarySelectedCutout is null, "Undo restored both mutually exclusive selection types.");
    }

    private static void MultipleCutoutsAreNotBrushTarget()
    {
        var viewModel = CreateViewModel();
        var first = CreateCutout(
            "First",
            new PointF(0, 0),
            new PointF(10, 0),
            new PointF(10, 10),
            new PointF(0, 10));
        var second = CreateCutout(
            "Second",
            new PointF(20, 20),
            new PointF(30, 20),
            new PointF(30, 30),
            new PointF(20, 30));
        viewModel.Project.Cutouts.Add(first);
        viewModel.Project.Cutouts.Add(second);
        viewModel.SetSelectedCutouts([first, second]);

        Require(!viewModel.HasBrushTarget, "Multiple selected cut-outs were treated as one brush target.");
        Require(
            viewModel.BrushTargetLabel.Contains("select one", StringComparison.OrdinalIgnoreCase),
            "The brush target guidance is unclear for multiple selections.");
    }

    private static void SavedShapeRenameIsUndoable()
    {
        var viewModel = CreateViewModel();
        var shape = CreateSavedShape("Original Shape", 0);
        viewModel.Project.SavedShapes.Add(shape);
        viewModel.SelectedSavedShape = shape;
        viewModel.SavedShapeNameDraft = "Useful Shape";

        viewModel.RenameSavedShapeCommand.Execute(null);
        Require(shape.Name == "Useful Shape", "The saved shape was not renamed.");

        viewModel.UndoCommand.Execute(null);
        Require(
            viewModel.Project.SavedShapes.Single().Name == "Original Shape",
            "Undo did not restore the saved-shape name.");
    }

    private static void CutoutRenameIsUndoable()
    {
        var viewModel = CreateViewModel();
        var cutout = CreateCutout(
            "Original Cut-out",
            new PointF(0, 0),
            new PointF(10, 0),
            new PointF(10, 10),
            new PointF(0, 10));
        viewModel.Project.Cutouts.Add(cutout);
        viewModel.SelectSingleCutout(cutout);
        viewModel.SelectedCutoutNameDraft = "Button Icon";

        viewModel.RenameSelectedCutoutCommand.Execute(null);
        Require(cutout.Name == "Button Icon", "The committed cut-out was not renamed.");

        viewModel.UndoCommand.Execute(null);
        Require(
            viewModel.Project.Cutouts.Single().Name == "Original Cut-out",
            "Undo did not restore the cut-out name.");
    }

    private static void ScrollBarTemplatePreservesControlState()
    {
        var window = new MainWindow(CreateViewModel());
        try
        {
            var style = window.TryFindResource(typeof(ScrollBar)) as Style;
            Require(style is not null, "The application scrollbar style was not found.");

            var scrollBar = new ScrollBar
            {
                Style = style,
                Orientation = Orientation.Vertical,
                Minimum = 3,
                Maximum = 103,
                Value = 43,
                ViewportSize = 25,
            };
            Require(scrollBar.ApplyTemplate(), "The custom scrollbar template did not load.");
            var track = scrollBar.Template.FindName("PART_Track", scrollBar) as Track;

            Require(track is not null, "The custom scrollbar is missing PART_Track.");
            Require(track!.Orientation == Orientation.Vertical, "The vertical scrollbar became horizontal.");
            Require(track.Minimum == 3 && track.Maximum == 103, "The scrollbar range was not passed to its track.");
            Require(track.Value == 43, "The scrollbar value was not passed to its track.");
            Require(track.ViewportSize == 25, "The scrollbar viewport size was not passed to its track.");
        }
        finally
        {
            window.Close();
        }
    }

    private static void GalleryLoadsInBothAppearances()
    {
        var gallery = new CutoutGalleryWindow(lightMode: true);
        gallery.ApplyTheme(lightMode: false);
        gallery.ApplyTheme(lightMode: true);
        gallery.CloseForShutdown();
    }

    private static CutoutModel CreateCutout(string name, params PointF[] points)
    {
        var geometry = new PathGeometryModel
        {
            Type = "path",
            Mode = "freehand",
            Closed = true,
            Points = points.ToList(),
        };
        return new CutoutModel
        {
            Name = name,
            Geometry = geometry,
            BBox = GeometryHelper.ComputeBBox(geometry.Points),
            Export = new ExportOptionsModel
            {
                Scale = 1,
                TargetPixelSize = -1,
            },
        };
    }

    private static SavedShapeModel CreateSavedShape(string name, float offset)
    {
        var geometry = CreateSquareGeometry(offset);
        return new SavedShapeModel
        {
            Name = name,
            Geometry = geometry,
            BBox = GeometryHelper.ComputeBBox(geometry.Points),
        };
    }

    private static PathGeometryModel CreateSquareGeometry(float offset)
    {
        return new PathGeometryModel
        {
            Type = "path",
            Mode = "shape-rectangle",
            Closed = true,
            Points =
            [
                new PointF(offset, offset),
                new PointF(offset + 10, offset),
                new PointF(offset + 10, offset + 10),
                new PointF(offset, offset + 10),
            ],
        };
    }

    private static SKBitmap CreateSolidBitmap(int width, int height, SKColor color)
    {
        var bitmap = new SKBitmap(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        bitmap.Erase(color);
        return bitmap;
    }

    private static MainViewModel CreateViewModel()
    {
        return new MainViewModel(new InMemorySettingsService());
    }

    private static void ViewModelsUseInjectedInMemorySettings()
    {
        var settings = new InMemorySettingsService();
        var viewModel = new MainViewModel(settings);
        Require(settings.LoadCount == 1, "The injected settings store was not used during startup.");

        viewModel.IsLightMode = !viewModel.IsLightMode;
        Require(settings.SaveCount > 0, "Preference changes bypassed the injected settings store.");
    }

    private static void LongOperationsLockAndRestoreEditorCommands()
    {
        var viewModel = CreateViewModel();
        Require(viewModel.IsNotBusy, "A new editor started in a busy state.");

        Require(
            viewModel.TryBeginOperation("Working…", CancellationToken.None, out var operationToken),
            "The editor did not start a long operation.");
        Require(viewModel.IsBusy && !viewModel.IsNotBusy, "The busy state did not lock the editor.");
        Require(viewModel.CancelOperationCommand.CanExecute(null), "The cancellation command was not enabled.");

        viewModel.CancelCurrentOperation();
        Require(operationToken.IsCancellationRequested, "Cancellation was not forwarded to the active operation.");
        viewModel.CompleteOperation();

        Require(viewModel.IsNotBusy && !viewModel.IsBusy, "The editor did not leave the busy state.");
        Require(!viewModel.CancelOperationCommand.CanExecute(null), "Cancellation stayed enabled after completion.");
    }

    private sealed class InMemorySettingsService : ImageUiSlicer.Services.Contracts.ISettingsService
    {
        private AppSettings _settings = new();

        public int LoadCount { get; private set; }

        public int SaveCount { get; private set; }

        public AppSettings Load()
        {
            LoadCount++;
            return _settings;
        }

        public void Save(AppSettings settings)
        {
            SaveCount++;
            _settings = settings;
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
