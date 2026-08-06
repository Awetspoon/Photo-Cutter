namespace ImageUiSlicer.Workflows.Exporting;

public sealed record ExportBatchResult(
    int ExportedCount,
    IReadOnlyList<string> Failures,
    bool SelectedOnly)
{
    public string Summary
    {
        get
        {
            var scope = SelectedOnly ? " selected" : string.Empty;
            if (Failures.Count == 0)
            {
                return $"Exported {ExportedCount}{scope} cut-out(s).";
            }

            var shownFailures = string.Join("; ", Failures.Take(3));
            var remaining = Failures.Count - Math.Min(3, Failures.Count);
            var remainingLabel = remaining > 0 ? $"; and {remaining} more" : string.Empty;
            return $"Exported {ExportedCount}{scope} cut-out(s). Skipped {Failures.Count}: {shownFailures}{remainingLabel}.";
        }
    }
}
