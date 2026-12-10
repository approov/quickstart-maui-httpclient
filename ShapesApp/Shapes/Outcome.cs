#nullable enable

using System.Text.Json;

namespace ShapesApp.Shapes;

/// <summary>The colour of the status pill: 2xx, 4xx and 5xx, or no response.</summary>
public enum Tone { Ok, Error, Network }

/// <summary>The graphic on the stage.</summary>
public enum Graphic { Idle, Hello, Circle, Square, Triangle, Rectangle, Rejected, Offline }

/// <summary>
/// What the app shows after one request: the stage graphic and the result card. This file has no
/// MAUI types, so the unit tests in ShapesApp.Tests compile it as it is.
/// </summary>
public sealed class Outcome
{
    /// <summary>Each request gives up after this long and shows "No response".</summary>
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);

    const string HintNoError =
        "Check that the URL is https://shapes.approov.io and nothing between the app and the API blocks the request.";
    const string HintServer = "Try again. If it keeps failing, send the request ID to Approov support.";
    const string HintNoResponse =
        "Check that the device is online and the URL is https://shapes.approov.io. A proxy can also cause this.";
    const string HintApproovNetwork = "Check that the device is online, then try again.";
    const string HintPinning =
        "A proxy such as Charles or mitmproxy is intercepting the traffic, or the API's certificate changed. " +
        "Turn the proxy off and try again.";
    const string HintSetup =
        "Check the Approov setup steps in this quickstart's README: the config string, and that the SDK starts " +
        "before the first request.";

    public Graphic Graphic { get; init; }
    public string Pill { get; init; } = "";
    public Tone Tone { get; init; }
    public string Title { get; init; } = "";
    public string? Code { get; init; }
    public string? Body { get; init; }
    public string? Hint { get; init; }
    public string? RequestId { get; init; }

    /// <summary>The HTTP status, or "no-response" or "not-sent", for the log line.</summary>
    public string LogStatus { get; init; } = "";

    /// <summary>True for a 2xx answer from the shapes endpoint.</summary>
    public bool IsShape { get; init; }

    /// <summary>message_signature.install from a shape response, if it had one.</summary>
    public string? InstallSignature { get; init; }

    /// <summary>
    /// The line developers paste into support tickets, for example
    /// "Shapes GET /v3/shapes 400 token_missing 6e91b433-a320-444d-99fb-31a61410ed39".
    /// </summary>
    public string LogLine(string path) => $"Shapes GET {path} {LogStatus} {Code ?? "-"} {RequestId ?? "-"}";

    /// <summary>
    /// Turns a response from the Shapes API into an outcome. The body is read whatever the status:
    /// shape, status and message_signature on success, and the error object on a rejection.
    /// </summary>
    public static Outcome FromResponse(bool hello, int status, string? body, string? requestIdHeader)
    {
        var json = ParseObject(body);
        var error = ObjectOf(json, "error");
        var requestId = StringOf(error, "request_id")
            ?? (string.IsNullOrWhiteSpace(requestIdHeader) ? null : requestIdHeader.Trim());
        var pill = status.ToString();

        if (status >= 200 && status < 300)
        {
            if (hello)
            {
                return new Outcome
                {
                    Graphic = Graphic.Hello, Pill = pill, Tone = Tone.Ok, Title = "Connected",
                    Body = "The app reached shapes.approov.io.", RequestId = requestId, LogStatus = pill,
                };
            }
            var shape = StringOf(json, "shape");
            var install = StringOf(ObjectOf(json, "message_signature"), "install");
            Graphic? graphic = shape?.ToLowerInvariant() switch
            {
                "circle" => Graphic.Circle,
                "square" => Graphic.Square,
                "triangle" => Graphic.Triangle,
                "rectangle" => Graphic.Rectangle,
                _ => null,
            };
            if (graphic != null)
            {
                return new Outcome
                {
                    Graphic = graphic.Value, Pill = pill, Tone = Tone.Ok, Title = shape!,
                    Body = StringOf(json, "status"), RequestId = requestId, LogStatus = pill,
                    IsShape = true, InstallSignature = install,
                };
            }
            return new Outcome
            {
                Graphic = Graphic.Idle, Pill = pill, Tone = Tone.Ok, Title = shape ?? "Unknown shape",
                Body = shape != null ? "Unknown shape" : null, RequestId = requestId, LogStatus = pill,
                IsShape = true, InstallSignature = install,
            };
        }

        if (status >= 500)
        {
            return new Outcome
            {
                Graphic = Graphic.Rejected, Pill = pill, Tone = Tone.Error, Title = "The server failed",
                Code = StringOf(error, "code"), Hint = HintServer, RequestId = requestId, LogStatus = pill,
            };
        }

        if (error != null)
        {
            var reason = StringOf(error, "reason");
            return new Outcome
            {
                Graphic = Graphic.Rejected, Pill = pill, Tone = Tone.Error,
                Title = reason != null ? char.ToUpperInvariant(reason[0]) + reason[1..] : "Request rejected",
                Code = StringOf(error, "code"), Hint = StringOf(error, "hint"), RequestId = requestId,
                LogStatus = pill,
            };
        }
        return new Outcome
        {
            Graphic = Graphic.Rejected, Pill = pill, Tone = Tone.Error,
            Title = StringOf(json, "status") ?? "Request rejected", Hint = HintNoError, RequestId = requestId,
            LogStatus = pill,
        };
    }

    /// <summary>The request gave no answer within <see cref="RequestTimeout"/>.</summary>
    public static Outcome TimedOut() =>
        NoResponse($"The request timed out after {(int)RequestTimeout.TotalSeconds} seconds.");

    /// <summary>
    /// Turns a request that got no response into an outcome.
    ///
    /// The Approov exceptions are recognised by their class names in the Approov namespace, so this file
    /// builds before the Approov service layer is added to the app. <paramref name="approovClient"/> says
    /// whether the request went through an ApproovHttpClient: only then is a refused server certificate
    /// Approov's pinning check, and not a plain TLS error.
    /// </summary>
    public static Outcome FromFailure(Exception error, bool approovClient = false)
    {
        if (error is TimeoutException) return TimedOut();

        for (Exception? e = error; e != null; e = e.InnerException)
        {
            switch (ApproovKind(e))
            {
                case "RejectionException":
                {
                    var arc = PropertyOf(e, "ARC");
                    var reasons = PropertyOf(e, "RejectionReasons");
                    var hint = $"ARC: {arc ?? "-"}. ";
                    if (reasons != null) hint += $"Rejection reasons: {reasons}. ";
                    hint += "Send the ARC to Approov support to find out why.";
                    return NotSent(Graphic.Rejected, Tone.Error, "The device failed Approov's checks",
                        e.Message, hint);
                }
                case "NetworkingErrorException":
                    return NotSent(Graphic.Offline, Tone.Network, "Approov couldn't reach its service",
                        e.Message, HintApproovNetwork);
                case "PinningErrorException":
                    return NotSent(Graphic.Rejected, Tone.Error, "The connection failed Approov's pinning check",
                        e.Message, HintPinning);
                case "ApproovException":
                    return NotSent(Graphic.Rejected, Tone.Error, "Approov isn't set up correctly",
                        e.Message, HintSetup);
            }
        }
        if (approovClient && IsCertificateFailure(error))
        {
            return NotSent(Graphic.Rejected, Tone.Error, "The connection failed Approov's pinning check",
                MessageOf(error), HintPinning);
        }
        return NoResponse(MessageOf(error));
    }

    /// <summary>The path of a URL without a trailing slash, for example "/v3/shapes".</summary>
    public static string PathOf(string url)
    {
        var path = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath : "";
        path = path.TrimEnd('/');
        return path.Length == 0 ? "/" : path;
    }

    static Outcome NotSent(Graphic graphic, Tone tone, string title, string body, string hint) => new()
    {
        Graphic = graphic, Pill = "Not sent", Tone = tone, Title = title, Body = body, Hint = hint,
        LogStatus = "not-sent",
    };

    static Outcome NoResponse(string body) => new()
    {
        Graphic = Graphic.Offline, Pill = "No response", Tone = Tone.Network, Title = "Couldn't reach the server",
        Body = body, Hint = HintNoResponse, LogStatus = "no-response",
    };

    /// <summary>The Approov service layer exception class this is, or null.</summary>
    static string? ApproovKind(Exception e)
    {
        for (var type = e.GetType(); type != null && type != typeof(Exception); type = type.BaseType)
        {
            if (type.Namespace != "Approov") continue;
            switch (type.Name)
            {
                case "RejectionException":
                case "NetworkingErrorException":
                case "PinningErrorException":
                case "ApproovException":
                    return type.Name;
            }
        }
        return null;
    }

    /// <summary>
    /// True when the TLS handshake failed because the server certificate was refused. On Android this is an
    /// AuthenticationException, or a javax.net.ssl or java.security.cert exception under the handler's
    /// "Connection failure"; on iOS an NSURLError for the server certificate
    /// (-1200 to -1206) or the cancelled task (-999) that the service layer's trust check leaves behind.
    /// </summary>
    static bool IsCertificateFailure(Exception error)
    {
        for (Exception? e = error; e != null; e = e.InnerException)
        {
            var name = e.GetType().FullName ?? "";
            if (name == "System.Security.Authentication.AuthenticationException") return true;
            if (name.StartsWith("Javax.Net.Ssl.", StringComparison.Ordinal)) return true;
            if (name.StartsWith("Java.Security.Cert.", StringComparison.Ordinal)) return true;
            if (name == "Foundation.NSErrorException" && e.GetType().GetProperty("Code")?.GetValue(e) is nint code
                && (code is <= -1200 and >= -1206 || code == -999))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The error message as the platform gives it: the innermost message in the chain that says something.
    /// Wrappers such as "Connection failure" or "see inner exception", and Java exceptions without a message,
    /// are passed over. An iOS NSError gives its localized description, not the whole error dump.
    /// </summary>
    static string MessageOf(Exception error)
    {
        string? found = null;
        for (Exception? e = error; e != null; e = e.InnerException)
        {
            var message = e.Message?.Trim();
#if IOS
            if (e is Foundation.NSErrorException nsError) message = nsError.Error.LocalizedDescription?.Trim();
#endif
            if (string.IsNullOrEmpty(message) || message.Contains("inner exception", StringComparison.OrdinalIgnoreCase)
                || message.StartsWith("Exception_WasThrown", StringComparison.Ordinal))
                continue;
            found = message;
        }
        return found ?? error.GetType().Name;
    }

    /// <summary>Reads a string property of an object this app cannot name, such as RejectionException.ARC.</summary>
    static string? PropertyOf(object target, string name)
    {
        var value = target.GetType().GetProperty(name)?.GetValue(target) as string;
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    // A body that is not a JSON object counts as having no error object
    static JsonElement? ParseObject(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object ? document.RootElement.Clone() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static JsonElement? ObjectOf(JsonElement? json, string name) =>
        json is { } obj && obj.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object
            ? value
            : null;

    static string? StringOf(JsonElement? json, string name) =>
        json is { } obj && obj.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            && value.GetString() is { Length: > 0 } text
            ? text
            : null;
}
