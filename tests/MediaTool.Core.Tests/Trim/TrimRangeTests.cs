using System.Globalization;
using FluentAssertions;
using MediaTool.Core.Trim;

namespace MediaTool.Core.Tests.Trim;

public class TrimRangeTests
{
    private static readonly TimeSpan Video = TimeSpan.FromSeconds(60);

    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    [Fact]
    public void Length_is_end_minus_start()
    {
        var range = TrimRange.Create(S(10), S(25.5), Video);

        range.Start.Should().Be(S(10));
        range.End.Should().Be(S(25.5));
        range.Length.Should().Be(S(15.5));
    }

    [Fact]
    public void Whole_video_is_a_valid_range()
    {
        TrimRange.Create(S(0), Video, Video).Length.Should().Be(Video);
    }

    [Theory]
    [InlineData(-1, 10)]      // start before the beginning
    [InlineData(10, 10)]      // empty
    [InlineData(20, 10)]      // end before start
    [InlineData(0, 60.5)]     // end past the video
    [InlineData(5, 5.05)]     // shorter than the minimum length
    public void Impossible_ranges_are_rejected(double start, double end)
    {
        var act = () => TrimRange.Create(S(start), S(end), Video);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Media_duration_must_be_positive(double duration)
    {
        var act = () => TrimRange.Create(S(0), S(1), S(duration));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Shortest_allowed_range_is_accepted()
    {
        TrimRange.Create(S(1), S(1) + TrimRange.MinLength, Video).Length.Should().Be(TrimRange.MinLength);
    }

    [Theory]
    [InlineData(0, "0.000")]
    [InlineData(12.5, "12.500")]
    [InlineData(61.2346, "61.235")]
    [InlineData(3723.004, "3723.004")]
    public void Seconds_are_written_for_ffmpeg_with_a_dot_in_any_culture(double seconds, string expected)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ru-RU"); // decimal comma
            TrimRange.ToFfmpegSeconds(S(seconds)).Should().Be(expected);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData(0, "0:00.0")]
    [InlineData(65.4, "1:05.4")]
    [InlineData(3723, "1:02:03.0")]
    public void Length_is_shown_to_the_user_as_minutes_and_seconds(double seconds, string expected)
    {
        TrimRange.FormatLength(S(seconds)).Should().Be(expected);
    }
}
