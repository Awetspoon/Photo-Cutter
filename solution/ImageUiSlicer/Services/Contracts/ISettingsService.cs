using ImageUiSlicer.Models;

namespace ImageUiSlicer.Services.Contracts;

public interface ISettingsService
{
    AppSettings Load();

    void Save(AppSettings settings);
}
