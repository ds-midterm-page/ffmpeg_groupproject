using FluentAssertions;
using MediaTool.Core.Presets;

namespace MediaTool.Core.Tests.Presets;

public class PresetCatalogTests
{
    [Fact]
    public void Instagram_reel_is_a_vertical_720_by_1280_clip()
    {
        var reel = PresetCatalog.Find("instagram-reel");

        reel.Should().NotBeNull();
        reel!.Name.Should().Be("Instagram Reel");
        (reel.Width, reel.Height).Should().Be((720, 1280));
    }

    [Fact]
    public void Ids_are_unique()
    {
        PresetCatalog.All.Select(p => p.Id).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void No_preset_goes_over_the_1280_limit()
    {
        PresetCatalog.All.Should().OnlyContain(p => Math.Max(p.Width, p.Height) <= Preset.MaxSide);
    }

    [Fact]
    public void Includes_the_test_presets_from_the_project_rules()
    {
        PresetCatalog.All.Select(p => Math.Min(p.Width, p.Height)).Should().Contain([720, 480, 360]);
    }

    [Theory]
    [InlineData("INSTAGRAM-REEL")]
    [InlineData("Instagram-Reel")]
    public void Lookup_ignores_case(string id)
    {
        PresetCatalog.Find(id).Should().BeSameAs(PresetCatalog.Find("instagram-reel"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nope")]
    [InlineData("instagram-reel; rm -rf /")]
    [InlineData("-i")]
    [InlineData("../instagram-reel")]
    public void Unknown_or_hostile_ids_find_nothing(string? id)
    {
        PresetCatalog.Find(id).Should().BeNull();
    }
}
