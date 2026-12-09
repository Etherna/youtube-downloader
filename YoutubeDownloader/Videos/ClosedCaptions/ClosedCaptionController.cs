using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using PowerKit.Extensions;
using YoutubeExplode.Bridge;
using YoutubeExplode.Exceptions;
using YoutubeExplode.Utils;

namespace YoutubeExplode.Videos.ClosedCaptions;

internal class ClosedCaptionController(HttpClient http) : VideoController(http)
{
    public async ValueTask<ClosedCaptionTrackResponse> GetClosedCaptionTrackResponseAsync(
        string url,
        CancellationToken cancellationToken = default
    )
    {
        // Enforce known format
        var urlWithFormat = url.Pipe(s => UrlEx.SetQueryParameter(s, "format", "3"))
            .Pipe(s => UrlEx.SetQueryParameter(s, "fmt", "3"));

        var raw = await Http.GetStringAsync(urlWithFormat, cancellationToken);

        // The fork reports a response that is not a closed caption track, as one with no
        // content is, with the exception of the library: upstream lets the one of the XML
        // parser through.
        try
        {
            return ClosedCaptionTrackResponse.Parse(raw);
        }
        catch (XmlException ex)
        {
            throw new YoutubeExplodeException(
                $"Failed to extract the closed captions from the track response: {ex.Message}"
            );
        }
    }
}
