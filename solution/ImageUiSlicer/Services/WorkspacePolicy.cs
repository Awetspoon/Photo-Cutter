namespace ImageUiSlicer.Services;

/// <summary>
/// Defines safety limits that must stay consistent across workspace editing,
/// saving, and loading.
/// </summary>
public static class WorkspacePolicy
{
    public const int MaxCutouts = 500;
    public const int MaxSavedShapes = 10_000;
    public const long MaxGeometryPoints = 1_000_000;

    public static bool CanAddCutout(int currentCount) => currentCount < MaxCutouts;
}
