using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using YoutubeExplode.Common;
using YoutubeExplode.Converter;
using YoutubeExplode.Videos.Streams;

namespace YoutubeExplode.AotCompatibility;

// Native AOT compatibility probe for YoutubeDownloader and YoutubeDownloader.Converter.
// The gate is the publish, which compiles both assemblies whole: see the project file.
// Running the published binary then shows that the compiled code works against YouTube.
// Usage: <binary> [video ID or URL] [output file path]
// With an output file path the video is also downloaded and muxed through FFmpeg.
public static class Program
{
    public static async Task Main(string[] args)
    {
        var videoIdOrUrl = args.ElementAtOrDefault(0) ?? "9bZkp7q19f0";
        var outputFilePath = args.ElementAtOrDefault(1);

        using var youtube = new YoutubeClient();

        var video = await youtube.Videos.GetAsync(videoIdOrUrl);
        Console.WriteLine($"Video: {video.Title} by {video.Author.ChannelTitle}, {video.Duration}");

        var streamManifest = await youtube.Videos.Streams.GetManifestAsync(video.Id);
        var audioStreamInfo = streamManifest.GetAudioOnlyStreams().GetWithHighestBitrate();
        Console.WriteLine(
            $"Streams: {streamManifest.Streams.Count}, "
                + $"best audio {audioStreamInfo.Container.Name} at {audioStreamInfo.Bitrate}"
        );

        var trackManifest = await youtube.Videos.ClosedCaptions.GetManifestAsync(video.Id);
        var trackInfo = trackManifest.Tracks.FirstOrDefault();
        var track = trackInfo is not null
            ? await youtube.Videos.ClosedCaptions.GetAsync(trackInfo)
            : null;
        Console.WriteLine(
            $"Closed captions: {trackManifest.Tracks.Count} tracks, "
                + $"{track?.Captions.Count ?? 0} captions in the first one"
        );

        var channel = await youtube.Channels.GetAsync(video.Author.ChannelId);
        var uploads = await youtube.Channels.GetUploadsAsync(channel.Id).CollectAsync(5);
        Console.WriteLine($"Channel: {channel.Title}, {uploads.Count} uploads listed");

        var results = await youtube.Search.GetVideosAsync(video.Title).CollectAsync(5);
        Console.WriteLine($"Search: {results.Count} videos, first {results.First().Title}");

        if (outputFilePath is not null)
        {
            await youtube.Videos.DownloadAsync(video.Id, outputFilePath);
            Console.WriteLine($"Download: {new FileInfo(outputFilePath).Length} bytes");
        }
    }
}
