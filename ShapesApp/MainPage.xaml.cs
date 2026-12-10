using ShapesApp.Shapes;
/* COMMENT out the line to use Approov SDK */
using System.Net.Http;
/* UNCOMMENT the lines bellow to use Approov SDK */
//using Approov;
namespace ShapesApp;

public partial class MainPage : ContentPage, ShapesRequest.IReceiver
{
    /* The endpoint version being used: v1 unprotected and v3 for Approov API protection */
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
        /* UNCOMMENT the lines bellow to use Approov SDK */
        //ApproovService.Initialize("<enter-your-config-string-here>");
        //httpClient = ApproovService.CreateHttpClient();
        // Add substitution header: Uncomment if using SECRETS-PROTECTION
        //ApproovService.AddSubstitutionHeader("Api-Key", null);
        httpClient.DefaultRequestHeaders.Add("Api-Key", shapes_api_key);
        endpoints = new ShapesEndpoints(httpClient, helloURL, shapesURL, quickstartID);
    }

    // The request logic is in Shapes/ShapesRequest.cs. It sends X-Approov-Quickstart on every request.
    ShapesEndpoints endpoints;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ShapesRequest.Shared.Attach(this);
    }

    protected override void OnDisappearing()
    {
        ShapesRequest.Shared.Detach(this);
        base.OnDisappearing();
    }

    private void OnHelloButtonClicked(object sender, EventArgs e) => ShapesRequest.Shared.Start(endpoints, hello: true);

    private void OnShapeButtonClicked(object sender, EventArgs e) => ShapesRequest.Shared.Start(endpoints, hello: false);

    void ShapesRequest.IReceiver.Loading(bool hello) => textMessage.Text = "Calling " + Outcome.PathOf(hello ? helloURL : shapesURL) + "…";

    void ShapesRequest.IReceiver.Show(Outcome outcome, bool animate)
    {
        logoImage.Source = outcome.Graphic switch
        {
            Graphic.Hello => "hello.png",
            Graphic.Circle => "circle.png",
            Graphic.Square => "square.png",
            Graphic.Triangle => "triangle.png",
            Graphic.Rectangle => "rectangle.png",
            _ => "confused.png",
        };
        textMessage.Text = string.Join("\n", new[] { outcome.Pill + " " + outcome.Title, outcome.Body, outcome.Hint }
            .Where(line => !string.IsNullOrEmpty(line)));
    }
}
