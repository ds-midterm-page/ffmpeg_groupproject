namespace MediaTool.Core.Presets;

/// <summary>The presets offered to the user. Anything not listed here is unknown.</summary>
public static class PresetCatalog
{
    public static readonly IReadOnlyList<Preset> All =
    [
        Preset.Create("instagram-reel", "Instagram Reel", 720, 1280, 30, 23, 128),
        Preset.Create("tiktok", "TikTok", 720, 1280, 30, 23, 128),
        Preset.Create("landscape-720p", "Landscape 720p", 1280, 720, 30, 23, 128),
        Preset.Create("landscape-480p", "Landscape 480p", 854, 480, 30, 25, 96),
        Preset.Create("landscape-360p", "Landscape 360p", 640, 360, 30, 28, 96),
    ];

    /// <summary>Null for an unknown, empty or hostile id.</summary>
    public static Preset? Find(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
}
