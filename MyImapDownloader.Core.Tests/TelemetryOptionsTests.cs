using Microsoft.Extensions.Configuration;

using MyImapDownloader.Core.Telemetry;

namespace MyImapDownloader.Core.Tests;

public class TelemetryOptionsTests
{
    [Test]
    public async Task From_UsesDefaultsWhenSectionIsMissing()
    {
        var options = TelemetryOptions.From(new ConfigurationBuilder().Build(), "Service", "2.0.0");

        await Assert.That(options.ServiceName).IsEqualTo("Service");
        await Assert.That(options.ServiceVersion).IsEqualTo("2.0.0");
        await Assert.That(options.MaxFileSizeMB).IsEqualTo(25);
        await Assert.That(options.MaxFileSizeBytes).IsEqualTo(25L * 1024 * 1024);
        await Assert.That(options.EnableTracing).IsTrue();
        await Assert.That(options.EnableMetrics).IsTrue();
        await Assert.That(options.EnableLogging).IsTrue();
        await Assert.That(options.FlushIntervalSeconds).IsEqualTo(5);
        await Assert.That(options.MetricsExportIntervalSeconds).IsEqualTo(15);
    }

    [Test]
    public async Task From_BindsTelemetrySection()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Telemetry:ServiceName"] = "Custom",
                ["Telemetry:MaxFileSizeMB"] = "3",
                ["Telemetry:EnableMetrics"] = "false",
                ["Telemetry:FlushIntervalSeconds"] = "9"
            })
            .Build();

        var options = TelemetryOptions.From(configuration, "Service", "2.0.0");

        await Assert.That(options.ServiceName).IsEqualTo("Custom");
        await Assert.That(options.ServiceVersion).IsEqualTo("2.0.0");
        await Assert.That(options.MaxFileSizeMB).IsEqualTo(3);
        await Assert.That(options.EnableMetrics).IsFalse();
        await Assert.That(options.FlushIntervalSeconds).IsEqualTo(9);
    }

    [Test]
    [Arguments(0, 1000, 1024L * 1024L)]
    [Arguments(-5, 1000, 1024L * 1024L)]
    [Arguments(7, 7000, 7L * 1024L * 1024L)]
    [Arguments(int.MaxValue, int.MaxValue, int.MaxValue * 1024L * 1024L)]
    public async Task DerivedLimits_StayWithinTheRangeTheExportersAccept(int value, int milliseconds, long bytes)
    {
        var options = new TelemetryOptions
        {
            FlushIntervalSeconds = value,
            MetricsExportIntervalSeconds = value,
            MaxFileSizeMB = value
        };

        await Assert.That(options.FlushIntervalMilliseconds).IsEqualTo(milliseconds);
        await Assert.That(options.MetricsExportIntervalMilliseconds).IsEqualTo(milliseconds);
        await Assert.That(options.MaxFileSizeBytes).IsEqualTo(bytes);
    }
}
