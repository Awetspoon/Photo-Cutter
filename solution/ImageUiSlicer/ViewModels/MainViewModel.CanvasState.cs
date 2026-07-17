using ImageUiSlicer.CanvasEngine;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private CanvasTool _activeTool = CanvasTool.Lasso;
    private double _canvasScale;
    private double _panX;
    private double _panY;
    private int _refineBrushSize = 30;

    public int RefineBrushSize
    {
        get => _refineBrushSize;
        set
        {
            var clamped = (int)Math.Clamp(value, 6, 140);
            if (SetProperty(ref _refineBrushSize, clamped))
            {
                RaisePropertyChanged(nameof(RefineBrushSizeLabel));
            }
        }
    }

    public string RefineBrushSizeLabel => $"{RefineBrushSize}px";

    public CanvasTool ActiveTool
    {
        get => _activeTool;
        private set
        {
            if (SetProperty(ref _activeTool, value))
            {
                RaisePropertyChanged(nameof(IsSelectTool));
                RaisePropertyChanged(nameof(IsLassoTool));
                RaisePropertyChanged(nameof(IsPolygonTool));
                RaisePropertyChanged(nameof(IsShapeTool));
                RaisePropertyChanged(nameof(IsBrushAddTool));
                RaisePropertyChanged(nameof(IsBrushEraseTool));
                RaisePropertyChanged(nameof(CanCommitOrFinalizeSelection));
            }
        }
    }

    public double CanvasScale
    {
        get => _canvasScale;
        private set
        {
            if (SetProperty(ref _canvasScale, value))
            {
                RaisePropertyChanged(nameof(ZoomText));
            }
        }
    }

    public double PanX
    {
        get => _panX;
        private set => SetProperty(ref _panX, value);
    }

    public double PanY
    {
        get => _panY;
        private set => SetProperty(ref _panY, value);
    }

    public string ZoomText => CanvasScale <= 0
        ? "Fit"
        : Math.Abs(CanvasScale - 1.0) < 0.0001
            ? "100% native"
        : CanvasScale < 0.01
            ? $"{CanvasScale * 100:0.##}%"
            : $"{CanvasScale * 100:0}%";

    public bool IsSelectTool
    {
        get => ActiveTool == CanvasTool.Select;
        set
        {
            if (value)
            {
                SetActiveTool(CanvasTool.Select);
            }
        }
    }

    public bool IsLassoTool
    {
        get => ActiveTool == CanvasTool.Lasso;
        set
        {
            if (value)
            {
                SetActiveTool(CanvasTool.Lasso);
            }
        }
    }

    public bool IsPolygonTool
    {
        get => ActiveTool == CanvasTool.Polygon;
        set
        {
            if (value)
            {
                SetActiveTool(CanvasTool.Polygon);
            }
        }
    }

    public bool IsBrushAddTool
    {
        get => ActiveTool == CanvasTool.BrushAdd;
        set
        {
            if (value)
            {
                SetActiveTool(CanvasTool.BrushAdd);
            }
        }
    }

    public bool IsBrushEraseTool
    {
        get => ActiveTool == CanvasTool.BrushErase;
        set
        {
            if (value)
            {
                SetActiveTool(CanvasTool.BrushErase);
            }
        }
    }

    public void SetCanvasView(double scale, double panX, double panY)
    {
        CanvasScale = scale;
        PanX = panX;
        PanY = panY;
    }

    public void ResetCanvasView()
    {
        CanvasScale = 0;
        PanX = 0;
        PanY = 0;
    }

    public void SetActiveTool(CanvasTool tool)
    {
        ActiveTool = tool;
        StatusText = tool switch
        {
            CanvasTool.Select => "Select tool ready.",
            CanvasTool.Lasso => "Draw Around is ready. Hold the mouse button and draw around what you want to keep.",
            CanvasTool.Polygon => "Click Around is ready. Click points around the edge of what you want to keep.",
            CanvasTool.Shape => ShapeToolReadyStatus,
            CanvasTool.BrushAdd => "Add to Edge is ready.",
            CanvasTool.BrushErase => "Remove from Edge is ready.",
            _ => StatusText,
        };
    }
}
