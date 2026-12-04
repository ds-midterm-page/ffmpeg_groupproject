using MediaTool.Core.Formats;
using MediaTool.Core.Presets;
using MediaTool.Core.Trim;

namespace MediaTool.Core.Download;

/// <summary>Builds ffmpeg argument lists. Never a shell string: each item reaches ffmpeg as-is.</summary>
public static class FfmpegArguments
{
    /// <summary>Copy the video stream(s) without re-encoding and drop every audio stream.</summary>
    public static IReadOnlyList<string> RemoveAudio(string inputPath, string outputPath)
    {
        RequireFullPath(inputPath, nameof(inputPath));
        RequireFullPath(outputPath, nameof(outputPath));
        if (string.Equals(inputPath, outputPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("ffmpeg cannot write over its own input.", nameof(outputPath));
        }

        return
        [
            "-hide_banner",
            "-nostdin",
            "-y",
            "-i", inputPath,
            "-map", "0:v",
            "-c", "copy",
            "-an",
            outputPath,
        ];
    }

    /// <summary>Encode the first audio stream to constant-bitrate MP3, dropping any video.</summary>
    public static IReadOnlyList<string> ToMp3(string inputPath, string outputPath, int kbps)
    {
        RequireFullPath(inputPath, nameof(inputPath));
        RequireFullPath(outputPath, nameof(outputPath));
        if (!AudioQuality.IsOfferedMp3Bitrate(kbps))
        {
            throw new ArgumentException($"Unsupported MP3 bitrate {kbps} kbps.", nameof(kbps));
        }

        if (!Path.GetExtension(outputPath).Equals(".mp3", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("MP3 output must end in .mp3.", nameof(outputPath));
        }

        if (string.Equals(inputPath, outputPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("ffmpeg cannot write over its own input.", nameof(outputPath));
        }

        return
        [
            "-hide_banner",
            "-nostdin",
            "-y",
            "-i", inputPath,
            "-map", "0:a:0",
            "-vn",
            "-c:a", "libmp3lame",
            "-b:a", kbps.ToString(System.Globalization.CultureInfo.InvariantCulture) + "k",
            outputPath,
        ];
    }

    /// <summary>
    /// Cut <paramref name="range"/> out of the video. <c>-ss</c> comes after <c>-i</c> and the streams are re-encoded,
    /// so the cut is frame accurate and the output lasts exactly <see cref="TrimRange.Length"/>.
    /// </summary>
    public static IReadOnlyList<string> Trim(string inputPath, string outputPath, TrimRange range)
    {
        ArgumentNullException.ThrowIfNull(range);
        RequireFullPath(inputPath, nameof(inputPath));
        RequireFullPath(outputPath, nameof(outputPath));
        if (string.Equals(inputPath, outputPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("ffmpeg cannot write over its own input.", nameof(outputPath));
        }

        return
        [
            "-hide_banner",
            "-nostdin",
            "-y",
            "-i", inputPath,
            "-ss", TrimRange.ToFfmpegSeconds(range.Start),
            "-t", TrimRange.ToFfmpegSeconds(range.Length),
            "-map", "0:v:0",
            "-map", "0:a:0?",
            "-c:v", "libx264",
            "-preset", "veryfast",
            "-crf", "23",
            "-pix_fmt", "yuv420p",
            "-c:a", "aac",
            "-movflags", "+faststart",
            outputPath,
        ];
    }

    /// <summary>
    /// Re-encode to a preset: fit the picture inside the preset size (black bars instead of stretching),
    /// set the frame rate, quality and audio bitrate, and cap the file at the 50 MB limit.
    /// Only the preset's validated numbers are written; its id and name never reach ffmpeg.
    /// </summary>
    public static IReadOnlyList<string> FromPreset(string inputPath, string outputPath, Preset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        RequireFullPath(inputPath, nameof(inputPath));
        RequireFullPath(outputPath, nameof(outputPath));
        if (string.Equals(inputPath, outputPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("ffmpeg cannot write over its own input.", nameof(outputPath));
        }

        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var w = preset.Width.ToString(inv);
        var h = preset.Height.ToString(inv);

        return
        [
            "-hide_banner",
            "-nostdin",
            "-y",
            "-i", inputPath,
            "-map", "0:v:0",
            "-map", "0:a:0?",
            "-vf", $"scale={w}:{h}:force_original_aspect_ratio=decrease,pad={w}:{h}:(ow-iw)/2:(oh-ih)/2,setsar=1",
            "-r", preset.Fps.ToString(inv),
            "-c:v", "libx264",
            "-preset", "veryfast",
            "-crf", preset.Crf.ToString(inv),
            "-pix_fmt", "yuv420p",
            "-c:a", "aac",
            "-b:a", preset.AudioKbps.ToString(inv) + "k",
            "-movflags", "+faststart",
            "-fs", SizeLimit.MaxBytes.ToString(inv),
            outputPath,
        ];
    }

    // Full paths can never be mistaken for ffmpeg options (they don't start with '-').
    private static void RequireFullPath(string path, string name)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException($"Expected a full file path but got '{path}'.", name);
        }
    }
}
