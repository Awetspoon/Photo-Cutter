using System.Windows;
using System.Windows.Input;

namespace ImageUiSlicer.Views;

public partial class MainWindow
{
    private void MainWindow_Deactivated(object? sender, EventArgs e)
    {
        ResetPolygonEscapeHold();
    }

    private void MainWindow_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || (!_polygonEscapeHoldPending && !_polygonEscapeHoldTriggered))
        {
            return;
        }

        var shouldUndo = _polygonEscapeHoldPending && !_polygonEscapeHoldTriggered;
        ResetPolygonEscapeHold();
        if (shouldUndo && CanvasHost.UndoPendingPolygonPoint())
        {
            CanvasHost.FocusCanvas();
        }

        e.Handled = true;
    }

    private void BeginPolygonEscapeHold()
    {
        if (_polygonEscapeHoldPending || _polygonEscapeHoldTriggered)
        {
            return;
        }

        _polygonEscapeHoldPending = true;
        _polygonEscapeHoldTriggered = false;
        _polygonEscapeHoldTimer.Stop();
        _polygonEscapeHoldTimer.Start();
        VM.StatusText = $"Release Esc to remove the last line. Hold Esc for {PolygonEscapeClearHoldMilliseconds / 1000} seconds to clear the whole Click Around shape.";
    }

    private void PolygonEscapeHoldTimer_Tick(object? sender, EventArgs e)
    {
        _polygonEscapeHoldTimer.Stop();

        if (!_polygonEscapeHoldPending || !CanvasHost.HasPendingPolygon)
        {
            _polygonEscapeHoldPending = false;
            _polygonEscapeHoldTriggered = false;
            return;
        }

        _polygonEscapeHoldPending = false;
        _polygonEscapeHoldTriggered = CanvasHost.ClearPendingPolygon();
        if (_polygonEscapeHoldTriggered)
        {
            CanvasHost.FocusCanvas();
        }
    }

    private void ResetPolygonEscapeHold()
    {
        _polygonEscapeHoldTimer.Stop();
        _polygonEscapeHoldPending = false;
        _polygonEscapeHoldTriggered = false;
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (VM.IsBusy)
        {
            if (e.Key == Key.Escape)
            {
                VM.CancelCurrentOperation();
                e.Handled = true;
            }

            return;
        }

        var isCanvasFocused = CanvasHost.IsKeyboardFocusWithin;
        if (isCanvasFocused && e.Key == Key.Escape && (CanvasHost.HasPendingPolygon || _polygonEscapeHoldPending || _polygonEscapeHoldTriggered))
        {
            if (!_polygonEscapeHoldPending && !_polygonEscapeHoldTriggered && !e.IsRepeat)
            {
                BeginPolygonEscapeHold();
            }

            e.Handled = true;
            return;
        }

        if (isCanvasFocused && CanvasHost.HandleEditorKey(e.Key))
        {
            e.Handled = true;
            return;
        }

        var modifiers = Keyboard.Modifiers;

        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            switch (e.Key)
            {
                case Key.O:
                    OpenWorkspace_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                    return;
                case Key.S:
                    SaveProjectInteractive(forceSaveAs: modifiers.HasFlag(ModifierKeys.Shift));
                    e.Handled = true;
                    return;
                case Key.D0:
                    FitView_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                    return;
                case Key.D1:
                    ZoomActual_Click(this, new RoutedEventArgs());
                    e.Handled = true;
                    return;
                case Key.A when isCanvasFocused:
                    SelectAllCutouts();
                    e.Handled = true;
                    return;
                case Key.D when !modifiers.HasFlag(ModifierKeys.Shift) && isCanvasFocused:
                    if (VM.DuplicateSelectedCutoutCommand.CanExecute(null))
                    {
                        VM.DuplicateSelectedCutoutCommand.Execute(null);
                        CanvasHost.FocusCanvas();
                    }

                    e.Handled = true;
                    return;
                case Key.Z when isCanvasFocused:
                    if (VM.UndoCommand.CanExecute(null))
                    {
                        VM.UndoCommand.Execute(null);
                    }

                    e.Handled = true;
                    return;
                case Key.Y when isCanvasFocused:
                    if (VM.RedoCommand.CanExecute(null))
                    {
                        VM.RedoCommand.Execute(null);
                    }

                    e.Handled = true;
                    return;
            }
        }

        if (e.Key == Key.F11)
        {
            TogglePreviewFocus_Click(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (!isCanvasFocused)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.V:
                VM.IsSelectTool = true;
                e.Handled = true;
                break;
            case Key.L:
                VM.IsLassoTool = true;
                e.Handled = true;
                break;
            case Key.P:
                VM.IsPolygonTool = true;
                e.Handled = true;
                break;
            case Key.S:
                VM.IsShapeTool = true;
                e.Handled = true;
                break;
            case Key.B:
                VM.IsBrushAddTool = true;
                e.Handled = true;
                break;
            case Key.E:
                VM.IsBrushEraseTool = true;
                e.Handled = true;
                break;
            case Key.Delete:
                DeleteSelected_Click(this, new RoutedEventArgs());
                e.Handled = true;
                break;
            case Key.Left:
                e.Handled = HandleNudge(-GetNudgeStep(modifiers), 0);
                break;
            case Key.Right:
                e.Handled = HandleNudge(GetNudgeStep(modifiers), 0);
                break;
            case Key.Up:
                e.Handled = HandleNudge(0, -GetNudgeStep(modifiers));
                break;
            case Key.Down:
                e.Handled = HandleNudge(0, GetNudgeStep(modifiers));
                break;
        }
    }

    private int GetNudgeStep(ModifierKeys modifiers) => modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1;
}
