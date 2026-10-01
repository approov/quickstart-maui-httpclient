# Usage

This document covers common patterns for integrating `Approov.Service.Maui` into a .NET MAUI app using `HttpClient`. For the full API reference see the [service layer USAGE.md](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/USAGE.md).

## Setting Up in MauiProgram.cs

Initialize `ApproovService` once at application startup in `MauiProgram.cs`, before any HTTP client is created:

```csharp
using Approov;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        ApproovService.Initialize("<enter-your-config-string-here>");

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Register ApproovHttpClient for dependency injection
        builder.Services.AddSingleton<ApproovHttpClient>();

        // Or as a named client via IHttpClientFactory:
        builder.Services.AddHttpClient("approov", client =>
        {
            client.BaseAddress = new Uri("https://your-api.example.com");
        }).ConfigurePrimaryHttpMessageHandler(() => new ApproovMessageHandler());

        return builder.Build();
    }
}
```

Inject the client into pages or view models via constructor injection:

```csharp
public class MyViewModel
{
    private readonly ApproovHttpClient _client;

    public MyViewModel(ApproovHttpClient client)
    {
        _client = client;
    }
}
```

## Using ApproovHttpClient Directly

For simpler apps or one-off requests, instantiate `ApproovHttpClient` directly after calling `Initialize`:

```csharp
ApproovService.Initialize("<enter-your-config-string-here>");
var client = new ApproovHttpClient();
var response = await client.GetAsync("https://shapes.approov.io/v3/shapes");
```

`ApproovHttpClient` is a subclass of `HttpClient` and can be used anywhere `HttpClient` is expected.

## Bypass Mode for Development

Initialize with an empty config string to use the service layer without Approov protection. Useful during development or when Approov is remotely activated:

```csharp
#if DEBUG
    ApproovService.Initialize(""); // bypass mode: standard HttpClient behavior
#else
    ApproovService.Initialize("<enter-your-config-string-here>");
#endif
```

Use `IsApproovEnabled()` to gate Approov-specific behavior at runtime:

```csharp
if (ApproovService.IsApproovEnabled())
{
    // Approov protection is active
}
else
{
    // Bypass mode or not yet initialized
}
```

## Testing on an Unregistered Device

During development you may need valid Approov tokens on a device or emulator whose app build is not registered via an app signing certificate (for example an emulator, or a debug build). Create a development key with the Approov CLI:

```
approov devkey -create my-dev-key
```

Then supply it after `Initialize` (and before making requests). The device will then attest successfully for that key:

```csharp
ApproovService.Initialize("<enter-your-config-string-here>");
ApproovService.SetDevKey("<your-dev-key>");
var client = new ApproovHttpClient();
```

Development keys are for testing only — never ship one in a release build. See [API-PROTECTION.md](API-PROTECTION.md) for more on registration and device attestation.

## Substitution Headers for API Keys

Register a header for secret substitution after initialization. The header value in each request will be replaced at runtime with the Approov-managed secret:

```csharp
ApproovService.Initialize("<enter-your-config-string-here>");
ApproovService.AddSubstitutionHeader("Api-Key", null);

var client = new ApproovHttpClient();
var request = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/data");
request.Headers.Add("Api-Key", "shapes_api_key_placeholder"); // replaced at runtime
var response = await client.SendAsync(request);
```

See [SECRETS-PROTECTION.md](SECRETS-PROTECTION.md) for full setup instructions including how to register the secret value with the Approov CLI.

## Handling ApproovException

Wrap requests that use `ApproovHttpClient` to handle Approov-specific failures:

```csharp
try
{
    var response = await client.GetAsync("https://shapes.approov.io/v3/shapes");
    if (response.IsSuccessStatusCode)
    {
        // handle success
    }
}
catch (NetworkingErrorException)
{
    // Transient network failure — prompt the user to retry
    DisplayAlert("Network Error", "Please check your connection and try again.", "Retry");
}
catch (RejectionException e)
{
    // Device rejected by Approov — do not retry automatically
    // e.ARC and e.RejectionReasons contain diagnostic information
    DisplayAlert("Access Denied", "This device has been rejected.", "OK");
}
catch (PinningErrorException)
{
    // TLS pinning failure — possible MITM attack
    DisplayAlert("Security Error", "A certificate pinning failure was detected.", "OK");
}
catch (ApproovException e)
{
    // Other Approov error
    DisplayAlert("Error", e.Message, "OK");
}
```

## Enabling Debug Logging

Enable verbose logging during development to inspect Approov token fetch results:

```csharp
ApproovService.SetLoggingLevel(ApproovLogLevel.Debug);
```

Levels: `Off`, `Error`, `Warning`, `Info` (default), `Debug`. Set to `Info` or `Off` in production builds.
