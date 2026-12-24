using System.Diagnostics;

using MyEmailSearch.Indexing;

namespace MyEmailSearch.Commands;

public sealed class ConsoleProgress(TextWriter output, bool redirected) : IProgress<IndexingProgress>
{
    private const int LineWidth = 100;

    private readonly TimeSpan _interval = redirected ? TimeSpan.FromSeconds(10) : TimeSpan.FromMilliseconds(100);
    private long _lastReport;

    public void Report(IndexingProgress value)
    {
        if (value.Processed < value.Total && Stopwatch.GetElapsedTime(_lastReport) < _interval)
        {
            return;
        }

        _lastReport = Stopwatch.GetTimestamp();
        var status = $"Processing: {value.Processed:N0}/{value.Total:N0} ({value.Percentage:F1}%)";
        if (redirected)
        {
            output.WriteLine(status);
            return;
        }

        var line = $"\r{status} - {Path.GetFileName(value.CurrentFile)}";
        output.Write(line.PadRight(LineWidth)[..LineWidth]);
    }
}
