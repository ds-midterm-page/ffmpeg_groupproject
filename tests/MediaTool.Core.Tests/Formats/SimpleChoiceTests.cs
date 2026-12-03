using FluentAssertions;
using MediaTool.Core.Formats;
using MediaTool.Core.Metadata;

namespace MediaTool.Core.Tests.Formats;

/// <summary>Easy mode: one button, so the app must pick the best video with sound that fits the limits.</summary>
public class SimpleChoiceTests
{
    private const long MB = 1024 * 1024;

    private static MediaFormat Video(string id, int w, int h, double tbr, long? size, string? audio = "aac") =>
        new(id, "mp4", w, h, 30, "avc1", audio, tbr, size, size is null);

    private static MediaFormat Audio(string id, long size) => new(id, "m4a", null, null, null, null, "mp4a.40.2", 128, size, false);

    private static IReadOnlyList<QualityOption> Options(params MediaFormat[] formats) =>
        FormatPicker.GetOptions(new VideoMetadata("id", "t", null, TimeSpan.FromMinutes(3), null, null, false, formats));

    [Fact]
    public void Picks_the_highest_resolution_with_sound()
    {
        var youtube = FormatPicker.GetOptions(YtDlpMetadataParser.Parse(Fixture.Read("youtube_video.json")));

        var choice = SimpleChoice.Pick(youtube);

        choice!.Label.Should().Be("720p");
        choice.FormatSelector.Should().Be("136+140");
        choice.HasAudio.Should().BeTrue();
    }

    [Fact]
    public void Skips_qualities_over_50_MB()
    {
        var choice = SimpleChoice.Pick(Options(
            Video("big", 1280, 720, 3000, 60 * MB),
            Video("mid", 854, 480, 1000, 30 * MB),
            Video("small", 640, 360, 500, 10 * MB)));

        choice!.FormatSelector.Should().Be("mid");
    }

    [Fact]
    public void Never_picks_audio_only_or_silent_video()
    {
        var choice = SimpleChoice.Pick(Options(Video("silent", 1280, 720, 1000, 10 * MB, audio: null), Audio("a", 3 * MB)));

        // The silent 720p gets merged with the audio stream, so it has sound; MP3 options are never chosen.
        choice!.Kind.Should().Be(QualityKind.Video);
        choice.HasAudio.Should().BeTrue();
        choice.RemoveAudio.Should().BeFalse();
    }

    [Fact]
    public void Video_without_any_sound_anywhere_is_not_offered()
    {
        SimpleChoice.Pick(Options(Video("silent", 1280, 720, 1000, 10 * MB, audio: null))).Should().BeNull();
    }

    [Fact]
    public void Returns_null_when_every_video_is_too_large()
    {
        SimpleChoice.Pick(Options(Video("big", 1280, 720, 3000, 60 * MB), Video("small", 640, 360, 2000, 55 * MB))).Should().BeNull();
    }

    [Fact]
    public void Unknown_size_is_allowed()
    {
        SimpleChoice.Pick(Options(Video("v", 854, 480, 0, null)))!.FormatSelector.Should().Be("v");
    }

    [Fact]
    public void Works_for_portrait_videos()
    {
        var tiktok = FormatPicker.GetOptions(YtDlpMetadataParser.Parse(Fixture.Read("tiktok_video.json")));

        var choice = SimpleChoice.Pick(tiktok);

        choice!.Kind.Should().Be(QualityKind.Video);
        choice.Width.Should().Be(576);
        choice.Height.Should().Be(1024);
    }

    [Fact]
    public void Empty_list_gives_null()
    {
        SimpleChoice.Pick([]).Should().BeNull();
    }
}
