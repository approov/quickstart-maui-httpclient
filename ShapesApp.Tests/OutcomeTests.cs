using System.Security.Authentication;
using Approov;
using ShapesApp.Shapes;
using Xunit;

namespace ShapesApp.Tests;

public class OutcomeTests
{
    [Fact]
    public void HelloIsConnected()
    {
        var outcome = Outcome.FromResponse(true, 200, "Hello, World!", "6633bb4f-ed6c-4ff7-8387-4a97703d0371");
        Assert.Equal(Graphic.Hello, outcome.Graphic);
        Assert.Equal("200", outcome.Pill);
        Assert.Equal(Tone.Ok, outcome.Tone);
        Assert.Equal("Connected", outcome.Title);
        Assert.Equal("The app reached shapes.approov.io.", outcome.Body);
        Assert.Equal("6633bb4f-ed6c-4ff7-8387-4a97703d0371", outcome.RequestId);
        Assert.False(outcome.IsShape);
    }

    [Fact]
    public void ShapeShowsNameAndStatus()
    {
        var outcome = Outcome.FromResponse(false, 200,
            "{\"shape\":\"Circle\",\"status\":\"Circle (approoved and api key valid)\"}", null);
        Assert.Equal(Graphic.Circle, outcome.Graphic);
        Assert.Equal("Circle", outcome.Title);
        Assert.Equal("Circle (approoved and api key valid)", outcome.Body);
        Assert.Null(outcome.RequestId);
        Assert.True(outcome.IsShape);
        Assert.Equal("Shapes GET /v3/shapes 200 - -", outcome.LogLine("/v3/shapes"));
    }

    [Theory]
    [InlineData("Square", Graphic.Square)]
    [InlineData("triangle", Graphic.Triangle)]
    [InlineData("Rectangle", Graphic.Rectangle)]
    public void EveryShapeHasItsGraphic(string shape, Graphic graphic)
    {
        Assert.Equal(graphic, Outcome.FromResponse(false, 200, $"{{\"shape\":\"{shape}\"}}", null).Graphic);
    }

    [Fact]
    public void InstallSignatureIsRead()
    {
        var outcome = Outcome.FromResponse(false, 200,
            "{\"shape\":\"Square\",\"status\":\"s\",\"message_signature\":{\"install\":\"valid\"},\"error\":null}", "r1");
        Assert.Equal("valid", outcome.InstallSignature);
        Assert.Equal("r1", outcome.RequestId);
    }

    [Fact]
    public void UnknownShapeShowsTheValue()
    {
        var outcome = Outcome.FromResponse(false, 200, "{\"shape\":\"Hexagon\"}", null);
        Assert.Equal(Graphic.Idle, outcome.Graphic);
        Assert.Equal("Hexagon", outcome.Title);
        Assert.Equal("Unknown shape", outcome.Body);
        Assert.Equal(Tone.Ok, outcome.Tone);
    }

    [Fact]
    public void RejectionUsesTheErrorObject()
    {
        const string body = "{\"status\":\"missing approov token\",\"error\":{\"stage\":\"approov_token\"," +
            "\"code\":\"token_missing\",\"reason\":\"the request has no Approov-Token header\"," +
            "\"hint\":\"Add the token.\",\"request_id\":\"601dae09-3e9d-4a12-996b-5b68838a0115\"}}";
        var outcome = Outcome.FromResponse(false, 400, body, "header-id");
        Assert.Equal(Graphic.Rejected, outcome.Graphic);
        Assert.Equal("400", outcome.Pill);
        Assert.Equal(Tone.Error, outcome.Tone);
        Assert.Equal("token_missing", outcome.Code);
        Assert.Equal("The request has no Approov-Token header", outcome.Title);
        Assert.Null(outcome.Body);
        Assert.Equal("Add the token.", outcome.Hint);
        Assert.Equal("601dae09-3e9d-4a12-996b-5b68838a0115", outcome.RequestId);
        Assert.Equal("Shapes GET /v3/shapes 400 token_missing 601dae09-3e9d-4a12-996b-5b68838a0115",
            outcome.LogLine("/v3/shapes"));
    }

    [Fact]
    public void RejectionWithoutErrorUsesStatusAndHeaderId()
    {
        var outcome = Outcome.FromResponse(false, 401, "{\"status\":\"invalid api key\"}", "abc");
        Assert.Equal("invalid api key", outcome.Title);
        Assert.Null(outcome.Code);
        Assert.StartsWith("Check that the URL is https://shapes.approov.io", outcome.Hint);
        Assert.Equal("abc", outcome.RequestId);
    }

    [Theory]
    [InlineData("<html>Forbidden</html>")]
    [InlineData("")]
    [InlineData("[1,2]")]
    [InlineData("{\"status\":5}")]
    public void BodyWithoutStatusIsRequestRejected(string body)
    {
        var outcome = Outcome.FromResponse(false, 403, body, null);
        Assert.Equal("Request rejected", outcome.Title);
        Assert.Equal(Graphic.Rejected, outcome.Graphic);
    }

    [Fact]
    public void ServerErrorKeepsTheCodeAndId()
    {
        var outcome = Outcome.FromResponse(false, 502,
            "{\"error\":{\"code\":\"upstream\",\"reason\":\"x\",\"request_id\":\"id5\"}}", null);
        Assert.Equal("The server failed", outcome.Title);
        Assert.Equal("upstream", outcome.Code);
        Assert.Equal("id5", outcome.RequestId);
        Assert.StartsWith("Try again.", outcome.Hint);
    }

    [Fact]
    public void NotFoundUsesTheErrorObject()
    {
        var outcome = Outcome.FromResponse(false, 404,
            "{\"error\":{\"code\":\"route_not_found\",\"reason\":\"no such route\",\"hint\":\"h\"}}", null);
        Assert.Equal("No such route", outcome.Title);
        Assert.Equal("route_not_found", outcome.Code);
    }

    [Fact]
    public void TimeoutSaysFifteenSeconds()
    {
        var outcome = Outcome.TimedOut();
        Assert.Equal("No response", outcome.Pill);
        Assert.Equal(Tone.Network, outcome.Tone);
        Assert.Equal(Graphic.Offline, outcome.Graphic);
        Assert.Equal("Couldn't reach the server", outcome.Title);
        Assert.Equal("The request timed out after 15 seconds.", outcome.Body);
        Assert.Equal("Shapes GET /v1/shapes no-response - -", outcome.LogLine("/v1/shapes"));
        Assert.Equal(TimeSpan.FromSeconds(15), Outcome.RequestTimeout);
    }

    [Fact]
    public void NetworkErrorShowsThePlatformMessage()
    {
        var error = new HttpRequestException("Connection refused (localhost:9)",
            new System.Net.Sockets.SocketException(61));
        var outcome = Outcome.FromFailure(error);
        Assert.Equal("No response", outcome.Pill);
        Assert.Equal(new System.Net.Sockets.SocketException(61).Message, outcome.Body);
        Assert.Equal("no-response", outcome.LogStatus);
    }

    [Fact]
    public void WrapperMessagesAreSkipped()
    {
        var error = new HttpRequestException("The SSL connection could not be established, see inner exception.",
            new AuthenticationException("The remote certificate was rejected."));
        Assert.Equal("The remote certificate was rejected.", Outcome.FromFailure(error).Body);
    }

    [Fact]
    public void TheInnermostMessageIsShown()
    {
        // AndroidMessageHandler with a refused certificate
        var error = new HttpRequestException("Connection failure",
            new IOException("The remote certificate was rejected by the provided RemoteCertificateValidationCallback.",
                new Exception("Exception_WasThrown, Java.Security.Cert.CertificateException")));
        Assert.Equal("The remote certificate was rejected by the provided RemoteCertificateValidationCallback.",
            Outcome.FromFailure(error).Body);
    }

    [Fact]
    public void RejectionShowsArcAndReasons()
    {
        var outcome = Outcome.FromFailure(new RejectionException("token fetch: rejected", "ABCDEFGH", "debug,rooted"));
        Assert.Equal("Not sent", outcome.Pill);
        Assert.Equal(Tone.Error, outcome.Tone);
        Assert.Equal("The device failed Approov's checks", outcome.Title);
        Assert.Equal("token fetch: rejected", outcome.Body);
        Assert.Equal("ARC: ABCDEFGH. Rejection reasons: debug,rooted. Send the ARC to Approov support to find out why.",
            outcome.Hint);
        Assert.Null(outcome.RequestId);
        Assert.Equal("Shapes GET /v3/shapes not-sent - -", outcome.LogLine("/v3/shapes"));
    }

    [Fact]
    public void RejectionWithoutReasonsLeavesThemOut()
    {
        var outcome = Outcome.FromFailure(new RejectionException("rejected", "ABC"));
        Assert.Equal("ARC: ABC. Send the ARC to Approov support to find out why.", outcome.Hint);
    }

    [Fact]
    public void ApproovNetworkingIsAmber()
    {
        var outcome = Outcome.FromFailure(new NetworkingErrorException("fetchToken network error: NO_NETWORK"));
        Assert.Equal("Approov couldn't reach its service", outcome.Title);
        Assert.Equal(Tone.Network, outcome.Tone);
        Assert.Equal(Graphic.Offline, outcome.Graphic);
        Assert.Equal("Check that the device is online, then try again.", outcome.Hint);
    }

    [Fact]
    public void ApproovPinningError()
    {
        var outcome = Outcome.FromFailure(new PinningErrorException("no pins"));
        Assert.Equal("The connection failed Approov's pinning check", outcome.Title);
    }

    [Fact]
    public void OtherApproovErrorsAreSetup()
    {
        var outcome = Outcome.FromFailure(new HttpRequestException("wrapped", new PermanentException("fetchToken: BAD_URL")));
        Assert.Equal("Approov isn't set up correctly", outcome.Title);
        Assert.Equal("fetchToken: BAD_URL", outcome.Body);
        Assert.StartsWith("Check the Approov setup steps", outcome.Hint);
    }

    [Fact]
    public void RefusedCertificateIsPinningOnlyWithApproov()
    {
        var error = new HttpRequestException("The SSL connection could not be established, see inner exception.",
            new AuthenticationException("The remote certificate was rejected by the provided RemoteCertificateValidationCallback."));
        Assert.Equal("The connection failed Approov's pinning check", Outcome.FromFailure(error, approovClient: true).Title);
        Assert.Equal("Couldn't reach the server", Outcome.FromFailure(error, approovClient: false).Title);
    }

    [Theory]
    [InlineData("https://shapes.approov.io/v1/shapes/", "/v1/shapes")]
    [InlineData("https://shapes.approov.io/v3/shapes", "/v3/shapes")]
    [InlineData("https://shapes.approov.io/hello", "/hello")]
    [InlineData("https://shapes.approov.io/", "/")]
    [InlineData("not a url", "/")]
    public void PathIgnoresTheTrailingSlash(string url, string path)
    {
        Assert.Equal(path, Outcome.PathOf(url));
    }
}
