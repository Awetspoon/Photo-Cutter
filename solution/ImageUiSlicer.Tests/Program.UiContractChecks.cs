using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ImageUiSlicer.CanvasEngine;
using ImageUiSlicer.CanvasEngine.Freehand;
using ImageUiSlicer.CanvasEngine.Contracts;
using ImageUiSlicer.Models;
using ImageUiSlicer.ViewModels;
using ImageUiSlicer.Views;
using ImageUiSlicer.Views.Components;
using SkiaSharp;

namespace ImageUiSlicer.Tests;

internal static partial class Program
{
    private static void FreehandResponseModesPreserveCursorAlignment()
    {
        foreach (var response in Enum.GetValues<FreehandResponse>())
        {
            var points = new List<PointF> { new(0, 0), new(2, 1) };
            var pointer = new PointF(5, 3);
            Require(
                FreehandPathProcessor.TryAddPoint(points, pointer, response, FreehandSmoothing.High),
                $"{response} response rejected a valid pointer movement.");
            Require(points[^1] == pointer, $"{response} response allowed the line to lag behind the pointer.");
        }

        var balanced = new List<PointF> { new(0, 0) };
        var precise = new List<PointF> { new(0, 0) };
        Require(!FreehandPathProcessor.TryAddPoint(
                balanced, new PointF(0.5f, 0), FreehandResponse.Balanced, FreehandSmoothing.Low),
            "Balanced response stopped filtering tiny movements.");
        Require(FreehandPathProcessor.TryAddPoint(
                precise, new PointF(0.5f, 0), FreehandResponse.Balanced, FreehandSmoothing.Low, precisionOverride: true),
            "Holding Shift did not enable the temporary precise response.");
        Require(!FreehandPathProcessor.TryAddPoint(
                precise, precise[^1], FreehandResponse.Direct, FreehandSmoothing.Low, force: true),
            "Releasing over the last point added a duplicate freehand point.");

        foreach (var viewScale in new[] { 0.25f, 1f, 5f, 10f, 32f })
        {
            var accepted = new List<PointF> { new(0, 0) };
            var rejected = new List<PointF> { new(0, 0) };
            Require(
                FreehandPathProcessor.TryAddPoint(
                    accepted,
                    new PointF(2f / viewScale, 0),
                    FreehandResponse.Balanced,
                    FreehandSmoothing.Low,
                    viewScale),
                $"Balanced response rejected the same 2 px movement at {viewScale:0.##}x zoom.");
            Require(
                !FreehandPathProcessor.TryAddPoint(
                    rejected,
                    new PointF(1f / viewScale, 0),
                    FreehandResponse.Balanced,
                    FreehandSmoothing.Low,
                    viewScale),
                $"Balanced response stopped filtering the same 1 px movement at {viewScale:0.##}x zoom.");
        }

        var viewModel = CreateViewModel();
        Require(viewModel.FreehandResponseOptions.SequenceEqual(Enum.GetValues<FreehandResponse>()),
            "A freehand response choice is missing from View Settings.");
        Require(viewModel.FreehandSmoothingOptions.SequenceEqual(Enum.GetValues<FreehandSmoothing>()),
            "A freehand smoothing choice is missing from View Settings.");
    }

    private static void InterruptedFreehandGestureIsCancelled()
    {
        using var source = CreateSolidBitmap(100, 100, SKColors.Coral);
        using var renderTarget = new SKBitmap(200, 200, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(renderTarget);
        var viewModel = CreateViewModel();
        viewModel.ApplyImageProject("interrupted-drawing.png", source.Copy());
        viewModel.SetCanvasView(1, 0, 0);

        var controller = new CanvasController();
        controller.Attach(viewModel);
        controller.Render(canvas, 200, 200);
        controller.OnMouseDown(new Point(60, 60), System.Windows.Input.ModifierKeys.None, 1);
        controller.OnMouseMove(new Point(80, 60), leftButtonPressed: true, panButtonPressed: false, System.Windows.Input.ModifierKeys.None);
        controller.OnMouseMove(new Point(80, 80), leftButtonPressed: true, panButtonPressed: false, System.Windows.Input.ModifierKeys.None);

        controller.OnMouseLeave();
        controller.OnMouseUp(new Point(60, 80));

        Require(!viewModel.HasActiveSelection, "A lost pointer capture committed a partial Draw Around outline.");
        Require(
            viewModel.StatusText.Contains("cancelled", StringComparison.OrdinalIgnoreCase),
            "Interrupted drawing did not explain that the temporary line was cancelled.");
    }

    private static void CompactHeaderProtectsPhotoPreviewSpace()
    {
        const double maxTwoRowHeaderHeight = 104;
        const double wideHeaderContractWidth = 1436;
        var window = new MainWindow(CreateViewModel())
        {
            Width = 1460,
            Height = 780,
            ShowActivated = false,
            ShowInTaskbar = false,
            Opacity = 0,
        };
        try
        {
            window.Show();
            window.UpdateLayout();

            var header = FindLogicalChildren<EditorHeader>(window).Single();
            header.Width = wideHeaderContractWidth;
            window.UpdateLayout();
            var cutTools = (StackPanel)header.FindName("CutToolsGroup");
            var viewTools = (StackPanel)header.FindName("ViewToolsGroup");
            var compactHeaderHeight = header.ActualHeight;
            Require(
                compactHeaderHeight <= maxTwoRowHeaderHeight,
                $"The two-row header grew back to {compactHeaderHeight:0.#} px.");
            Require(
                Math.Abs(cutTools.TranslatePoint(new Point(), header).Y -
                         viewTools.TranslatePoint(new Point(), header).Y) < 1,
                "Cut and View controls did not share the compact toolbar line.");

            var toolButtons = FindLogicalChildren<RadioButton>(header)
                .Where(button => button.Content is string content &&
                                 content is "Select & Move" or "Draw Around" or "Click Around" or "Shape Cut")
                .ToList();
            Require(toolButtons.Count == 4, "The compact header lost a cut tool.");
            Require(toolButtons.All(button => button.ActualHeight <= 30), "A cut tool became tall again.");
            Require(toolButtons.All(button => button.ActualWidth >= 88), "A cut tool became too narrow to scan quickly.");

            ((MainViewModel)window.DataContext).IsShapeTool = true;
            window.UpdateLayout();
            Require(
                header.ActualHeight <= compactHeaderHeight + 1,
                "Showing the Shape Cut selector added an unnecessary header row at normal width.");
        }
        finally
        {
            window.Close();
        }
    }

    private static void CutToolsUsePlainEnglishAndFiveLensLevels()
    {
        var window = new MainWindow(CreateViewModel());
        try
        {
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.Opacity = 0;
            window.Show();
            window.UpdateLayout();

            var toolLabels = FindLogicalChildren<RadioButton>(window)
                .Select(button => button.Content as string)
                .Where(label => !string.IsNullOrWhiteSpace(label))
                .ToHashSet(StringComparer.Ordinal);
            Require(toolLabels.Contains("Draw Around"), "The freehand tool lost its plain-English name.");
            Require(toolLabels.Contains("Click Around"), "The point-by-point tool lost its plain-English name.");
            Require(toolLabels.Contains("Shape Cut"), "The ready-shape tool lost its plain-English name.");
            Require(!toolLabels.Contains("Lasso") && !toolLabels.Contains("Polygon"), "Technical tool names returned to the visible toolbar.");

            var buttonLabels = FindLogicalChildren<Button>(window)
                .Select(button => button.Content as string)
                .Where(label => !string.IsNullOrWhiteSpace(label))
                .ToHashSet(StringComparer.Ordinal);
            Require(buttonLabels.Contains("Save as Reusable Shape"), "The saved-shape action no longer describes both valid sources.");
            Require(!buttonLabels.Contains("Save Current Outline as Shape"), "The misleading outline-only saved-shape label returned.");
            Require(buttonLabels.Contains("Fit"), "The simple Fit view control was removed.");
            Require(!buttonLabels.Contains("100%"), "The duplicate-looking 100% view button returned to the toolbar.");

            var viewModel = (MainViewModel)window.DataContext;
            Require(
                viewModel.PrecisionMagnifierZoomLevels.SequenceEqual(new[] { 5, 6, 7, 8, 10 }),
                "The precision lens no longer exposes its five controlled zoom levels.");
        }
        finally
        {
            window.Close();
        }
    }

    private static void OrderingControlsStayCompactAndCommandBound()
    {
        var window = new MainWindow(CreateViewModel());
        try
        {
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.Opacity = 0;
            window.Show();
            window.UpdateLayout();

            var buttons = FindLogicalChildren<Button>(window)
                .Where(button => button.Content is string content && content is "↑" or "↓")
                .ToList();

            Require(buttons.Count == 2, "The compact ordering arrows were not both present.");
            Require(buttons.All(button => button.Width <= 48), "An ordering arrow expanded back into a large button.");
            Require(buttons.All(button => button.Command is not null), "An ordering arrow lost its command binding.");
            Require(buttons.All(button => button.ToolTip is string text && text.Contains("export order", StringComparison.OrdinalIgnoreCase)),
                "An ordering arrow no longer explains its effect.");
        }
        finally
        {
            window.Close();
        }
    }

    private static void ThemePalettesExposeMatchingResources()
    {
        var dark = new ResourceDictionary
        {
            Source = new Uri("/ImageUiSlicer;component/Themes/DarkTheme.xaml", UriKind.RelativeOrAbsolute),
        };
        var light = new ResourceDictionary
        {
            Source = new Uri("/ImageUiSlicer;component/Themes/LightTheme.xaml", UriKind.RelativeOrAbsolute),
        };

        var darkKeys = dark.Keys.Cast<object>().ToHashSet();
        var lightKeys = light.Keys.Cast<object>().ToHashSet();
        Require(darkKeys.SetEquals(lightKeys), "Light and dark appearances no longer provide the same resource keys.");
    }

    private static void LightAppearanceAccentTextStaysReadable()
    {
        var light = new ResourceDictionary
        {
            Source = new Uri("/ImageUiSlicer;component/Themes/LightTheme.xaml", UriKind.RelativeOrAbsolute),
        };

        var panel = ((SolidColorBrush)light["PanelBrush"]).Color;
        var accent = ((SolidColorBrush)light["AccentBrush"]).Color;
        var alternateAccent = ((SolidColorBrush)light["AccentBrushAlt"]).Color;
        Require(ContrastRatio(accent, panel) >= 4.5, "The light-mode orange accent is too pale for text.");
        Require(ContrastRatio(alternateAccent, panel) >= 4.5, "The light-mode teal accent is too pale for text.");
    }

    private static void PaneBoundsProtectImagePreview()
    {
        var window = new MainWindow(CreateViewModel());
        try
        {
            var left = window.FindName("LeftPaneColumn") as ColumnDefinition ??
                       throw new InvalidOperationException("The cut-out pane column is missing.");
            var leftSplitter = window.FindName("LeftSplitterColumn") as ColumnDefinition ??
                               throw new InvalidOperationException("The left splitter column is missing.");
            var center = window.FindName("CanvasColumn") as ColumnDefinition ??
                         throw new InvalidOperationException("The preview column is missing.");
            var rightSplitter = window.FindName("RightSplitterColumn") as ColumnDefinition ??
                                throw new InvalidOperationException("The right splitter column is missing.");
            var right = window.FindName("RightPaneColumn") as ColumnDefinition ??
                        throw new InvalidOperationException("The Inspector column is missing.");
            Require(left.Width.Value == 220 && left.MinWidth == 208 && left.MaxWidth == 260,
                "The cut-out pane lost its compact resizing range.");
            Require(right.Width.Value == 240 && right.MinWidth == 220 && right.MaxWidth == 280,
                "The Inspector lost its compact resizing range.");
            Require(leftSplitter.Width.Value == 6,
                "The left resize handle no longer has its compact hit area.");
            Require(rightSplitter.Width.Value == 6,
                "The right resize handle no longer has its compact hit area.");
            Require(center.MinWidth >= 400,
                "The image preview can be collapsed by the pane splitters.");
            Require(window.MinWidth - 24 - left.MaxWidth - leftSplitter.Width.Value -
                    rightSplitter.Width.Value - right.MaxWidth >= center.MinWidth,
                "Both panes at maximum width can squeeze the protected preview at the minimum window size.");

            var viewModel = (MainViewModel)window.DataContext;
            var originalLeft = viewModel.LeftPaneWidth;
            var originalRight = viewModel.RightPaneWidth;
            var originalFocus = viewModel.IsPreviewFocusMode;
            try
            {
                viewModel.SetPreviewFocusMode(false);
                viewModel.StorePaneWidths(0, 1000);
                Require(viewModel.LeftPaneWidth == 208 && viewModel.RightPaneWidth == 280,
                    "Saved pane widths were not clamped to the visible resizing range.");

                viewModel.StorePaneWidths(double.NaN, double.PositiveInfinity);
                Require(viewModel.LeftPaneWidth == 220 && viewModel.RightPaneWidth == 240,
                    "Invalid saved pane widths did not return to safe defaults.");

                viewModel.StorePaneWidths(230, 250);
                viewModel.SetPreviewFocusMode(true);
                viewModel.StorePaneWidths(0, 0);
                Require(viewModel.LeftPaneWidth == 230 && viewModel.RightPaneWidth == 250,
                    "Focus Preview overwrote the remembered pane widths with collapsed values.");
            }
            finally
            {
                viewModel.SetPreviewFocusMode(false);
                viewModel.StorePaneWidths(originalLeft, originalRight);
                viewModel.SetPreviewFocusMode(originalFocus);
            }
        }
        finally
        {
            window.Close();
        }
    }

    private static void SidePanelControlsStayCompact()
    {
        var window = new MainWindow(CreateViewModel())
        {
            Width = 1000,
            Height = 620,
            ShowActivated = false,
            ShowInTaskbar = false,
            Opacity = 0,
        };
        var viewModel = (MainViewModel)window.DataContext;
        var originalLeft = viewModel.LeftPaneWidth;
        var originalRight = viewModel.RightPaneWidth;
        var originalFocus = viewModel.IsPreviewFocusMode;
        try
        {
            viewModel.SetPreviewFocusMode(false);
            viewModel.StorePaneWidths(208, 220);
            window.Show();
            window.UpdateLayout();

            var leftCard = (Border)window.FindName("LeftPaneCard");
            var rightCard = (Border)window.FindName("RightPaneCard");
            Require(leftCard.ActualWidth is >= 208 and <= 260,
                "The cut-out panel opened outside its safe width range.");
            Require(rightCard.ActualWidth is >= 220 and <= 280,
                "The Inspector opened outside its safe width range.");

            var panelButtons = FindLogicalChildren<Button>(leftCard)
                .Concat(FindLogicalChildren<Button>(rightCard))
                .ToList();
            Require(panelButtons.Count > 0 && panelButtons.All(button => button.MinHeight <= 28 && button.ActualHeight <= 30),
                "A side-panel action no longer matches the compact toolbar scale.");

            var panelTextBoxes = FindLogicalChildren<TextBox>(leftCard).ToList();
            Require(panelTextBoxes.Count == 2 && panelTextBoxes.All(textBox => textBox.MinHeight <= 28 && textBox.ActualHeight <= 30),
                "A side-panel name field no longer matches the compact toolbar scale.");

            var refinementTools = FindLogicalChildren<RadioButton>(rightCard).ToList();
            Require(refinementTools.Count == 2 && refinementTools.All(tool => tool.MinHeight <= 28 && tool.ActualHeight <= 30),
                "An Inspector refinement tool no longer matches the compact toolbar scale.");

            var tabs = FindLogicalChildren<TabItem>(leftCard).ToList();
            Require(tabs.Count == 2 && tabs.All(tab => tab.Padding.Top <= 3 && tab.Padding.Bottom <= 3 && tab.ActualHeight <= 30),
                "The side-panel tabs became oversized again.");

            var orderingButtons = panelButtons
                .Where(button => button.Content is string content && content is "↑" or "↓")
                .ToList();
            Require(orderingButtons.Count == 2 && orderingButtons.All(button => button.ActualWidth <= 30 && button.ActualHeight <= 30),
                "The cut-out ordering arrows became oversized again.");

            var panelText = FindLogicalChildren<TextBlock>(leftCard)
                .Concat(FindLogicalChildren<TextBlock>(rightCard))
                .ToList();
            var cutoutTitle = panelText.Single(text => text.Text.StartsWith("Cut-outs (", StringComparison.Ordinal));
            var inspectorTitle = panelText.Single(text => text.Text == "Inspector");
            Require(cutoutTitle.FontSize <= 15 && inspectorTitle.FontSize <= 15,
                "A side-panel heading became oversized again.");

            var wrappedHelpers = panelText
                .Where(text => text.Text is "Saved in export order." or
                                             "Adjust the current outline or cut-out." or
                                             "Add restores missing areas. Remove trims extra areas.")
                .ToList();
            Require(wrappedHelpers.Count == 3 && wrappedHelpers.All(text => text.TextWrapping == TextWrapping.Wrap),
                "A side-panel helper can clip instead of wrapping at the minimum width.");

            Require(panelButtons.Any(button => button.Content is string content && content == "Place Exact Copy"),
                "The compact exact-copy action is missing from the cut-out panel.");

            var focusButton = FindLogicalChildren<Button>(window)
                .Single(button => button.Content is string content && content == "Focus Preview");
            focusButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();
            Require(leftCard.Visibility == Visibility.Collapsed && rightCard.Visibility == Visibility.Collapsed,
                "Focus Preview did not collapse both side panels.");

            focusButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();
            Require(leftCard.Visibility == Visibility.Visible && rightCard.Visibility == Visibility.Visible &&
                    leftCard.ActualWidth == 208 && rightCard.ActualWidth == 220,
                "Restoring the panels lost their remembered safe widths.");
        }
        finally
        {
            viewModel.SetPreviewFocusMode(false);
            viewModel.StorePaneWidths(originalLeft, originalRight);
            viewModel.SetPreviewFocusMode(originalFocus);
            window.Close();
        }
    }

    private static double ContrastRatio(Color first, Color second)
    {
        static double Luminance(Color color)
        {
            static double Channel(byte value)
            {
                var normalized = value / 255d;
                return normalized <= 0.04045
                    ? normalized / 12.92
                    : Math.Pow((normalized + 0.055) / 1.055, 2.4);
            }

            return (0.2126 * Channel(color.R)) +
                   (0.7152 * Channel(color.G)) +
                   (0.0722 * Channel(color.B));
        }

        var firstLuminance = Luminance(first);
        var secondLuminance = Luminance(second);
        return (Math.Max(firstLuminance, secondLuminance) + 0.05) /
               (Math.Min(firstLuminance, secondLuminance) + 0.05);
    }

    private static void CanvasUsesEditorContract()
    {
        var attach = typeof(CanvasController).GetMethod(nameof(CanvasController.Attach));
        Require(attach is not null, "The canvas attach boundary was not found.");
        Require(
            attach!.GetParameters().Single().ParameterType == typeof(ICanvasEditorContext),
            "The canvas attach boundary no longer uses the editor contract.");
        Require(
            typeof(CanvasController)
                .GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .All(field => field.FieldType != typeof(MainViewModel)),
            "The canvas engine regained a direct MainViewModel dependency.");
    }

    private static IEnumerable<T> FindLogicalChildren<T>(DependencyObject root)
        where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root))
        {
            if (child is T match)
            {
                yield return match;
            }

            if (child is not DependencyObject dependencyObject)
            {
                continue;
            }

            foreach (var descendant in FindLogicalChildren<T>(dependencyObject))
            {
                yield return descendant;
            }
        }
    }
}
