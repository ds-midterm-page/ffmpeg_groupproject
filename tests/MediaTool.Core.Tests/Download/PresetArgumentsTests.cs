using FluentAssertions;
using MediaTool.Core.Download;
using MediaTool.Core.Formats;
using MediaTool.Core.Presets;

namespace MediaTool.Core.Tests.Download;

public class PresetArgumentsTests
{
    private static readonly string Job = Path.Combine(Path.GetTempPath(), "MediaTool", "job");
    private static readonly string Input = Path.Combine(Job, "media.mp4");
    private static readonly string Output = Path.Combine(Job, "reel.mp4");

    private static Preset Reel => PresetCatalog.Find("instagram-reel")!;

    [Fact]
    public void Instagram_reel_fits_the_picture_into_720_by_1280_without_stretching()
    {
        var args = FfmpegArguments.FromPreset(Input, Output, Reel);

        var filter = args[args.ToList().IndexOf("-vf") + 1];
        filter.Should().Contain("scale=720:1280:force_original_aspect_ratio=decrease");
        filter.Should().Contain("pad=720:1280:(ow-iw)/2:(oh-ih)/2");
        filter.Should().Contain("setsar=1");
    }

    [Fact]
    public void Uses_the_frame_rate_quality_and_audio_bitrate_of_the_preset()
    {
        var args = FfmpegArguments.FromPreset(Input, Output, Reel);

        args.Should().ContainInOrder("-r", "30");
        args.Should().ContainInOrder("-crf", "23");
        args.Should().ContainInOrder("-b:a", "128k");
        args.Should().ContainInOrder("-c:v", "libx264");
        args.Should().ContainInOrder("-c:a", "aac");
    }

    [Fact]
    public void Output_can_never_exceed_the_50_MB_limit()
    {
        FfmpegArguments.FromPreset(Input, Output, Reel).Should().ContainInOrder("-fs", SizeLimit.MaxBytes.ToString());
    }

    [Fact]
    public void Keeps_the_first_video_stream_and_the_audio_only_if_there_is_any()
    {
        var args = FfmpegArguments.FromPreset(Input, Output, Reel);

        args.Should().ContainInOrder("-map", "0:v:0");
        args.Should().ContainInOrder("-map", "0:a:0?");
    }

    [Fact]
    public void Runs_non_interactively_and_ends_with_the_output_path()
    {
        var args = FfmpegArguments.FromPreset(Input, Output, Reel);

        args.Should().Contain(["-nostdin", "-hide_banner", "-y"]);
        args[^1].Should().Be(Output);
    }

    [Fact]
    public void Preset_text_never_reaches_ffmpeg()
    {
        var args = FfmpegArguments.FromPreset(Input, Output, Reel);

        args.Should().NotContain(Reel.Id);
        args.Should().NotContain(Reel.Name);
    }

    [Fact]
    public void Every_catalog_preset_builds_arguments()
    {
        foreach (var preset in PresetCatalog.All)
        {
            FfmpegArguments.FromPreset(Input, Output, preset).Should().NotBeEmpty(preset.Id);
        }
    }

    public static TheoryData<string, string> NotFullPaths => new()
    {
        { "media.mp4", Output },
        { Input, "reel.mp4" },
        { "-i", Output },
        { Input, "" },
    };

    [Theory]
    [MemberData(nameof(NotFullPaths))]
    public void Requires_full_paths(string input, string output)
    {
        var act = () => FfmpegArguments.FromPreset(input, output, Reel);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Input_and_output_must_differ()
    {
        var act = () => FfmpegArguments.FromPreset(Input, Input, Reel);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Preset_is_required()
    {
        var act = () => FfmpegArguments.FromPreset(Input, Output, null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
