using System.IO;
using System.Collections.ObjectModel;
using ImageUiSlicer.CanvasEngine;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;
using ImageUiSlicer.ViewModels;
using ImageUiSlicer.Views;
using SkiaSharp;

namespace ImageUiSlicer.Tests;

internal static partial class Program
{
    private static void VisibleActionWordingStaysConsistent()
    {
        using var source = CreateSolidBitmap(60, 60, SKColors.Coral);
        var viewModel = CreateViewModel();
        viewModel.ApplyImageProject("wording-check.png", source);

        viewModel.SetActiveTool(CanvasTool.BrushAdd);
        Require(viewModel.StatusText.StartsWith("Add to Edge", StringComparison.Ordinal), "The Add to Edge status uses a different action name.");
        viewModel.SetActiveTool(CanvasTool.BrushErase);
        Require(viewModel.StatusText.StartsWith("Remove from Edge", StringComparison.Ordinal), "The Remove from Edge status uses a different action name.");

        var cutout = CreateCutout(
            "Badge",
            new PointF(5, 5),
            new PointF(25, 5),
            new PointF(25, 25),
            new PointF(5, 25));
        viewModel.Project.Cutouts.Add(cutout);
        viewModel.SetSelectedCutouts(new[] { cutout });
        Require(viewModel.DuplicateSelectedCutoutCommand.CanExecute(null), "Place Copy was not available for one selected cut-out.");
        viewModel.DuplicateSelectedCutoutCommand.Execute(null);
        Require(viewModel.StatusText.StartsWith("Placed a copy", StringComparison.Ordinal), "Place Copy reported unrelated duplicate wording.");
    }

    private static void MovementClampingPreservesImageBoundaries()
    {
        PointF[] points =
        [
            new(0.5f, 2.5f),
            new(9.5f, 2.5f),
            new(9.5f, 12.5f),
            new(0.5f, 12.5f),
        ];

        var precise = GeometryMovementPolicy.Clamp(points, -4f, 20f, 20, 20);
        Require(Math.Abs(precise.Dx - -0.5f) < 0.001f, "Precise movement crossed the left image boundary.");
        Require(Math.Abs(precise.Dy - 7.5f) < 0.001f, "Precise movement crossed the bottom image boundary.");

        var integer = GeometryMovementPolicy.ClampInteger(points, -1, 20, 20, 20);
        Require(integer.Dx == 0, "Integer nudging introduced an unexpected half-pixel move.");
        Require(integer.Dy == 7, "Integer nudging did not preserve its whole-pixel boundary rule.");
    }

    private static void WorkspaceRoundTripPreservesCompatibleData()
    {
        var projectPath = Path.Combine(Path.GetTempPath(), $"photo-cutter-roundtrip-{Guid.NewGuid():N}.iusproj");
        var createdUtc = new DateTime(2025, 4, 3, 2, 1, 0, DateTimeKind.Utc);
        try
        {
            var cutout = CreateCutout(
                "Legacy details",
                new PointF(10, 10),
                new PointF(30, 10),
                new PointF(30, 30),
                new PointF(10, 30));
            cutout.Notes = "kept for older workspaces";
            cutout.AutoConfidence = 0.75;
            cutout.Export.Format = "legacy-value";
            cutout.Export.Padding = 4;

            var savedShape = CreateSavedShape("Exact twenty", 0);
            var project = new ProjectModel
            {
                ProjectName = "Round trip",
                CreatedUtc = createdUtc,
                SourceImage = new SourceImageModel
                {
                    Path = "source.png",
                    PixelWidth = 100,
                    PixelHeight = 100,
                    FileSizeBytes = 12345,
                    ContentSha256 = new string('a', 64),
                },
                ExportSettings = new ProjectExportSettingsModel
                {
                    Preset = "uiAssets",
                    NamingMode = "cutoutNames",
                    Prefix = "ui_",
                },
                Cutouts = new ObservableCollection<CutoutModel> { cutout },
                SavedShapes = new ObservableCollection<SavedShapeModel> { savedShape },
            };

            var service = new ProjectService();
            service.Save(project, projectPath);
            var loaded = service.Load(projectPath);

            Require(loaded.CreatedUtc == createdUtc, "The workspace creation date was lost.");
            Require(loaded.SourceImage.FileSizeBytes == 12345, "The source image file size was lost.");
            Require(loaded.SourceImage.ContentSha256 == new string('a', 64), "The source image fingerprint was lost.");
            Require(loaded.ExportSettings.Preset == "uiAssets", "The workspace export preset was lost.");
            Require(loaded.ExportSettings.NamingMode == "cutoutNames", "The workspace naming mode was lost.");
            Require(loaded.ExportSettings.Prefix == "ui_", "The workspace export prefix was lost.");
            Require(loaded.Cutouts.Single().Notes == cutout.Notes, "Legacy cut-out notes were lost.");
            Require(loaded.Cutouts.Single().AutoConfidence == cutout.AutoConfidence, "Legacy confidence data was lost.");
            Require(loaded.Cutouts.Single().Export.Format == "png", "The legacy output format was not safely normalised to PNG.");
            Require(loaded.Cutouts.Single().Export.Padding == 4, "Cut-out padding changed during the round trip.");
            Require(loaded.SavedShapes.Single().BBox == savedShape.BBox, "The exact saved-shape size changed during the round trip.");
        }
        finally
        {
            File.Delete(projectPath);
        }
    }

    private static void WorkspaceExportSettingsStayWithWorkspace()
    {
        var projectPath = Path.Combine(Path.GetTempPath(), $"photo-cutter-export-settings-{Guid.NewGuid():N}.iusproj");
        try
        {
            using var source = CreateSolidBitmap(40, 30, SKColors.CornflowerBlue);
            var viewModel = CreateViewModel();
            viewModel.ApplyImageProject("workspace-export-settings.png", source.Copy());
            viewModel.ExportPreset = "sprites";
            viewModel.SaveProject(projectPath);

            var loaded = new ProjectService().Load(projectPath);
            var reopenedViewModel = CreateViewModel();
            reopenedViewModel.ExportPreset = "icons";
            reopenedViewModel.ApplyLoadedProject(loaded, source.Copy(), projectPath);

            Require(reopenedViewModel.ExportPreset == "sprites", "A different session's preset replaced the workspace preset.");
            Require(reopenedViewModel.ExportNamingMode == "autoNumbered", "The workspace naming mode was not restored.");
            Require(reopenedViewModel.ExportPrefix == "spr_", "The workspace export prefix was not restored.");
        }
        finally
        {
            if (File.Exists(projectPath))
            {
                File.Delete(projectPath);
            }
        }
    }

    private static void UnsafeWorkspacePaddingIsRepaired()
    {
        var projectPath = Path.Combine(Path.GetTempPath(), $"photo-cutter-padding-{Guid.NewGuid():N}.iusproj");
        try
        {
            var cutout = CreateCutout(
                "Unsafe padding",
                new PointF(2, 2),
                new PointF(18, 2),
                new PointF(18, 18),
                new PointF(2, 18));
            cutout.Export.Padding = int.MaxValue;
            var project = new ProjectModel
            {
                ProjectName = "Padding repair",
                SourceImage = new SourceImageModel { Path = "padding.png", PixelWidth = 20, PixelHeight = 20 },
                Defaults = new ExportOptionsModel { Padding = int.MaxValue, TargetPixelSize = -1 },
                Cutouts = new ObservableCollection<CutoutModel> { cutout },
            };

            var service = new ProjectService();
            service.Save(project, projectPath);
            var result = service.LoadWithReport(projectPath);

            Require(result.WasRepaired, "Unsafe workspace padding was changed without reporting a repair.");
            Require(result.Project.Defaults.Padding == ExportOptionsPolicy.MaxPadding, "Default padding was not safely bounded.");
            Require(result.Project.Cutouts.Single().Export.Padding == ExportOptionsPolicy.MaxPadding, "Cut-out padding was not safely bounded.");

            using var source = CreateSolidBitmap(20, 20, SKColors.Coral);
            var previewFactory = new ImageUiSlicer.Presentation.Preview.CutoutPreviewFactory();
            _ = previewFactory.BuildPreviewImage(source, result.Project.Cutouts.Single());
        }
        finally
        {
            if (File.Exists(projectPath))
            {
                File.Delete(projectPath);
            }
        }
    }

    private static void FailedWorkspaceSavePreservesProjectState()
    {
        var previousModifiedUtc = new DateTime(2025, 7, 6, 5, 4, 3, DateTimeKind.Utc);
        var project = new ProjectModel
        {
            ProjectName = "Unsaved state",
            ProjectFilePath = "existing-workspace.iusproj",
            ModifiedUtc = previousModifiedUtc,
        };
        var failed = false;
        try
        {
            new ProjectService().Save(project, Path.Combine(Path.GetTempPath(), "invalid\0workspace.iusproj"));
        }
        catch
        {
            failed = true;
        }

        Require(failed, "The invalid save path unexpectedly succeeded.");
        Require(project.ProjectFilePath == "existing-workspace.iusproj", "A failed save replaced the live workspace path.");
        Require(project.ModifiedUtc == previousModifiedUtc, "A failed save changed the live workspace timestamp.");
    }

    private static void BackgroundLoadedWorkspaceTransfersToEditor()
    {
        var projectPath = Path.Combine(Path.GetTempPath(), $"photo-cutter-thread-{Guid.NewGuid():N}.iusproj");
        try
        {
            var cutout = CreateCutout(
                "Thread transfer",
                new PointF(2, 2),
                new PointF(20, 2),
                new PointF(20, 20),
                new PointF(2, 20));
            var project = new ProjectModel
            {
                ProjectName = "Thread transfer",
                SourceImage = new SourceImageModel { Path = "thread-transfer.png", PixelWidth = 32, PixelHeight = 24 },
                Cutouts = new ObservableCollection<CutoutModel> { cutout },
                SavedShapes = new ObservableCollection<SavedShapeModel> { CreateSavedShape("Saved", 0) },
            };
            var service = new ProjectService();
            service.Save(project, projectPath);
            var loaded = Task.Run(() => service.LoadWithReport(projectPath)).GetAwaiter().GetResult();
            using var source = CreateSolidBitmap(32, 24, SKColors.CornflowerBlue);
            var viewModel = CreateViewModel();
            var window = new MainWindow(viewModel)
            {
                ShowActivated = false,
                ShowInTaskbar = false,
                Opacity = 0,
            };
            try
            {
                window.Show();
                window.UpdateLayout();
                viewModel.ApplyLoadedProject(loaded.Project, source.Copy(), projectPath);
                window.UpdateLayout();
                Require(viewModel.Project.Cutouts.Count == 1, "The background-loaded cut-out collection was not accepted.");
                Require(viewModel.Project.SavedShapes.Count == 1, "The background-loaded saved-shape collection was not accepted.");
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            if (File.Exists(projectPath))
            {
                File.Delete(projectPath);
            }
        }
    }

    private static void OffImageActiveSelectionCannotBeCommitted()
    {
        using var source = CreateSolidBitmap(50, 50, SKColors.Coral);
        var viewModel = CreateViewModel();
        viewModel.ApplyImageProject("commit-boundary.png", source.Copy());
        viewModel.SetActiveSelection(new PathGeometryModel
        {
            Type = "path",
            Mode = "freehand",
            Closed = true,
            Points =
            [
                new PointF(100, 100),
                new PointF(120, 100),
                new PointF(120, 120),
                new PointF(100, 120),
            ],
        });

        Require(viewModel.CommitSelectionCommand.CanExecute(null), "The commit boundary test did not create an active outline.");
        viewModel.CommitSelectionCommand.Execute(null);

        Require(viewModel.Project.Cutouts.Count == 0, "An outline outside the source image was committed.");
        Require(viewModel.HasActiveSelection, "A rejected outline was discarded instead of remaining available to move.");
        Require(
            viewModel.StatusText.Contains("outside", StringComparison.OrdinalIgnoreCase),
            "The rejected outline did not explain why it could not be saved.");
    }

    private static void SavedShapePlacementKeepsExactSize()
    {
        using var bitmap = CreateSolidBitmap(200, 200, SkiaSharp.SKColors.Coral);
        var viewModel = CreateViewModel();
        viewModel.ApplyImageProject("placement.png", bitmap.Copy());

        var savedShape = CreateSavedShape("Exact shape", 0);
        viewModel.Project.SavedShapes.Add(savedShape);
        viewModel.SelectedShapeLibraryOption = viewModel.ShapeLibraryOptions.Single(
            option => option.SavedShape?.Id == savedShape.Id);

        var placed = viewModel.TryPlaceSelectedSavedShapeAt(new PointF(100, 100));

        Require(placed, "The saved shape was not accepted for placement.");
        Require(viewModel.HasActiveSelection, "Placement did not create an active outline.");
        Require(
            viewModel.ActiveSelection.BBox.W == savedShape.BBox.W &&
            viewModel.ActiveSelection.BBox.H == savedShape.BBox.H,
            "Saved-shape placement silently resized the geometry.");
    }

    private static void CutoutOrderingDoesNotMoveGeometry()
    {
        var viewModel = CreateViewModel();
        var first = CreateCutout(
            "First",
            new PointF(1, 1),
            new PointF(11, 1),
            new PointF(11, 11),
            new PointF(1, 11));
        var second = CreateCutout(
            "Second",
            new PointF(20, 20),
            new PointF(30, 20),
            new PointF(30, 30),
            new PointF(20, 30));
        var originalGeometry = first.Geometry.DeepClone();

        viewModel.Project.Cutouts.Add(first);
        viewModel.Project.Cutouts.Add(second);
        viewModel.SelectSingleCutout(first);
        Require(viewModel.MoveDownCommand.CanExecute(null), "The down-order command was unavailable.");
        viewModel.MoveDownCommand.Execute(null);

        Require(ReferenceEquals(viewModel.Project.Cutouts[1], first), "The cut-out did not move later in export order.");
        Require(
            first.Geometry.Points.SequenceEqual(originalGeometry.Points),
            "Changing export order moved the cut-out on the image.");

        viewModel.UndoCommand.Execute(null);
        Require(viewModel.Project.Cutouts[0].Name == "First", "Undo did not restore the original export order.");
    }

    private static void UndoHistoryAppliesGeometryMemoryBudget()
    {
        const int pointCount = 200_000;
        var points = Enumerable.Range(0, pointCount)
            .Select(index =>
            {
                var angle = index * (MathF.PI * 2f / pointCount);
                return new PointF(100f + (MathF.Cos(angle) * 50f), 100f + (MathF.Sin(angle) * 50f));
            })
            .ToList();
        var geometry = new PathGeometryModel
        {
            Type = "path",
            Mode = "freehand",
            Closed = true,
            Points = points,
        };
        var cutout = new CutoutModel
        {
            Name = "Dense outline",
            Geometry = geometry,
            BBox = GeometryHelper.ComputeBBox(points),
        };
        var viewModel = CreateViewModel();
        viewModel.Project.Cutouts.Add(cutout);
        viewModel.SelectSingleCutout(cutout);

        foreach (var name in new[] { "Dense one", "Dense two", "Dense three" })
        {
            viewModel.SelectedCutoutNameDraft = name;
            viewModel.RenameSelectedCutoutCommand.Execute(null);
        }

        var undoStack = typeof(MainViewModel)
            .GetField("_undoStack", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.GetValue(viewModel);
        var retainedCount = (int?)undoStack?.GetType().GetProperty("Count")?.GetValue(undoStack);
        Require(retainedCount is > 0 and <= 2, "Dense geometry retained an unbounded number of full history snapshots.");

        viewModel.UndoCommand.Execute(null);
        Require(viewModel.Project.Cutouts.Single().Name == "Dense two", "The memory budget broke the most recent undo step.");
    }
}
