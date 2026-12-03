using System.Diagnostics.Metrics;
using MediaTool.Core.Formats;
using MediaTool.Core.Metadata;

namespace MediaTool.Media;

/// <summary>
/// Counters and timings about downloads and previews, published through .NET's built-in metrics
/// (System.Diagnostics.Metrics) and exported to Prometheus at /metrics by the app.
/// </summary>
public sealed class MediaMetrics : IDisposable
{
    public const string MeterName = "MediaTool";

    private readonly Counter<long> _started;
    private readonly Counter<long> _completed;
    private readonly Counter<long> _failed;
    private readonly Counter<long> _bytes;
    private readonly Histogram<double> _duration;
    private readonly UpDownCounter<long> _inProgress;
    private readonly Counter<long> _mp3;
    private readonly Counter<long> _previews;

    public MediaMetrics()
    {
        Meter = new Meter(MeterName);
        _started = Meter.CreateCounter<long>("downloads.started", description: "Download jobs started.");
        _completed = Meter.CreateCounter<long>("downloads.completed", description: "Download jobs finished with a file.");
        _failed = Meter.CreateCounter<long>("downloads.failed", description: "Download jobs that failed, by reason.");
        _bytes = Meter.CreateCounter<long>("downloads.bytes", unit: "By", description: "Size of finished files.");
        _duration = Meter.CreateHistogram<double>("downloads.duration", unit: "s", description: "Time from start to finished file.");
        _inProgress = Meter.CreateUpDownCounter<long>("downloads.in_progress", description: "Download jobs running now.");
        _mp3 = Meter.CreateCounter<long>("mp3.conversions", description: "MP3 conversions, by bitrate.");
        _previews = Meter.CreateCounter<long>("previews", description: "Preview lookups, by result.");
    }

    public Meter Meter { get; }

    public void DownloadStarted(QualityOption option)
    {
        _started.Add(1, Kind(option));
        _inProgress.Add(1);
    }

    /// <summary>Called once per job when it ends, whatever the outcome.</summary>
    public void DownloadEnded() => _inProgress.Add(-1);

    public void DownloadCompleted(QualityOption option, long bytes, TimeSpan elapsed)
    {
        _completed.Add(1, Kind(option));
        _bytes.Add(bytes, Kind(option));
        _duration.Record(elapsed.TotalSeconds, Kind(option));
    }

    /// <param name="reason">A <see cref="MediaError"/> name, or "Cancelled".</param>
    public void DownloadFailed(string reason) => _failed.Add(1, new KeyValuePair<string, object?>("reason", reason));

    public void Mp3Converted(int kbps) => _mp3.Add(1, new KeyValuePair<string, object?>("bitrate", kbps.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    /// <param name="error"><see cref="MediaError.None"/> counts as "ok".</param>
    public void Preview(MediaError error) =>
        _previews.Add(1, new KeyValuePair<string, object?>("result", error == MediaError.None ? "ok" : error.ToString()));

    public void Dispose() => Meter.Dispose();

    private static KeyValuePair<string, object?> Kind(QualityOption option) =>
        new("kind", option.Kind == QualityKind.Audio ? "audio" : "video");
}
