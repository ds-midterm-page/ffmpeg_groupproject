using System.Globalization;

namespace MediaTool.Core.Trim;

/// <summary>A validated start/end pair inside a video. Pure time math: no I/O, no ffmpeg.</summary>
public sealed record TrimRange
{
    /// <summary>Shortest clip the app will cut (below this ffmpeg may produce an empty file).</summary>
    public static readonly TimeSpan MinLength = TimeSpan.FromMilliseconds(100);

    private TrimRange(TimeSpan start, TimeSpan end)
    {
        Start = start;
        End = end;
    }

    public TimeSpan Start { get; }

    public TimeSpan End { get; }

    /// <summary>What the UI shows and what the output file must last: end minus start.</summary>
    public TimeSpan Length => End - Start;

    /// <exception cref="ArgumentException">The range does not fit inside the video.</exception>
    public static TrimRange Create(TimeSpan start, TimeSpan end, TimeSpan mediaDuration)
    {
        if (mediaDuration <= TimeSpan.Zero)
        {
            throw new ArgumentException("The video duration must be positive.", nameof(mediaDuration));
        }

        if (start < TimeSpan.Zero)
        {
            throw new ArgumentException("The start cannot be before the beginning of the video.", nameof(start));
        }

        if (end > mediaDuration)
        {
            throw new ArgumentException("The end cannot be after the end of the video.", nameof(end));
        }

        if (end - start < MinLength)
        {
            throw new ArgumentException($"The trimmed part must last at least {MinLength.TotalSeconds:0.0} s.", nameof(end));
        }

        return new TrimRange(start, end);
    }

    /// <summary>Seconds with a dot and millisecond precision, whatever the OS language is ("12.500").</summary>
    public static string ToFfmpegSeconds(TimeSpan value) =>
        Math.Round(value.TotalSeconds, 3, MidpointRounding.AwayFromZero).ToString("0.000", CultureInfo.InvariantCulture);

    /// <summary>"1:05.4" or "1:02:03.0": the length shown next to the timeline.</summary>
    public static string FormatLength(TimeSpan value)
    {
        var tenths = (long)Math.Round(value.TotalSeconds * 10, MidpointRounding.AwayFromZero);
        var totalSeconds = tenths / 10;
        var tenth = tenths % 10;
        var seconds = totalSeconds % 60;
        var minutes = totalSeconds / 60 % 60;
        var hours = totalSeconds / 3600;

        return hours > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:00}:{seconds:00}.{tenth}")
            : string.Create(CultureInfo.InvariantCulture, $"{minutes}:{seconds:00}.{tenth}");
    }
}
