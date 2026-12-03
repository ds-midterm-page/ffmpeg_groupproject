using System.Diagnostics.Metrics;

namespace MediaTool.Media;

/// <summary>Counters and timings exported to Prometheus at /metrics.</summary>
public sealed class MediaMetrics : IDisposable
{
    public const string MeterName = "MediaTool";

    public Meter Meter { get; } = new("placeholder");

    public void Dispose() => Meter.Dispose();
}
