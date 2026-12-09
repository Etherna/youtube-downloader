using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using CliWrap;
using CliWrap.Buffered;
using PowerKit;
using Xunit;
using YoutubeExplode.Common;
using YoutubeExplode.Converter.Tests.Utils;
using YoutubeExplode.Videos.ClosedCaptions;
using YoutubeExplode.Videos.Streams;

namespace YoutubeExplode.Converter.Tests;

// This file belongs to the fork: see items 9, 10 and 11 of the fork delta in AGENTS.md.
// Unlike the other tests, these don't talk to YouTube: a fake HTTP handler serves
// the media stream and the closed caption track.
public class EmbeddedCaptionSpecs : IAsyncLifetime
{
    public async Task InitializeAsync() => await FFmpeg.InitializeAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    // Downloads a video with the given closed caption track, and reads the captions back
    // from the file: the start, the end and the first word of each one.
    private static async Task<IReadOnlyList<(string, string, string)>> DownloadCaptionsAsync(
        string containerName,
        string trackContent
    )
    {
        using var dir = TempDirectory.Create();
        var filePath = Path.Combine(dir.Path, $"video.{containerName}");

        // A few seconds of sound stand in for the media stream
        var streamFilePath = Path.Combine(dir.Path, $"stream.{containerName}");
        await Cli.Wrap(FFmpeg.FilePath)
            .WithArguments(["-f", "lavfi", "-i", "sine=duration=6", "-nostdin", streamFilePath])
            .ExecuteAsync();

        var streamContent = await File.ReadAllBytesAsync(streamFilePath);

        using var youtube = new YoutubeClient(
            new HttpClient(new FakeYoutubeHandler(streamContent, trackContent))
        );

        await youtube.Videos.DownloadAsync(
            [
                new AudioOnlyStreamInfo(
                    // Not throttled, so that the stream is requested as a single segment
                    "https://youtube.test/stream?ratebypass=yes",
                    new Container(containerName),
                    new FileSize(streamContent.Length),
                    new Bitrate(64_000),
                    "",
                    null,
                    null
                ),
            ],
            [
                new ClosedCaptionTrackInfo(
                    "https://youtube.test/track",
                    new Language("en", "English"),
                    false
                ),
            ],
            new ConversionRequestBuilder(filePath).Build()
        );

        var subtitles = await Cli.Wrap(FFmpeg.FilePath)
            .WithArguments(["-i", filePath, "-f", "srt", "-nostdin", "-"])
            .ExecuteBufferedAsync();

        return Regex
            .Matches(subtitles.StandardOutput, @"(\S+) --> (\S+)\r?\n(\S+)")
            .Select(m => (m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value))
            .ToArray();
    }

    [Theory]
    [InlineData("mp4")]
    [InlineData("webm")]
    public async Task I_can_download_a_video_with_subtitles_and_get_every_caption_with_a_valid_duration(
        string containerName
    )
    {
        // Act
        var captions = await DownloadCaptionsAsync(
            containerName,
            """
            <timedtext format="3">
              <body>
                <!-- Out of order -->
                <p t="3000" d="1000">three</p>
                <p t="1000" d="1000">one</p>
                <!-- Made of a line break only, and starts before the one above ends -->
                <p t="1500" d="10">&#10;</p>
                <!-- Lasts 99 hours: longer than the video, and past the start of the next one -->
                <p t="2000" d="356400000">two</p>
                <!-- Its text reads as one more caption of an SRT file -->
                <p t="4000" d="1000">four&#10;&#10;9&#10;00:00:08,000 --&gt; 00:00:09,000&#10;nine</p>
                <!-- Ends before it starts -->
                <p t="5500" d="-500">five</p>
                <!-- Lasts 99 hours, and is the last one -->
                <p t="6000" d="356400000">six</p>
              </body>
            </timedtext>
            """
        );

        // Assert
        captions
            .Should()
            .Equal(
                ("00:00:01,000", "00:00:02,000", "one"),
                // Ends where the next one starts
                ("00:00:02,000", "00:00:03,000", "two"),
                ("00:00:03,000", "00:00:04,000", "three"),
                // Is a single caption
                ("00:00:04,000", "00:00:05,000", "four"),
                // Has no duration
                ("00:00:05,500", "00:00:05,500", "five"),
                // Lasts 12 hours, the longest the converter lets a caption last
                ("00:00:06,000", "12:00:06,000", "six")
            );
    }

    [Fact]
    public async Task I_can_download_a_video_as_an_mp4_file_with_subtitles_and_get_every_caption_at_its_time()
    {
        // Act
        var captions = await DownloadCaptionsAsync(
            "mp4",
            """
            <timedtext format="3">
              <body>
                <!-- Starts 50 minutes into the video -->
                <p t="3000000" d="1000">one</p>
                <!-- Starts an hour after the one above ends -->
                <p t="6601000" d="1000">two</p>
              </body>
            </timedtext>
            """
        );

        // Assert
        captions
            .Should()
            .Equal(
                ("00:50:00,000", "00:50:01,000", "one"),
                ("01:50:01,000", "01:50:02,000", "two")
            );
    }

    [Fact]
    public async Task I_can_download_a_video_with_subtitles_that_have_no_captions()
    {
        // Act
        var captions = await DownloadCaptionsAsync(
            "mp4",
            """
            <timedtext format="3">
              <body>
              </body>
            </timedtext>
            """
        );

        // Assert
        captions.Should().BeEmpty();
    }

    private class FakeYoutubeHandler(byte[] streamContent, string trackContent) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    RequestMessage = request,
                    Content =
                        request.RequestUri?.AbsolutePath == "/track"
                            ? new StringContent(trackContent)
                            : new ByteArrayContent(streamContent),
                }
            );
    }
}
