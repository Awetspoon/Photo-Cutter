using System.IO;
using System.Collections.ObjectModel;
using ImageUiSlicer.CanvasEngine;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Services;
using ImageUiSlicer.ViewModels;
using SkiaSharp;

namespace ImageUiSlicer.Tests;

internal static partial class Program
{
    private static void VisibleActionWordingStaysConsistent()
    {
        using var source = CreateSolidBitmap(60, 60, SKColors.Coral);
        var viewModel = new MainViewModel();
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
                },
                Cutouts = new ObservableCollection<CutoutModel> { cutout },
                SavedShapes = new ObservableCollection<SavedShapeModel> { savedShape },
            };

            var service = new ProjectService();
            service.Save(project, projectPath);
            var loaded = service.Load(projectPath);

            Require(loaded.CreatedUtc == createdUtc, "The workspace creation date was lost.");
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

    private static void SavedShapePlacementKeepsExactSize()
    {
        using var bitmap = CreateSolidBitmap(200, 200, SkiaSharp.SKColors.Coral);
        var viewModel = new MainViewModel();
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
        var viewModel = new MainViewModel();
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
}
