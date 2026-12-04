using FluentAssertions;
using MediaTool.Core.Formats;
using MediaTool.Core.Metadata;

namespace MediaTool.Core.Tests.Formats;

/// <summary>Reels page: two buttons, so the app picks the best video and the best MP3 without asking.</summary>
public class ReelChoiceTests
{
    private const long MB = 1024 * 1024;

    private static MediaFormat Video(string id, int w, int h, double tbr, long? size, string? audio = "aac") =>
        new(id, "mp4", w, h, 30, "avc1", audio, tbr, size, size is null);

    private static MediaFormat Audio(string id, long size) => new(id, "m4a", null, null, null, null, "mp4a.40.2", 128, size, false);

    private static IReadOnlyList<QualityOption> Options(TimeSpan duration, params MediaFormat[] formats) =>
        FormatPicker.GetOptions(new VideoMetadata("id", "t", null, duration, null, null, false, formats));

    private static IReadOnlyList<QualityOption> ShortReel(params MediaFormat[] formats) => Options(TimeSpan.FromSeconds(30), formats);

    [Fact]
    public void Video_is_the_best_portrait_resolution_with_sound()
    {
        var options = ShortReel(
            Video("hd", 720, 1280, 2500, 8 * MB),
            Video("sd", 540, 960, 1200, 4 * MB));

        var choice = ReelChoice.Video(options);

        choice!.FormatSelector.Should().Be("hd");
        choice.Kind.Should().Be(QualityKind.Video);
        choice.HasAudio.Should().BeTrue();
    }

    [Fact]
    public void Video_is_null_when_there_is_nothing_to_download()
    {
        ReelChoice.Video(ShortReel(Audio("a", 1 * MB))).Should().BeNull();
    }

    [Fact]
    public void Music_is_the_best_mp3_bitrate()
    {
        var options = ShortReel(Video("hd", 720, 1280, 2500, 8 * MB), Audio("a", 1 * MB));

        var choice = ReelChoice.Music(options);

        choice!.Kind.Should().Be(QualityKind.Audio);
        choice.Mp3BitrateKbps.Should().Be(320);
        choice.Extension.Should().Be("mp3");
    }

    [Fact]
    public void Music_comes_from_the_video_when_the_site_has_no_separate_audio_stream()
    {
        // Instagram and TikTok often give one file with sound baked in.
        var choice = ReelChoice.Music(ShortReel(Video("only", 720, 1280, 2500, 8 * MB)));

        choice!.Mp3BitrateKbps.Should().Be(320);
        choice.FormatSelector.Should().Be("only");
    }

    [Fact]
    public void Music_drops_to_a_lower_bitrate_when_the_best_one_would_pass_50_MB()
    {
        // 30 minutes: 320 kbps is about 72 MB, 192 kbps about 43 MB.
        var options = Options(TimeSpan.FromMinutes(30), Video("v", 720, 1280, 2500, 20 * MB), Audio("a", 20 * MB));

        ReelChoice.Music(options)!.Mp3BitrateKbps.Should().Be(192);
    }

    [Fact]
    public void Music_is_null_when_even_the_lowest_bitrate_is_too_big()
    {
        var options = Options(TimeSpan.FromHours(1), Video("v", 720, 1280, 2500, 20 * MB), Audio("a", 20 * MB));

        ReelChoice.Music(options).Should().BeNull();
    }

    [Fact]
    public void Music_is_null_when_the_link_has_no_sound_at_all()
    {
        ReelChoice.Music(ShortReel(Video("silent", 720, 1280, 2500, 8 * MB, audio: null))).Should().BeNull();
    }

    [Fact]
    public void Video_never_returns_an_mp3_and_music_never_returns_a_video()
    {
        var options = ShortReel(Video("hd", 720, 1280, 2500, 8 * MB), Audio("a", 1 * MB));

        ReelChoice.Video(options)!.Mp3BitrateKbps.Should().BeNull();
        ReelChoice.Music(options)!.Kind.Should().Be(QualityKind.Audio);
    }
}
