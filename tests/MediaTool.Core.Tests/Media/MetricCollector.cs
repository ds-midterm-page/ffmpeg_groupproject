using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using MediaTool.Media;

namespace MediaTool.Core.Tests.Media;

/// <summary>Records measurements from one <see cref="MediaMetrics"/> instance only, so parallel tests don't mix.</summary>
internal sealed class MetricCollector : IDisposable
{
    private readonly MeterListener _listener = new();

    public MetricCollector(MediaMetrics metrics)
    {
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (ReferenceEquals(instrument.Meter, metrics.Meter))
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _listener.SetMeasurementEventCallback<long>((i, value, tags, _) => Add(i, value, tags));
        _listener.SetMeasurementEventCallback<double>((i, value, tags, _) => Add(i, value, tags));
        _listener.Start();
    }

    public ConcurrentQueue<(string Name, double Value, Dictionary<string, string?> Tags)> Measurements { get; } = new();

    public double Sum(string name, string? tag = null, string? value = null) => Measurements
        .Where(m => m.Name == name && (tag is null || (m.Tags.TryGetValue(tag, out var v) && v == value)))
        .Sum(m => m.Value);

    public int Count(string name) => Measurements.Count(m => m.Name == name);

    public void Dispose() => _listener.Dispose();

    private void Add(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        var dict = new Dictionary<string, string?>();
        foreach (var tag in tags)
        {
            dict[tag.Key] = tag.Value?.ToString();
        }

        Measurements.Enqueue((instrument.Name, value, dict));
    }
}
