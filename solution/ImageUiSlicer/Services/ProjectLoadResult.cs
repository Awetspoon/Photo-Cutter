using ImageUiSlicer.Models;

namespace ImageUiSlicer.Services;

public sealed record ProjectLoadResult(
    ProjectModel Project,
    IReadOnlyList<string> Warnings)
{
    public bool WasRepaired => Warnings.Count > 0;
}
