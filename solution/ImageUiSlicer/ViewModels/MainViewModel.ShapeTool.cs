using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using ImageUiSlicer.CanvasEngine;
using ImageUiSlicer.Core.Geometry;
using ImageUiSlicer.Infrastructure;
using ImageUiSlicer.Models;

namespace ImageUiSlicer.ViewModels;

public sealed partial class MainViewModel
{
    private ShapeCutoutPreset _selectedShapePreset = ShapeCutoutPreset.RoundedRectangle;
    private ShapeLibraryOption? _selectedShapeLibraryOption;

    public ObservableCollection<ShapeLibraryOption> ShapeLibraryOptions { get; } = new();

    public ICollectionView ShapeLibraryOptionsView { get; private set; } = null!;

    public RelayCommand DeleteShapeLibraryItemCommand { get; private set; } = null!;

    public ShapeLibraryOption? SelectedShapeLibraryOption
    {
        get => _selectedShapeLibraryOption;
        set
        {
            if (!SetProperty(ref _selectedShapeLibraryOption, value))
            {
                return;
            }

            if (value?.Preset is ShapeCutoutPreset preset)
            {
                SelectedShapePreset = preset;
            }
            else if (value?.SavedShape is SavedShapeModel savedShape)
            {
                SelectedSavedShape = savedShape;
            }

            RaisePropertyChanged(nameof(SelectedShapePresetLabel));
            RaisePropertyChanged(nameof(ShapeToolReadyStatus));
            if (ActiveTool == CanvasTool.Shape)
            {
                StatusText = ShapeToolReadyStatus;
            }
        }
    }

    public ShapeCutoutPreset SelectedShapePreset
    {
        get => _selectedShapePreset;
        set
        {
            if (!SetProperty(ref _selectedShapePreset, value))
            {
                return;
            }

            var matchingOption = ShapeLibraryOptions.FirstOrDefault(option => option.Preset == value);
            if (matchingOption is not null && !ReferenceEquals(matchingOption, SelectedShapeLibraryOption))
            {
                SelectedShapeLibraryOption = matchingOption;
            }

            RaisePropertyChanged(nameof(SelectedShapePresetLabel));
            RaisePropertyChanged(nameof(ShapeToolReadyStatus));
            if (ActiveTool == CanvasTool.Shape)
            {
                StatusText = ShapeToolReadyStatus;
            }
        }
    }

    public string SelectedShapePresetLabel => SelectedShapeLibraryOption?.Label
        ?? ShapePresetCatalog.GetLabel(SelectedShapePreset);

    public string ShapeToolReadyStatus => SelectedShapeLibraryOption?.IsCustom == true
        ? $"Saved shape '{SelectedShapePresetLabel}' is ready. Click once where you want its exact-size copy."
        : $"Shape tool ready ({SelectedShapePresetLabel}). Click a center point and drag outward.";

    public bool IsShapeTool
    {
        get => ActiveTool == CanvasTool.Shape;
        set
        {
            if (value)
            {
                SetActiveTool(CanvasTool.Shape);
            }
        }
    }

    private void InitializeShapeTool()
    {
        DeleteShapeLibraryItemCommand = new RelayCommand(
            DeleteShapeLibraryItem,
            CanDeleteShapeLibraryItem);

        var view = new ListCollectionView(ShapeLibraryOptions);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ShapeLibraryOption.GroupName)));
        ShapeLibraryOptionsView = view;
        RefreshShapeLibraryOptions();
    }

    private void RefreshShapeLibraryOptions(string? savedShapeIdToSelect = null)
    {
        if (ShapeLibraryOptionsView is null)
        {
            return;
        }

        var selectedKey = savedShapeIdToSelect is null
            ? SelectedShapeLibraryOption?.Key
            : $"saved:{savedShapeIdToSelect}";

        ShapeLibraryOptions.Clear();
        foreach (var definition in ShapePresetCatalog.BuiltIns)
        {
            ShapeLibraryOptions.Add(ShapeLibraryOption.BuiltIn(definition.Preset, definition.Label));
        }

        foreach (var savedShape in Project.SavedShapes)
        {
            ShapeLibraryOptions.Add(ShapeLibraryOption.Custom(savedShape, DeleteShapeLibraryItemCommand));
        }

        SelectedShapeLibraryOption = ShapeLibraryOptions.FirstOrDefault(option => option.Key == selectedKey)
            ?? ShapeLibraryOptions.First(option => option.Preset == ShapeCutoutPreset.RoundedRectangle);
        DeleteShapeLibraryItemCommand.RaiseCanExecuteChanged();
    }

    private void SelectSavedShapeInShapeLibrary(string savedShapeId)
    {
        var option = ShapeLibraryOptions.FirstOrDefault(item =>
            item.SavedShape is not null &&
            string.Equals(item.SavedShape.Id, savedShapeId, StringComparison.Ordinal));
        if (option is not null)
        {
            SelectedShapeLibraryOption = option;
        }
    }

    private void SelectShapeLibraryOptionByKey(string? optionKey)
    {
        if (string.IsNullOrWhiteSpace(optionKey))
        {
            return;
        }

        var option = ShapeLibraryOptions.FirstOrDefault(item =>
            string.Equals(item.Key, optionKey, StringComparison.Ordinal));
        if (option is not null)
        {
            SelectedShapeLibraryOption = option;
        }
    }

    private bool CanDeleteShapeLibraryItem(object? parameter)
    {
        return parameter is ShapeLibraryOption
        {
            IsCustom: true,
            SavedShape: not null,
        } option && Project.SavedShapes.Any(shape => shape.Id == option.SavedShape.Id);
    }

    private void DeleteShapeLibraryItem(object? parameter)
    {
        if (parameter is not ShapeLibraryOption { SavedShape: not null } option)
        {
            return;
        }

        DeleteSavedShape(option.SavedShape);
    }
}
