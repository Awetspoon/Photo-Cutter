using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ImageUiSlicer.CanvasEngine;

namespace ImageUiSlicer.Views;

public partial class SkiaCanvasView : UserControl
{
    public static readonly DependencyProperty CanFinalizePendingPolygonProperty = DependencyProperty.Register(
        nameof(CanFinalizePendingPolygon),
        typeof(bool),
        typeof(SkiaCanvasView),
        new PropertyMetadata(false));

    private readonly CanvasController _controller = new();

    public SkiaCanvasView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => InvalidateCanvas();
        SizeChanged += (_, _) => InvalidateCanvas();
    }

    public void FitToView()
    {
        _controller.FitToView();
        InvalidateCanvas();
    }

    public void ZoomActualPixels()
    {
        _controller.ZoomActualPixels();
        InvalidateCanvas();
    }

    public void ZoomIn()
    {
        _controller.ZoomIn();
        InvalidateCanvas();
    }

    public void ZoomOut()
    {
        _controller.ZoomOut();
        InvalidateCanvas();
    }

    public bool HasPendingPolygon => _controller.HasPendingPolygon;

    public bool CanFinalizePendingPolygon
    {
        get => (bool)GetValue(CanFinalizePendingPolygonProperty);
        private set => SetValue(CanFinalizePendingPolygonProperty, value);
    }

    public bool HandleEditorKey(Key key)
    {
        var handled = _controller.HandleKey(key);
        if (handled)
        {
            UpdatePendingPolygonState();
            InvalidateCanvas();
        }

        return handled;
    }

    public bool TryFinalizePendingPolygon()
    {
        var handled = _controller.TryFinalizePendingPolygon();
        if (handled)
        {
            UpdatePendingPolygonState();
            InvalidateCanvas();
        }

        return handled;
    }

    public bool UndoPendingPolygonPoint()
    {
        var handled = _controller.UndoPendingPolygonPoint();
        if (handled)
        {
            UpdatePendingPolygonState();
            InvalidateCanvas();
        }

        return handled;
    }

    public bool ClearPendingPolygon()
    {
        var handled = _controller.ClearPendingPolygon();
        if (handled)
        {
            UpdatePendingPolygonState();
            InvalidateCanvas();
        }

        return handled;
    }

    public void FocusCanvas() => Focus();
}
