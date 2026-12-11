using System.Collections.Concurrent;
using System.Net;
using System.Security.Authentication;
using System.Text;
using ShapesApp.Shapes;
using Xunit;

namespace ShapesApp.Tests;

public class ShapesRequestTests
{
    const string Hello = "https://shapes.approov.io/hello";
    const string V3 = "https://shapes.approov.io/v3/shapes/";

    /// <summary>A transport that answers each request with the function given.</summary>
    sealed class Transport : HttpMessageHandler
    {
        readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer;
        public readonly ConcurrentQueue<HttpRequestMessage> Requests = new();

        public Transport(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer) => this.answer = answer;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests.Enqueue(request);
            return answer(request, token);
        }
    }

    sealed class Screen : ShapesRequest.IReceiver
    {
        public readonly ConcurrentQueue<string> Events = new();
        readonly SemaphoreSlim shown = new(0);
        public Outcome? Last;

        public void Loading(bool hello) => Events.Enqueue(hello ? "loading hello" : "loading shape");

        public void Show(Outcome outcome, bool animate)
        {
            Last = outcome;
            Events.Enqueue($"show {outcome.LogStatus} {(animate ? "animated" : "still")}");
            shown.Release();
        }

        public async Task<Outcome> NextResult()
        {
            Assert.True(await shown.WaitAsync(TimeSpan.FromSeconds(10)), "no result arrived");
            return Last!;
        }
    }

    static HttpResponseMessage Answer(HttpStatusCode status, string body, string? requestId = null)
    {
        var response = new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        if (requestId != null) response.Headers.Add("X-Request-ID", requestId);
        return response;
    }

    static (ShapesRequest request, ConcurrentQueue<string> log) NewRequest(Func<TimeSpan, Task>? delay = null)
    {
        var log = new ConcurrentQueue<string>();
        return (new ShapesRequest(action => action(), log.Enqueue, null, delay), log);
    }

    static ShapesEndpoints Endpoints(HttpMessageHandler transport, HttpClient? client = null)
    {
        client ??= new HttpClient(transport);
        client.DefaultRequestHeaders.Add("Api-Key", "yXClypapWNHIifHUWmBIyPFAm");
        return new ShapesEndpoints(client, Hello, V3, "quickstart-maui-httpclient");
    }

    [Fact]
    public async Task EveryRequestSendsTheQuickstartHeaderAndApiKey()
    {
        var transport = new Transport((_, _) => Task.FromResult(Answer(HttpStatusCode.OK, "Hello, World!", "id-1")));
        var (request, log) = NewRequest();
        var screen = new Screen();
        request.Attach(screen);

        Assert.True(request.Start(Endpoints(transport), hello: true));
        var hello = await screen.NextResult();
        Assert.True(request.Start(Endpoints(transport), hello: false));
        await screen.NextResult();

        var sent = transport.Requests.ToArray();
        Assert.Equal(2, sent.Length);
        Assert.Equal(Hello, sent[0].RequestUri!.ToString());
        Assert.Equal(V3, sent[1].RequestUri!.ToString());
        foreach (var message in sent)
        {
            Assert.Equal(HttpMethod.Get, message.Method);
            Assert.Equal("quickstart-maui-httpclient", Assert.Single(message.Headers.GetValues("X-Approov-Quickstart")));
        }
        Assert.Equal("Connected", hello.Title);
        Assert.Equal("Shapes GET /hello 200 - id-1", log.First());
    }

    [Fact]
    public async Task ARejectionBodyIsReadAndLogged()
    {
        const string body = "{\"status\":\"missing approov token\",\"error\":{\"code\":\"token_missing\"," +
            "\"reason\":\"the request has no Approov-Token header\",\"hint\":\"h\",\"request_id\":\"6e91b433\"}}";
        var transport = new Transport((_, _) => Task.FromResult(Answer(HttpStatusCode.BadRequest, body)));
        var (request, log) = NewRequest();
        var screen = new Screen();
        request.Attach(screen);

        request.Start(Endpoints(transport), hello: false);
        var outcome = await screen.NextResult();

        Assert.Equal("The request has no Approov-Token header", outcome.Title);
        Assert.Equal("Shapes GET /v3/shapes 400 token_missing 6e91b433", Assert.Single(log));
        Assert.Null(request.Pending);
    }

    [Fact]
    public async Task TapsWhileARequestIsInFlightAreIgnored()
    {
        var release = new TaskCompletionSource<HttpResponseMessage>();
        var transport = new Transport((_, _) => release.Task);
        var (request, log) = NewRequest();
        var screen = new Screen();
        request.Attach(screen);
        var endpoints = Endpoints(transport);

        Assert.True(request.Start(endpoints, hello: false));
        Assert.False(request.Start(endpoints, hello: false));
        Assert.False(request.Start(endpoints, hello: true));
        Assert.False(request.Pending);

        release.SetResult(Answer(HttpStatusCode.OK, "{\"shape\":\"Circle\"}"));
        await screen.NextResult();

        Assert.Single(transport.Requests);
        Assert.Single(log);
        Assert.Equal(new[] { "loading shape", "show 200 animated" }, screen.Events.ToArray());
        Assert.True(request.Start(endpoints, hello: true));
    }

    [Fact]
    public async Task TheDeadlineIsFifteenSecondsAndALateAnswerIsDropped()
    {
        var deadline = new TaskCompletionSource();
        TimeSpan? asked = null;
        var release = new TaskCompletionSource<HttpResponseMessage>();
        var cancelled = new TaskCompletionSource();
        var transport = new Transport((_, token) =>
        {
            token.Register(() => cancelled.TrySetResult());
            return release.Task;
        });
        var (request, log) = NewRequest(t => { asked = t; return deadline.Task; });
        var screen = new Screen();
        request.Attach(screen);

        request.Start(Endpoints(transport), hello: false);
        await Task.Delay(50);
        Assert.Empty(log);
        deadline.SetResult();
        var outcome = await screen.NextResult();

        Assert.Equal(TimeSpan.FromSeconds(15), asked);
        Assert.Equal("The request timed out after 15 seconds.", outcome.Body);
        Assert.Equal("Shapes GET /v3/shapes no-response - -", Assert.Single(log));
        await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));

        release.SetResult(Answer(HttpStatusCode.OK, "{\"shape\":\"Circle\"}"));
        await Task.Delay(100);
        Assert.Single(log);
        Assert.Null(request.Pending);
    }

    [Fact]
    public async Task TheDeadlineAlsoCoversWorkDoneBeforeTheRequestIsSent()
    {
        // The Approov service layer fetches its token synchronously inside SendAsync
        using var stuck = new ManualResetEventSlim(false);
        var transport = new Transport((_, _) =>
        {
            stuck.Wait(TimeSpan.FromSeconds(10));
            return Task.FromResult(Answer(HttpStatusCode.OK, "{\"shape\":\"Circle\"}"));
        });
        var log = new ConcurrentQueue<string>();
        var request = new ShapesRequest(action => action(), log.Enqueue, TimeSpan.FromMilliseconds(300));
        var screen = new Screen();
        request.Attach(screen);

        var started = DateTime.UtcNow;
        request.Start(Endpoints(transport), hello: false);
        var outcome = await screen.NextResult();
        stuck.Set();

        Assert.Equal("no-response", outcome.LogStatus);
        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task ARecreatedScreenGetsTheRequestInFlightAndItsResult()
    {
        var release = new TaskCompletionSource<HttpResponseMessage>();
        var transport = new Transport((_, _) => release.Task);
        var (request, log) = NewRequest();
        var oldScreen = new Screen();
        request.Attach(oldScreen);
        var endpoints = Endpoints(transport);
        request.Start(endpoints, hello: false);

        // The page is destroyed and created again while the request is in flight
        request.Detach(oldScreen);
        var newScreen = new Screen();
        request.Attach(newScreen);
        Assert.False(request.Start(endpoints, hello: false));

        release.SetResult(Answer(HttpStatusCode.OK, "{\"shape\":\"Square\"}"));
        var outcome = await newScreen.NextResult();

        Assert.Equal("Square", outcome.Title);
        Assert.Equal(new[] { "loading shape" }, oldScreen.Events.ToArray());
        Assert.Equal(new[] { "loading shape", "show 200 animated" }, newScreen.Events.ToArray());
        Assert.Single(transport.Requests);
        Assert.Single(log);

        // A screen created after the result shows it without animation
        var thirdScreen = new Screen();
        request.Attach(thirdScreen);
        Assert.Equal(new[] { "show 200 still" }, thirdScreen.Events.ToArray());
    }

    [Fact]
    public async Task OnlyShapeAnswersChangeTheInstallSignature()
    {
        var answers = new Queue<HttpResponseMessage>(new[]
        {
            Answer(HttpStatusCode.OK, "{\"shape\":\"Circle\",\"message_signature\":{\"install\":\"valid\"}}"),
            Answer(HttpStatusCode.OK, "Hello, World!"),
            Answer(HttpStatusCode.BadRequest, "{\"error\":{\"code\":\"signature_missing\",\"reason\":\"r\"}}"),
            Answer(HttpStatusCode.OK, "{\"shape\":\"Circle\"}"),
        });
        var transport = new Transport((_, _) => Task.FromResult(answers.Dequeue()));
        var (request, _) = NewRequest();
        var screen = new Screen();
        request.Attach(screen);
        var endpoints = Endpoints(transport);

        request.Start(endpoints, hello: false);
        await screen.NextResult();
        Assert.Equal("valid", request.InstallSignature);
        request.Start(endpoints, hello: true);
        await screen.NextResult();
        Assert.Equal("valid", request.InstallSignature);
        request.Start(endpoints, hello: false);
        await screen.NextResult();
        Assert.Equal("valid", request.InstallSignature);
        request.Start(endpoints, hello: false);
        await screen.NextResult();
        Assert.Null(request.InstallSignature);
    }

    [Fact]
    public async Task ARefusedCertificateOnTheApproovClientIsPinning()
    {
        var transport = new Transport((_, _) => throw new HttpRequestException(
            "The SSL connection could not be established, see inner exception.",
            new AuthenticationException("The remote certificate was rejected by the provided RemoteCertificateValidationCallback.")));
        var (request, log) = NewRequest();
        var screen = new Screen();
        request.Attach(screen);

        request.Start(Endpoints(transport, new Approov.ApproovHttpClient(transport)), hello: false);
        var outcome = await screen.NextResult();

        Assert.Equal("The connection failed Approov's pinning check", outcome.Title);
        Assert.Equal("Shapes GET /v3/shapes not-sent - -", Assert.Single(log));
    }

    [Fact]
    public async Task AnApproovErrorThrownBeforeSendingIsNotSent()
    {
        var transport = new Transport((_, _) => throw new Approov.RejectionException("token fetch: rejected", "ARC1"));
        var (request, _) = NewRequest();
        var screen = new Screen();
        request.Attach(screen);

        request.Start(Endpoints(transport), hello: false);
        var outcome = await screen.NextResult();

        Assert.Equal("Not sent", outcome.Pill);
        Assert.Equal("The device failed Approov's checks", outcome.Title);
    }
}
