using FluentAssertions;
using MediaTool.Core.Presets;

namespace MediaTool.Core.Tests.Presets;

public class PresetTests
{
    private static Preset Valid(
        string id = "instagram-reel",
        string name = "Instagram Reel",
        int width = 720,
        int height = 1280,
        int fps = 30,
        int crf = 23,
        int audioKbps = 128) =>
        Preset.Create(id, name, width, height, fps, crf, audioKbps);

    [Fact]
    public void A_well_formed_preset_keeps_its_values()
    {
        var preset = Valid();

        preset.Id.Should().Be("instagram-reel");
        preset.Name.Should().Be("Instagram Reel");
        (preset.Width, preset.Height, preset.Fps, preset.Crf, preset.AudioKbps).Should().Be((720, 1280, 30, 23, 128));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Reel")]                    // upper case
    [InlineData("reel 1")]                  // space
    [InlineData("-i")]                      // looks like an ffmpeg option
    [InlineData("--help")]
    [InlineData("reel-")]                   // dangling dash
    [InlineData("reel; rm -rf /")]          // shell injection
    [InlineData("reel\" -f lavfi")]         // argument injection
    [InlineData("../../etc/passwd")]        // path traversal
    [InlineData("reel\nnext")]              // control character
    [InlineData("reel&calc")]
    [InlineData("reel|more")]
    public void Malformed_ids_are_rejected(string id)
    {
        var act = () => Valid(id: id);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Overlong_ids_are_rejected()
    {
        var act = () => Valid(id: new string('a', Preset.MaxIdLength + 1));

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("Reel\nReel")]
    [InlineData("Reel\0")]
    public void Malformed_names_are_rejected(string name)
    {
        var act = () => Valid(name: name);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0, 1280)]
    [InlineData(-720, 1280)]
    [InlineData(720, 0)]
    [InlineData(719, 1280)]     // odd: libx264 with yuv420p needs even sizes
    [InlineData(720, 1279)]
    [InlineData(1281, 720)]     // project rule: max output resolution 1280
    [InlineData(720, 1282)]
    [InlineData(100000, 100000)]
    public void Impossible_sizes_are_rejected(int width, int height)
    {
        var act = () => Valid(width: width, height: height);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    [InlineData(61)]
    [InlineData(100000)]
    public void Impossible_frame_rates_are_rejected(int fps)
    {
        var act = () => Valid(fps: fps);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(17)]
    [InlineData(36)]
    [InlineData(1000)]
    public void Quality_outside_the_sane_range_is_rejected(int crf)
    {
        var act = () => Valid(crf: crf);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(64)]
    [InlineData(320)]
    [InlineData(-128)]
    public void Only_the_offered_audio_bitrates_are_allowed(int kbps)
    {
        var act = () => Valid(audioKbps: kbps);

        act.Should().Throw<ArgumentException>();
    }
}
