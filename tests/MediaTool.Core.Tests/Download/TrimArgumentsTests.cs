using FluentAssertions;
using MediaTool.Core.Download;
using MediaTool.Core.Trim;

namespace MediaTool.Core.Tests.Download;

public class TrimArgumentsTests
{
    private static readonly string Job = Path.Combine(Path.GetTempPath(), "MediaTool", "job");
    private static readonly string Input = Path.Combine(Job, "media.mp4");
    private static readonly string Output = Path.Combine(Job, "trimmed.mp4");
    private static readonly TrimRange Range = TrimRange.Create(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(25.5), TimeSpan.FromMinutes(1));

    [Fact]
    public void Cuts_after_the_input_so_the_cut_is_frame_accurate()
    {
        var args = FfmpegArguments.Trim(Input, Output, Range);

        var input = args.ToList().IndexOf("-i");
        var seek = args.ToList().IndexOf("-ss");
        input.Should().BeGreaterThanOrEqualTo(0);
        seek.Should().BeGreaterThan(input, "-ss before -i would snap to the nearest keyframe");
        args[seek + 1].Should().Be("10.000");
    }

    [Fact]
    public void Output_lasts_exactly_the_range_length()
    {
        FfmpegArguments.Trim(Input, Output, Range).Should().ContainInOrder("-t", "15.500");
    }

    [Fact]
    public void Re_encodes_because_stream_copy_can_only_cut_on_keyframes()
    {
        var args = FfmpegArguments.Trim(Input, Output, Range);

        args.Should().ContainInOrder("-c:v", "libx264");
        args.Should().ContainInOrder("-c:a", "aac");
        args.Should().NotContain("copy");
    }

    [Fact]
    public void Keeps_the_first_video_stream_and_the_audio_only_if_there_is_any()
    {
        var args = FfmpegArguments.Trim(Input, Output, Range);

        args.Should().ContainInOrder("-map", "0:v:0");
        args.Should().ContainInOrder("-map", "0:a:0?");
    }

    [Fact]
    public void Runs_non_interactively_and_ends_with_the_output_path()
    {
        var args = FfmpegArguments.Trim(Input, Output, Range);

        args.Should().Contain(["-nostdin", "-hide_banner", "-y"]);
        args[^1].Should().Be(Output);
    }

    [Fact]
    public void Paths_are_passed_as_single_arguments()
    {
        var withSpaces = Path.Combine(Path.GetTempPath(), "My Folder", "media; rm.mp4");

        FfmpegArguments.Trim(withSpaces, Output, Range).Should().Contain(withSpaces);
    }

    public static TheoryData<string, string> NotFullPaths => new()
    {
        { "media.mp4", Output },
        { Input, "trimmed.mp4" },
        { "-i", Output },
        { Input, "" },
    };

    [Theory]
    [MemberData(nameof(NotFullPaths))]
    public void Requires_full_paths(string input, string output)
    {
        var act = () => FfmpegArguments.Trim(input, output, Range);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Input_and_output_must_differ()
    {
        var act = () => FfmpegArguments.Trim(Input, Input, Range);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Range_is_required()
    {
        var act = () => FfmpegArguments.Trim(Input, Output, null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
