using ShapesApp.Shapes;
// *** STEP 6: UNCOMMENT THE LINE BELOW TO SEND REQUESTS THROUGH APPROOV ***
//using Approov;

namespace ShapesApp;

public partial class MainPage : ContentPage
{
    // The endpoint version: v1 checks the API key, v3 also the Approov token, v5 also the message signature.
    // STEP 7: change v1 to v3. STEP 8: change v3 to v5. STEP 9: change back to v1.
    static string endpointVersion = "v1";
    // The Shapes URL
    string shapesURL = "https://shapes.approov.io/" + endpointVersion + "/shapes/";
    // The Hello URL
    string helloURL = "https://shapes.approov.io/hello";
    // Sent on every request so the Shapes API can count each quickstart
    const string quickstartID = "quickstart-maui-httpclient";
    // STEP 9: replace the API key with shapes_api_key_placeholder
    string shapes_api_key = "yXClypapWNHIifHUWmBIyPFAm";
    private static HttpClient httpClient;

    public MainPage()
    {
        InitializeComponent();
        // *** STEP 6: COMMENT OUT THE LINE BELOW ***
        httpClient = new HttpClient();

        // *** STEP 6: UNCOMMENT THE LINE BELOW TO SEND REQUESTS THROUGH APPROOV ***
        //httpClient = new ApproovHttpClient();

        httpClient.DefaultRequestHeaders.Add("Api-Key", shapes_api_key);
        // The screen and the request code are in the Shapes folder
        shapesView.Endpoints = new ShapesEndpoints(httpClient, helloURL, shapesURL, quickstartID);
    }
}
