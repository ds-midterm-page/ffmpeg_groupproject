namespace MediaTool.Core.Formats;

/// <summary>
/// Easy mode's automatic quality choice: the highest-resolution video that has sound and fits the
/// 50 MB limit (the picker already caps resolution at 1280). Null when no such video exists.
/// </summary>
public static class SimpleChoice
{
    public static QualityOption? Pick(IReadOnlyList<QualityOption> options) =>
        options
            .Where(o => o is { Kind: QualityKind.Video, HasAudio: true, RemoveAudio: false, ExceedsLimit: false })
            .OrderByDescending(o => Math.Min(o.Width ?? 0, o.Height ?? 0))
            .FirstOrDefault();
}
