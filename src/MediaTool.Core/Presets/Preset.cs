namespace MediaTool.Core.Presets;

/// <summary>
/// An output preset ("Instagram Reel"). Only validated numbers and a safe id/name are kept, so nothing a user
/// types can reach ffmpeg: the argument builder writes the numbers itself and never the text.
/// </summary>
public sealed record Preset
{
    /// <summary>Project rule: the longest side of any output is 1280 px.</summary>
    public const int MaxSide = 1280;

    public const int MaxFps = 60;
    public const int MinCrf = 18;
    public const int MaxCrf = 35;
    public const int MaxIdLength = 32;
    public const int MaxNameLength = 40;

    public static readonly IReadOnlyList<int> AudioKbpsChoices = [96, 128, 192];

    private Preset(string id, string name, int width, int height, int fps, int crf, int audioKbps)
    {
        Id = id;
        Name = name;
        Width = width;
        Height = height;
        Fps = fps;
        Crf = crf;
        AudioKbps = audioKbps;
    }

    /// <summary>Lower-case letters, digits and single dashes, e.g. "instagram-reel".</summary>
    public string Id { get; }

    public string Name { get; }

    public int Width { get; }

    public int Height { get; }

    public int Fps { get; }

    /// <summary>x264 constant rate factor: lower is better quality and a bigger file.</summary>
    public int Crf { get; }

    public int AudioKbps { get; }

    /// <exception cref="ArgumentException">Any value is malformed or out of range.</exception>
    public static Preset Create(string id, string name, int width, int height, int fps, int crf, int audioKbps)
    {
        if (!IsSafeId(id))
        {
            throw new ArgumentException($"'{id}' is not a valid preset id.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Length > MaxNameLength || name.Any(char.IsControl))
        {
            throw new ArgumentException("The preset name must be 1-40 printable characters.", nameof(name));
        }

        RequireSide(width, nameof(width));
        RequireSide(height, nameof(height));

        if (fps is < 1 or > MaxFps)
        {
            throw new ArgumentException($"Frame rate must be between 1 and {MaxFps}.", nameof(fps));
        }

        if (crf is < MinCrf or > MaxCrf)
        {
            throw new ArgumentException($"Quality (crf) must be between {MinCrf} and {MaxCrf}.", nameof(crf));
        }

        if (!AudioKbpsChoices.Contains(audioKbps))
        {
            throw new ArgumentException($"Audio bitrate {audioKbps} kbps is not offered.", nameof(audioKbps));
        }

        return new Preset(id, name, width, height, fps, crf, audioKbps);
    }

    // Checked character by character: a regex '$' would let a trailing newline through.
    private static bool IsSafeId(string? id)
    {
        if (string.IsNullOrEmpty(id) || id.Length > MaxIdLength || id[0] == '-' || id[^1] == '-')
        {
            return false;
        }

        for (var i = 0; i < id.Length; i++)
        {
            var c = id[i];
            var ok = c is >= 'a' and <= 'z' or >= '0' and <= '9' || (c == '-' && id[i - 1] != '-');
            if (!ok)
            {
                return false;
            }
        }

        return true;
    }

    // libx264 with yuv420p needs even sizes.
    private static void RequireSide(int value, string name)
    {
        if (value is < 2 or > MaxSide || value % 2 != 0)
        {
            throw new ArgumentException($"Each side must be an even number from 2 to {MaxSide}.", name);
        }
    }
}
