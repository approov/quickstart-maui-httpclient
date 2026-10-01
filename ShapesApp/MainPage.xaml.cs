using Newtonsoft.Json;

// ════════════════════════════════════════════════════════════════════════════
//  Approov Shapes example
//
//  This one file drives the whole quickstart. You progress through three stages,
//  each just a small edit here (full walkthrough in SHAPES-EXAMPLE.md):
//
//    Stage 1 · v1  — No Approov.        Plain HttpClient + a hard-coded API key.
//    Stage 2 · v3  — API protection.    ApproovHttpClient adds a verified Approov token.
//    Stage 3 · v5  — + message signing. Adds an RFC 9421 HTTP message signature.
//
//  Each stage is marked "STAGE n" below. To move up a stage, change
//  ENDPOINT_VERSION and comment/uncomment the STAGE lines as indicated.
// ════════════════════════════════════════════════════════════════════════════

// STAGE 2+ : uncomment to use the Approov service layer.
//using Approov;
// STAGE 3  : uncomment as well to use HTTP message signing.
//using Approov.Util.Sig;

namespace ShapesApp;

public partial class MainPage : ContentPage
{
    // ── Configuration ────────────────────────────────────────────────────────

    // Endpoint version:  "v1" unprotected · "v3" Approov token · "v5" token + signing
    const string ENDPOINT_VERSION = "v1";

    // STAGE 2+ : your Approov config string from the onboarding email
    //            (looks like "#123456#K/XPlLtfcwnWkzv99Wj5VmAxo4CrU267J1KlQyoz8Qo=").
    const string APPROOV_CONFIG = "<enter-your-config-string-here>";

    // The Shapes API key. For SECRETS-PROTECTION, replace with
    // "shapes_api_key_placeholder" and follow SECRETS-PROTECTION.md.
    const string SHAPES_API_KEY = "yXClypapWNHIifHUWmBIyPFAm";

    static readonly string ShapesUrl = $"https://shapes.approov.io/{ENDPOINT_VERSION}/shapes/";
    static readonly string HelloUrl = $"https://shapes.approov.io/{ENDPOINT_VERSION}/hello/";

    // STAGE 1 : plain HttpClient.  STAGE 2+ : switch the type to ApproovHttpClient
    //           (comment the first line, uncomment the second).
    private static HttpClient httpClient;
    //private static ApproovHttpClient httpClient;

    public MainPage()
    {
        InitializeComponent();

        // ── STAGE 1 · v1 — no Approov ────────────────────────────────────────
        // Runs against the unprotected endpoint using the hard-coded API key.
        httpClient = new HttpClient();

        // ── STAGE 2 · v3 — Approov API protection ────────────────────────────
        //   1. set ENDPOINT_VERSION = "v3"
        //   2. comment out the STAGE 1 `new HttpClient()` line above
        //   3. uncomment `using Approov;` and switch the field type above
        //   4. set APPROOV_CONFIG and uncomment the three lines below
        //ApproovService.Initialize(APPROOV_CONFIG);
        //ApproovService.SetServiceMutator(ApproovServiceMutatorDefault.Shared);
        //httpClient = new ApproovHttpClient();

        // The service layer signs by default. The base mutator above explicitly
        // disables signing for this token-only stage; STAGE 3 replaces it below.

        // ── STAGE 3 · v5 — add HTTP message signing ──────────────────────────
        // In addition to STAGE 2:
        //   1. set ENDPOINT_VERSION = "v5"
        //   2. uncomment `using Approov.Util.Sig;`
        //   3. uncomment the registration below to enable installation signing
        //ApproovService.SetServiceMutator(
        //    new ApproovDefaultMessageSigning().SetDefaultFactory(
        //        ApproovDefaultMessageSigning.GenerateDefaultSignatureParametersFactory()));

        // Negative control: keep v5 and the STAGE 2 base mutator, but comment out
        // all three STAGE 3 registration lines above. The request must be rejected.

        // Tip (STAGE 2+): enable verbose Approov logging while testing:
        //ApproovService.SetLoggingLevel(ApproovLogLevel.Debug);

        // The Shapes API key travels on every request (checked by v1 and v5).
        httpClient.DefaultRequestHeaders.Add("Api-Key", SHAPES_API_KEY);
    }

    // "Hello" button — calls the unprotected /hello endpoint to check connectivity.
    private async void OnHelloButtonClicked(object sender, EventArgs e)
    {
        try
        {
            var response = await httpClient.GetAsync(HelloUrl).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                var values = await ReadJson(response);
                if (values != null && values.TryGetValue("text", out var text) && !string.IsNullOrWhiteSpace(text))
                    UpdateUI("hello.png", text);
                else
                    UpdateUI("confused.png", "Error getting Hello: unexpected response");
            }
            else
            {
                UpdateUI("confused.png", "Error getting Hello from Shapes server");
            }
        }
        catch (Exception)
        {
            UpdateUI("confused.png", "Exception getting Hello from Shapes server");
        }
    }

    // "Shape" button — calls the /shapes endpoint that is protected by Approov
    // (from Stage 2 onward). A shape + "OK" means the request was accepted.
    private async void OnShapeButtonClicked(object sender, EventArgs e)
    {
        try
        {
            var response = await httpClient.GetAsync(ShapesUrl).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                var values = await ReadJson(response);
                if (values != null && values.TryGetValue("shape", out var shape) && !string.IsNullOrWhiteSpace(shape))
                    UpdateUI(shape.ToLowerInvariant() + ".png", response.StatusCode.ToString());
                else
                    UpdateUI("confused.png", "Error getting Shape: unexpected response");
            }
            else
            {
                UpdateUI("confused.png", "Error getting Shape: " + response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            UpdateUI("confused.png", "Exception getting Shape: " + ex.Message);
        }
    }

    // Parse a Shapes JSON response ({"text":...} or {"shape":...}) into a dictionary.
    private static async Task<Dictionary<string, string>> ReadJson(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return JsonConvert.DeserializeObject<Dictionary<string, string>>(body);
    }

    // Update the shape image and status label on the UI thread.
    private void UpdateUI(string imageSource, string message)
    {
        Dispatcher.Dispatch(() =>
        {
            logoImage.Source = imageSource;
            textMessage.Text = message;
        });
    }
}
