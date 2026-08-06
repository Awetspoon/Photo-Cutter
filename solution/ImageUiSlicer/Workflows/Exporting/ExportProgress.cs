namespace ImageUiSlicer.Workflows.Exporting;

public sealed record ExportProgress(int Completed, int Total, string CutoutName)
{
    public string Message => $"Exporting {Completed} of {Total}: {CutoutName}";
}
