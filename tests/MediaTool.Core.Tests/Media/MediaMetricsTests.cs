using FluentAssertions;
using MediaTool.Core.Download;
using MediaTool.Core.Formats;
using MediaTool.Core.Metadata;
using MediaTool.Media;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace MediaTool.Core.Tests.Media;

/// <summary>What the app reports to Prometheus about downloads and previews.</summary>
public sealed class MediaMetricsTests : IDisposable
{
    private const long MB = 1024 * 1024;

    private readonly MediaMetrics _metrics = new();
    private readonly MetricCollector _collected;
    private readonly IYtDlpClient _client = Substitute.For<IYtDlpClient>();
    private readonly ITempFileManager _temp = Substitute.For<ITempFileManager>();
    private readonly IFfmpegRunner _ffmpeg = Substitute.For<IFfmpegRunner>();
    private readonly JobStore _store = new();

    private static readonly QualityOption Hd = new("720p", QualityKind.Video, "136+140", "mp4", 1280, 720, true, 30 * MB, false, false);
    private static readonly QualityOption Mp3 = new("MP3 192 kbps", QualityKind.Audio, "251", "mp3", null, null, true, 5 * MB, true, false, Mp3BitrateKbps: 192);

    public MediaMetricsTests()
    {
        _collected = new MetricCollector(_metrics);
        _temp.CreateJobFolder(Arg.Any<Guid>()).Returns(ci => Path.Combine(Path.GetTempPath(), ci.Arg<Guid>().ToString("N")));
    }

    public void Dispose()
    {
        _collected.Dispose();
        _metrics.Dispose();
    }

    private DownloadJobRunner Runner => new(_client, _temp, _ffmpeg, _store, NullLogger<DownloadJobRunner>.Instance, _metrics);

    private async Task RunAsync(QualityOption option, CancellationToken token = default)
    {
        var request = new DownloadRequest(new Uri("https://youtu.be/abc"), "Title", option);
        var job = _store.Create(request);
        await Runner.RunAsync(job.Id, request, token);
    }

    [Fact]
    public void Uses_one_named_meter()
    {
        _metrics.Meter.Name.Should().Be(MediaMetrics.MeterName).And.Be("MediaTool");
    }

    [Fact]
    public async Task Successful_video_download_is_counted_with_size_and_duration()
    {
        _temp.FindOutput(Arg.Any<Guid>()).Returns(new OutputFile("media.mp4", 30 * MB));

        await RunAsync(Hd);

        _collected.Sum("mediatool.downloads.started", "kind", "video").Should().Be(1);
        _collected.Sum("mediatool.downloads.completed", "kind", "video").Should().Be(1);
        _collected.Sum("mediatool.downloads.failed").Should().Be(0);
        _collected.Sum("mediatool.downloads.bytes", "kind", "video").Should().Be(30 * MB);
        _collected.Count("mediatool.downloads.duration").Should().Be(1);
    }

    [Fact]
    public async Task Mp3_download_is_counted_as_audio_and_as_a_conversion()
    {
        _temp.FindOutput(Arg.Any<Guid>()).Returns(new OutputFile("media.webm", 4 * MB), new OutputFile("media.mp3", 5 * MB));

        await RunAsync(Mp3);

        _collected.Sum("mediatool.downloads.completed", "kind", "audio").Should().Be(1);
        _collected.Sum("mediatool.mp3.conversions", "bitrate", "192").Should().Be(1);
    }

    [Fact]
    public async Task Failure_is_counted_with_its_reason()
    {
        _client.DownloadAsync(default!, default!, default!, default)
            .ThrowsAsyncForAnyArgs(new YtDlpException(1, Fixture.Read(Path.Combine("ytdlp_errors", "removed.txt"))));

        await RunAsync(Hd);

        _collected.Sum("mediatool.downloads.failed", "reason", nameof(MediaError.Removed)).Should().Be(1);
        _collected.Sum("mediatool.downloads.completed").Should().Be(0);
    }

    [Fact]
    public async Task Too_large_before_download_is_counted_as_failed()
    {
        await RunAsync(Hd with { ExceedsLimit = true });

        _collected.Sum("mediatool.downloads.failed", "reason", nameof(MediaError.TooLarge)).Should().Be(1);
    }

    [Fact]
    public async Task Cancelled_download_is_counted_separately()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _client.DownloadAsync(default!, default!, default!, default).ThrowsAsyncForAnyArgs(new OperationCanceledException(cts.Token));

        await RunAsync(Hd, cts.Token);

        _collected.Sum("mediatool.downloads.failed", "reason", "Cancelled").Should().Be(1);
    }

    [Fact]
    public async Task Jobs_in_progress_goes_back_to_zero()
    {
        _temp.FindOutput(Arg.Any<Guid>()).Returns(new OutputFile("media.mp4", MB));
        await RunAsync(Hd);

        _client.DownloadAsync(default!, default!, default!, default).ThrowsAsyncForAnyArgs(new IOException("disk"));
        await RunAsync(Hd);

        _collected.Sum("mediatool.downloads.in_progress").Should().Be(0);
        _collected.Count("mediatool.downloads.in_progress").Should().Be(4, "each job adds one and removes one");
    }

    [Fact]
    public async Task Preview_lookups_are_counted_by_result()
    {
        _client.GetMetadataJsonAsync(Arg.Any<Uri>(), Arg.Any<CancellationToken>()).Returns(Fixture.Read("youtube_video.json"));
        var service = new MetadataService(_client, NullLogger<MetadataService>.Instance, _metrics);

        await service.GetMetadataAsync("https://youtu.be/abc");
        await service.GetMetadataAsync("https://vimeo.com/1");

        _collected.Sum("mediatool.previews", "result", "ok").Should().Be(1);
        _collected.Sum("mediatool.previews", "result", nameof(MediaError.UnsupportedSite)).Should().Be(1);
    }

    [Fact]
    public async Task Services_work_without_metrics()
    {
        _temp.FindOutput(Arg.Any<Guid>()).Returns(new OutputFile("media.mp4", MB));
        var request = new DownloadRequest(new Uri("https://youtu.be/abc"), "Title", Hd);
        var job = _store.Create(request);

        await new DownloadJobRunner(_client, _temp, _ffmpeg, _store, NullLogger<DownloadJobRunner>.Instance).RunAsync(job.Id, request, default);

        _store.Get(job.Id)!.Status.Should().Be(JobStatus.Completed);
    }
}
