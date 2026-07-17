using System.Windows.Media.Imaging;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Models;
using ImageUiSlicer.Presentation.Preview;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private readonly CutoutPreviewFactory _cutoutPreviewFactory = new();

    private bool _splitPreviewEnabled = false;
    private double _splitPreviewRatio = 0.5;
    private bool _suspendPreviewRefresh;
    private BitmapSource? _selectedCutoutPreviewImage;
    private string _selectedCutoutPreviewCaption = "After";

    public event EventHandler? GalleryRefreshRequested;

    public bool SplitPreviewEnabled
    {
        get => _splitPreviewEnabled;
        set
        {
            if (SetProperty(ref _splitPreviewEnabled, value))
            {
                RefreshSelectedCutoutInspectorPreview();
            }
        }
    }

    public double SplitPreviewRatio
    {
        get => _splitPreviewRatio;
        set
        {
            var clamped = Math.Clamp(value, 0.05, 0.95);
            if (SetProperty(ref _splitPreviewRatio, clamped))
            {
                RefreshSelectedCutoutInspectorPreview();
            }
        }
    }

    public BitmapSource? SelectedCutoutPreviewImage
    {
        get => _selectedCutoutPreviewImage;
        private set
        {
            if (SetProperty(ref _selectedCutoutPreviewImage, value))
            {
                RaisePropertyChanged(nameof(HasSelectedCutoutPreview));
            }
        }
    }

    public string SelectedCutoutPreviewCaption
    {
        get => _selectedCutoutPreviewCaption;
        private set => SetProperty(ref _selectedCutoutPreviewCaption, value);
    }

    public bool HasSelectedCutoutPreview => SelectedCutoutPreviewImage is not null;

    public IReadOnlyList<CutoutPreviewItem> BuildGalleryPreviewItems()
    {
        return SourceBitmap is null
            ? Array.Empty<CutoutPreviewItem>()
            : _cutoutPreviewFactory.BuildItems(SourceBitmap, Project.Cutouts);
    }

    private void RefreshSelectedCutoutInspectorPreview()
    {
        if (_suspendPreviewRefresh)
        {
            return;
        }

        if (SourceBitmap is null || PrimarySelectedCutout is null || !GeometryHelper.IsValidGeometry(PrimarySelectedCutout.Geometry))
        {
            SelectedCutoutPreviewImage = null;
            SelectedCutoutPreviewCaption = "After";
            return;
        }

        SelectedCutoutPreviewImage = _cutoutPreviewFactory.BuildInspectorPreview(SourceBitmap, PrimarySelectedCutout, SplitPreviewEnabled, SplitPreviewRatio);
        SelectedCutoutPreviewCaption = SplitPreviewEnabled
            ? $"Split view ({SplitPreviewRatio * 100:0}% before / {100 - (SplitPreviewRatio * 100):0}% after)"
            : "After cut-out";
    }

    private void RefreshAllCutoutPreviews()
    {
        if (_suspendPreviewRefresh)
        {
            return;
        }

        if (SourceBitmap is null)
        {
            foreach (var cutout in Project.Cutouts)
            {
                cutout.PreviewImage = null;
            }

            RequestGalleryRefresh();
            return;
        }

        foreach (var cutout in Project.Cutouts)
        {
            UpdateCutoutPreview(cutout, notifyGallery: false);
        }

        RequestGalleryRefresh();
    }

    private void UpdateCutoutPreview(CutoutModel cutout, bool notifyGallery = true)
    {
        if (_suspendPreviewRefresh)
        {
            return;
        }

        if (SourceBitmap is null)
        {
            cutout.PreviewImage = null;
            if (notifyGallery)
            {
                RequestGalleryRefresh();
            }

            return;
        }

        cutout.PreviewImage = _cutoutPreviewFactory.BuildPreviewImage(SourceBitmap, cutout);
        if (notifyGallery)
        {
            RequestGalleryRefresh();
        }
    }

    private void RequestGalleryRefresh()
    {
        if (_suspendPreviewRefresh)
        {
            return;
        }

        GalleryRefreshRequested?.Invoke(this, EventArgs.Empty);
    }
}
