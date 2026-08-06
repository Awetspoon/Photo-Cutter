using ImageUiSlicer.CanvasEngine;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private const int CurrentPaneLayoutVersion = 1;
    private const double DefaultLeftPaneWidth = 220;
    private const double DefaultRightPaneWidth = 240;
    private const double MinLeftPaneWidth = 208;
    private const double MaxLeftPaneWidth = 260;
    private const double MinRightPaneWidth = 220;
    private const double MaxRightPaneWidth = 280;

    private double _leftPaneWidth = DefaultLeftPaneWidth;
    private double _rightPaneWidth = DefaultRightPaneWidth;
    private bool _isPreviewFocusMode;
    private int _precisionMagnifierZoom = 5;
    private string _cutLineColor = "Orange";
    private bool _isLightMode;
    private bool _smoothZoomPreview = true;
    private FreehandResponse _freehandResponse = FreehandResponse.Balanced;
    private FreehandSmoothing _freehandSmoothing = FreehandSmoothing.Medium;

    public IReadOnlyList<int> PrecisionMagnifierZoomLevels { get; } = ViewportOptions.MagnifierZoomLevels;
    public IReadOnlyList<string> CutLineColorOptions { get; } = ["Orange", "Cyan", "White", "Black", "Lime", "Magenta"];
    public IReadOnlyList<FreehandResponse> FreehandResponseOptions { get; } = Enum.GetValues<FreehandResponse>();
    public IReadOnlyList<FreehandSmoothing> FreehandSmoothingOptions { get; } = Enum.GetValues<FreehandSmoothing>();

    public FreehandResponse FreehandResponse
    {
        get => _freehandResponse;
        set
        {
            if (!SetProperty(ref _freehandResponse, value))
            {
                return;
            }

            _settings.LastFreehandResponse = value.ToString();
            PersistSettings();
        }
    }

    public FreehandSmoothing FreehandSmoothing
    {
        get => _freehandSmoothing;
        set
        {
            if (!SetProperty(ref _freehandSmoothing, value))
            {
                return;
            }

            _settings.LastFreehandSmoothing = value.ToString();
            PersistSettings();
        }
    }

    public double LeftPaneWidth
    {
        get => _leftPaneWidth;
        set => UpdatePaneWidths(value, _rightPaneWidth);
    }

    public double RightPaneWidth
    {
        get => _rightPaneWidth;
        set => UpdatePaneWidths(_leftPaneWidth, value);
    }

    public bool IsPreviewFocusMode
    {
        get => _isPreviewFocusMode;
        private set
        {
            if (!SetProperty(ref _isPreviewFocusMode, value))
            {
                return;
            }

            _settings.LastPreviewFocusMode = value;
            PersistSettings();
            RaisePropertyChanged(nameof(PreviewFocusButtonLabel));
        }
    }

    public int PrecisionMagnifierZoom
    {
        get => _precisionMagnifierZoom;
        set
        {
            var normalized = PrecisionMagnifierZoomLevels.Contains(value) ? value : 5;
            if (!SetProperty(ref _precisionMagnifierZoom, normalized))
            {
                return;
            }

            _settings.LastPrecisionMagnifierZoom = normalized;
            PersistSettings();
        }
    }

    public string CutLineColor
    {
        get => _cutLineColor;
        set
        {
            var normalized = CutLineColorOptions.Contains(value, StringComparer.OrdinalIgnoreCase)
                ? CutLineColorOptions.First(option => option.Equals(value, StringComparison.OrdinalIgnoreCase))
                : "Orange";
            if (!SetProperty(ref _cutLineColor, normalized))
            {
                return;
            }

            _settings.LastCutLineColor = normalized;
            PersistSettings();
        }
    }

    public bool IsLightMode
    {
        get => _isLightMode;
        set
        {
            if (!SetProperty(ref _isLightMode, value))
            {
                return;
            }

            _settings.LastLightMode = value;
            PersistSettings();
        }
    }

    public bool SmoothZoomPreview
    {
        get => _smoothZoomPreview;
        set
        {
            if (!SetProperty(ref _smoothZoomPreview, value))
            {
                return;
            }

            _settings.LastSmoothZoomPreview = value;
            PersistSettings();
        }
    }

    public string PreviewFocusButtonLabel => IsPreviewFocusMode ? "Restore Panes" : "Focus Preview";

    private void InitializeLayoutPreferences()
    {
        var resetLegacyLayout = _settings.PaneLayoutVersion < CurrentPaneLayoutVersion;
        var requestedLeftWidth = resetLegacyLayout ? DefaultLeftPaneWidth : _settings.LastLeftPaneWidth;
        var requestedRightWidth = resetLegacyLayout ? DefaultRightPaneWidth : _settings.LastRightPaneWidth;
        _leftPaneWidth = NormalizePaneWidth(requestedLeftWidth, DefaultLeftPaneWidth, MinLeftPaneWidth, MaxLeftPaneWidth);
        _rightPaneWidth = NormalizePaneWidth(requestedRightWidth, DefaultRightPaneWidth, MinRightPaneWidth, MaxRightPaneWidth);

        var layoutSettingsChanged = resetLegacyLayout ||
                                    _settings.LastLeftPaneWidth != _leftPaneWidth ||
                                    _settings.LastRightPaneWidth != _rightPaneWidth;
        _settings.LastLeftPaneWidth = _leftPaneWidth;
        _settings.LastRightPaneWidth = _rightPaneWidth;
        _settings.PaneLayoutVersion = CurrentPaneLayoutVersion;
        if (layoutSettingsChanged)
        {
            PersistSettings();
        }

        _isPreviewFocusMode = _settings.LastPreviewFocusMode;
        _precisionMagnifierZoom = PrecisionMagnifierZoomLevels.Contains(_settings.LastPrecisionMagnifierZoom)
            ? _settings.LastPrecisionMagnifierZoom
            : 5;
        _cutLineColor = CutLineColorOptions.Contains(_settings.LastCutLineColor, StringComparer.OrdinalIgnoreCase)
            ? CutLineColorOptions.First(option => option.Equals(_settings.LastCutLineColor, StringComparison.OrdinalIgnoreCase))
            : "Orange";
        _isLightMode = _settings.LastLightMode;
        _smoothZoomPreview = _settings.LastSmoothZoomPreview;
        _freehandResponse = Enum.TryParse<FreehandResponse>(_settings.LastFreehandResponse, true, out var response)
            ? response
            : FreehandResponse.Balanced;
        _freehandSmoothing = Enum.TryParse<FreehandSmoothing>(_settings.LastFreehandSmoothing, true, out var smoothing)
            ? smoothing
            : FreehandSmoothing.Medium;
    }

    public void SetPreviewFocusMode(bool isEnabled)
    {
        IsPreviewFocusMode = isEnabled;
    }

    public void StorePaneWidths(double leftWidth, double rightWidth)
    {
        if (IsPreviewFocusMode)
        {
            return;
        }

        UpdatePaneWidths(leftWidth, rightWidth);
    }

    private void UpdatePaneWidths(double leftWidth, double rightWidth)
    {
        var normalizedLeft = NormalizePaneWidth(leftWidth, DefaultLeftPaneWidth, MinLeftPaneWidth, MaxLeftPaneWidth);
        var normalizedRight = NormalizePaneWidth(rightWidth, DefaultRightPaneWidth, MinRightPaneWidth, MaxRightPaneWidth);
        var leftChanged = SetProperty(ref _leftPaneWidth, normalizedLeft, nameof(LeftPaneWidth));
        var rightChanged = SetProperty(ref _rightPaneWidth, normalizedRight, nameof(RightPaneWidth));
        if (!leftChanged && !rightChanged)
        {
            return;
        }

        _settings.LastLeftPaneWidth = normalizedLeft;
        _settings.LastRightPaneWidth = normalizedRight;
        PersistSettings();
    }

    private static double NormalizePaneWidth(double value, double fallback, double min, double max)
    {
        return double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
    }

}
