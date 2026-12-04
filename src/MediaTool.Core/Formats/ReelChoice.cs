namespace MediaTool.Core.Formats;

/// <summary>
/// The Reels page has two buttons and no menu, so the app decides: the best video with sound that fits the
/// limits, and the highest-bitrate MP3 that stays under 50 MB. Either is null when nothing fits.
/// </summary>
public static class ReelChoice
{
    public static QualityOption? Video(IReadOnlyList<QualityOption> options) => SimpleChoice.Pick(options);

    public static QualityOption? Music(IReadOnlyList<QualityOption> options) =>
        options
            .Where(o => o is { Kind: QualityKind.Audio, Mp3BitrateKbps: not null, ExceedsLimit: false })
            .OrderByDescending(o => o.Mp3BitrateKbps)
            .FirstOrDefault();
}
