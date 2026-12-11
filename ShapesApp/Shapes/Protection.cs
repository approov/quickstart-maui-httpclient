#nullable enable

namespace ShapesApp.Shapes;

/// <summary>
/// The protection meter: which checks the configured shapes endpoint makes. The level comes from the path
/// of the shapes URL, so the meter follows the tutorial's edit of the URL with no extra code.
/// </summary>
public sealed class Protection
{
    Protection(bool apiKey, bool approov, bool signature, string? sentence)
    {
        ApiKey = apiKey;
        Approov = approov;
        Signature = signature;
        Sentence = sentence;
    }

    public bool ApiKey { get; }
    public bool Approov { get; }
    public bool Signature { get; }

    /// <summary>The sentence under the meter, or null for a path that is not v1, v3 or v5.</summary>
    public string? Sentence { get; }

    /// <summary>False for other paths: the screen then hides the track and the sentence.</summary>
    public bool IsKnown => Sentence != null;

    /// <summary>The one label screen readers hear, for example "Protection: API key on, Approov on, Signature off".</summary>
    public string SpokenLabel(string path) => IsKnown
        ? $"Protection: API key {OnOff(ApiKey)}, Approov {OnOff(Approov)}, Signature {OnOff(Signature)}"
        : $"Protection: GET {path}";

    /// <summary>
    /// The level for <paramref name="path"/> (without a trailing slash). <paramref name="installSignature"/> is
    /// message_signature.install from the last shape response: v5 shows a signature only after the API said
    /// it checked a valid one.
    /// </summary>
    public static Protection Of(string path, string? installSignature) => path switch
    {
        "/v1/shapes" => new(true, false, false, "API key only. Anyone who copies the key can call the API."),
        "/v3/shapes" => new(true, true, false, "Only the genuine app on a safe device gets a shape."),
        "/v5/shapes" => installSignature switch
        {
            "valid" => new(true, true, true, "Each request is also signed by this app install."),
            "not_required" => new(true, true, false, "Message signing is off for this app, so its requests are not signed."),
            _ => new(true, true, false, "The API also checks request signatures when message signing is on."),
        },
        _ => new(false, false, false, null),
    };

    static string OnOff(bool on) => on ? "on" : "off";
}
