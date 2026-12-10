#nullable enable

namespace ShapesApp.Shapes;

/// <summary>Where the app sends its two requests. MainPage builds it from the tutorial lines.</summary>
public sealed record ShapesEndpoints(HttpClient Client, string HelloUrl, string ShapesUrl, string QuickstartId);

/// <summary>
/// The one request in flight and the last result. It lives outside the page, so a page that is created
/// again (for example when Android recreates the activity) gets the request that is still running, or its
/// result, instead of losing it or starting a second one.
/// </summary>
public sealed class ShapesRequest
{
    /// <summary>The screen that shows the request. Calls arrive on the thread that <c>post</c> runs on.</summary>
    public interface IReceiver
    {
        void Loading(bool hello);
        void Show(Outcome outcome, bool animate);
    }

    /// <summary>The app's request. MauiProgram sets <see cref="Post"/> to the main thread.</summary>
    public static ShapesRequest Shared { get; } = new(action => action(), Console.WriteLine);

    readonly Func<TimeSpan, Task> delay;
    readonly TimeSpan timeout;
    IReceiver? receiver;

    public ShapesRequest(Action<Action> post, Action<string> log, TimeSpan? timeout = null,
        Func<TimeSpan, Task>? delay = null)
    {
        Post = post;
        Log = log;
        this.timeout = timeout ?? Outcome.RequestTimeout;
        this.delay = delay ?? (t => Task.Delay(t));
    }

    /// <summary>Runs an action on the main thread.</summary>
    public Action<Action> Post { get; set; }

    /// <summary>Writes the log line.</summary>
    public Action<string> Log { get; set; }

    /// <summary>True while hello is in flight, false while a shape is, null when idle.</summary>
    public bool? Pending { get; private set; }

    /// <summary>The last result, kept for a page that attaches later.</summary>
    public Outcome? Last { get; private set; }

    /// <summary>message_signature.install from the last 2xx shape response. Hello and rejections keep it.</summary>
    public string? InstallSignature { get; private set; }

    /// <summary>Connects the screen. It gets the request in flight, or else the last result without animation.</summary>
    public void Attach(IReceiver screen)
    {
        receiver = screen;
        if (Pending is bool hello) screen.Loading(hello);
        else if (Last != null) screen.Show(Last, false);
    }

    public void Detach(IReceiver screen)
    {
        if (ReferenceEquals(receiver, screen)) receiver = null;
    }

    /// <summary>
    /// Starts hello or get shape, unless a request is already in flight. Call it on the main thread.
    /// Returns false when the tap is ignored.
    /// </summary>
    public bool Start(ShapesEndpoints endpoints, bool hello)
    {
        if (Pending != null) return false;
        Pending = hello;
        receiver?.Loading(hello);
        _ = Run(endpoints, hello);
        return true;
    }

    async Task Run(ShapesEndpoints endpoints, bool hello)
    {
        var url = hello ? endpoints.HelloUrl : endpoints.ShapesUrl;
        using var cancel = new CancellationTokenSource();
        // The Approov service layer fetches its token synchronously inside SendAsync, so the request runs on a
        // worker thread and the deadline covers the token fetch as well as the connection and the body.
        var work = Task.Run(() => Send(endpoints, url, hello, cancel.Token));
        var finished = await Task.WhenAny(work, delay(timeout)).ConfigureAwait(false);
        Outcome outcome;
        if (finished == work)
        {
            outcome = await work.ConfigureAwait(false);
        }
        else
        {
            cancel.Cancel();
            outcome = Outcome.TimedOut();
        }
        Post(() => Finish(outcome, Outcome.PathOf(url)));
    }

    static async Task<Outcome> Send(ShapesEndpoints endpoints, string url, bool hello, CancellationToken token)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("X-Approov-Quickstart", endpoints.QuickstartId);
            using var response = await endpoints.Client.SendAsync(request, token).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            var requestId = response.Headers.TryGetValues("X-Request-ID", out var values)
                ? values.FirstOrDefault()
                : null;
            return Outcome.FromResponse(hello, (int)response.StatusCode, body, requestId);
        }
        catch (Exception error)
        {
            return Outcome.FromFailure(error, endpoints.Client.GetType().Name.StartsWith("Approov", StringComparison.Ordinal));
        }
    }

    void Finish(Outcome outcome, string path)
    {
        Pending = null;
        Last = outcome;
        if (outcome.IsShape) InstallSignature = outcome.InstallSignature;
        Log(outcome.LogLine(path));
        receiver?.Show(outcome, true);
    }
}
