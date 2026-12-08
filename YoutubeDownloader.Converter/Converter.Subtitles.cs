using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PowerKit.Extensions;
using YoutubeExplode.Videos.ClosedCaptions;

namespace YoutubeExplode.Converter;

// This file belongs to the fork: see item 9 of the fork delta in AGENTS.md
internal partial class Converter
{
    // No caption lasts longer than the longest video YouTube accepts.
    // A longer duration is not valid, and FFmpeg's MP4 muxer fails on a subtitle that lasts
    // int.MaxValue units of the time base of its stream: 24 days, with the millisecond that
    // the converter sets.
    private static readonly TimeSpan MaxSubtitleDuration = TimeSpan.FromHours(12);

    private static string FormatSubtitleTimestamp(TimeSpan value) =>
        Math.Floor(value.TotalHours).ToString("00", CultureInfo.InvariantCulture)
        + ':'
        + value.Minutes.ToString("00", CultureInfo.InvariantCulture)
        + ':'
        + value.Seconds.ToString("00", CultureInfo.InvariantCulture)
        + ','
        + value.Milliseconds.ToString("000", CultureInfo.InvariantCulture);

    // Writes a closed caption track to an SRT file, like ClosedCaptionClient.DownloadAsync(...),
    // but with durations that FFmpeg can mux: a caption ends when the next one starts at the
    // latest, and never lasts longer than the limit above.
    // Upstream leaves the durations to FFmpeg's -fix_sub_duration option, which never writes
    // the last subtitle of an input.
    private async ValueTask DownloadSubtitlesAsync(
        ClosedCaptionTrackInfo trackInfo,
        string filePath,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default
    )
    {
        var track = await videoClient.ClosedCaptions.GetAsync(trackInfo, cancellationToken);

        // The next caption is the next one in time, whatever the order of the track
        var captions = track.Captions.OrderBy(c => c.Offset).ToArray();

        using var writer = File.CreateText(filePath);

        foreach (var (i, caption) in captions.Index())
        {
            cancellationToken.ThrowIfCancellationRequested();

            // FFmpeg doesn't read a caption whose text is made of line breaks only, as many
            // of an auto-generated track are, so such a caption doesn't end the one before it
            var nextCaption = captions
                .Skip(i + 1)
                .FirstOrDefault(c => c.Text.Any(ch => ch is not ('\r' or '\n')));

            var latestEnd = caption.Offset + MaxSubtitleDuration;
            if (nextCaption is not null && nextCaption.Offset < latestEnd)
                latestEnd = nextCaption.Offset;

            var end = (caption.Offset + caption.Duration).Clamp(caption.Offset, latestEnd);

            // Line number
            await writer.WriteLineAsync((i + 1).ToString(CultureInfo.InvariantCulture));

            // Time start --> time end
            await writer.WriteLineAsync(
                FormatSubtitleTimestamp(caption.Offset) + " --> " + FormatSubtitleTimestamp(end)
            );

            // Content, with the arrow sequence replaced as ClosedCaptionClient does
            // https://github.com/Tyrrrz/YoutubeExplode/issues/755
            await writer.WriteLineAsync(
                caption.Text.Replace("-->", "––>", StringComparison.Ordinal)
            );

            await writer.WriteLineAsync();

            progress?.Report((i + 1.0) / captions.Length);
        }
    }
}
