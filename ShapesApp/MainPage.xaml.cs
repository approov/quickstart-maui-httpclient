using ShapesApp.Shapes;
/* COMMENT out the line to use Approov SDK */
using System.Net.Http;
/* UNCOMMENT the line below to use Approov SDK */
//using Approov;
namespace ShapesApp;

public partial class MainPage : ContentPage
{
    /* The endpoint version being used: v1 unprotected, v3 for Approov API protection and v5 for Approov API protection with message signing */
    static string endpointVersion = "v1";
    /* The Shapes URL */
    string shapesURL = "https://shapes.approov.io/" + endpointVersion + "/shapes/";
    /* The Hello URL */
    string helloURL = "https://shapes.approov.io/hello";
    /* Sent on every request so the Shapes API can count each quickstart */
    const string quickstartID = "quickstart-maui-httpclient";
    /* The secret key: REPLACE with shapes_api_key_placeholder if using SECRETS-PROTECTION */
    string shapes_api_key = "yXClypapWNHIifHUWmBIyPFAm";
    /* COMMENT this line if using Approov */
    private static HttpClient httpClient;
    /* UNCOMMENT this line if using Approov */
    //private static ApproovHttpClient httpClient;

    public MainPage()
    {
        InitializeComponent();
        /* COMMENT out the line to use Approov SDK */
        httpClient = new HttpClient();
        /* UNCOMMENT the lines below to use Approov SDK */
        //ApproovService.Initialize("<enter-your-config-string-here>");
        //httpClient = new ApproovHttpClient();
        // The service layer signs each request by default (checked by v5). UNCOMMENT to turn message signing off
        //ApproovService.SetServiceMutator(ApproovServiceMutatorDefault.Shared);
        // Add substitution header: Uncomment if using SECRETS-PROTECTION
        //ApproovService.AddSubstitutionHeader("Api-Key", null);
        httpClient.DefaultRequestHeaders.Add("Api-Key", shapes_api_key);
        // The screen and the request code are in the Shapes folder
        shapesView.Endpoints = new ShapesEndpoints(httpClient, helloURL, shapesURL, quickstartID);
    }
}
