using Microsoft.Extensions.Configuration;

namespace MyImapDownloader.Core.Telemetry;

public sealed class TelemetryOptions
{
    public const string SectionName = "Telemetry";

    public string ServiceName { get; set; } = "MyImapDownloader";
    public string ServiceVersion { get; set; } = "1.0.0";
    public int MaxFileSizeMB { get; set; } = 25;
    public bool EnableTracing { get; set; } = true;
    public bool EnableMetrics { get; set; } = true;
    public bool EnableLogging { get; set; } = true;
    public int FlushIntervalSeconds { get; set; } = 5;
    public int MetricsExportIntervalSeconds { get; set; } = 15;

    public long MaxFileSizeBytes => Math.Max(MaxFileSizeMB, 1) * 1024L * 1024L;

    public int FlushIntervalMilliseconds => ToMilliseconds(FlushIntervalSeconds);

    public int MetricsExportIntervalMilliseconds => ToMilliseconds(MetricsExportIntervalSeconds);

    public static TelemetryOptions From(IConfiguration configuration, string serviceName, string serviceVersion)
    {
        var options = new TelemetryOptions { ServiceName = serviceName, ServiceVersion = serviceVersion };
        configuration.GetSection(SectionName).Bind(options);
        return options;
    }

    private static int ToMilliseconds(int seconds) => (int)Math.Clamp(seconds * 1000L, 1000L, int.MaxValue);
}
