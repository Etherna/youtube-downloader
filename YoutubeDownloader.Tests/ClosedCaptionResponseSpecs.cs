using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Xunit;
using Xunit.Abstractions;
using YoutubeExplode.Common;
using YoutubeExplode.Exceptions;
using YoutubeExplode.Videos.ClosedCaptions;

namespace YoutubeExplode.Tests;

// This file belongs to the fork: see item 12 of the fork delta in AGENTS.md.
// Unlike the other tests, this one doesn't talk to YouTube: a fake HTTP handler answers
// the request of the closed caption track.
public class ClosedCaptionResponseSpecs(ITestOutputHelper testOutput)
{
    [Fact]
    public async Task I_can_try_to_get_a_closed_caption_track_and_get_an_error_if_the_response_has_no_content()
    {
        // Arrange
        using var youtube = new YoutubeClient(new HttpClient(new FakeYoutubeHandler()));

        var trackInfo = new ClosedCaptionTrackInfo(
            "https://youtube.test/track",
            new Language("en", "English"),
            false
        );

        // Act
        var act = async () => await youtube.Videos.ClosedCaptions.GetAsync(trackInfo);

        // Assert
        var ex = (await act.Should().ThrowAsync<YoutubeExplodeException>()).Which;
        ex.Message.Should().Contain("closed captions");

        testOutput.WriteLine(ex.ToString());
    }

    private class FakeYoutubeHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    RequestMessage = request,
                    Content = new StringContent(""),
                }
            );
    }
}
