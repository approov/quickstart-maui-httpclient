# APPROOV QUICKSTART: MAUI HTTPCLIENT

This quickstart is written specifically for mobile iOS and Android apps that are written in C# with .NET MAUI and use `HttpClient` for the API calls that you wish to protect with Approov. If this is not your situation then check if there is a more relevant quickstart guide available.

This page provides all the steps for integrating Approov into your app. Additionally, a step-by-step tutorial guide using our [Shapes App Example](SHAPES-EXAMPLE.md) is also available.

To follow this guide you should have received an onboarding email for a trial or paid Approov account.

Note that the minimum OS requirement for iOS is 15 and for Android the minimum SDK version is 23 (Android 6.0). You cannot use Approov in apps that need to support OS versions older than this.

This guide uses the Approov service layer [approov-service-net-httpclient](https://github.com/approov/approov-service-net-httpclient) 3.5.5 for .NET 9, tested with Approov SDK 3.7.0.

## ADDING THE APPROOV SERVICE LAYER

The service layer is not published on NuGet yet, so you add it to your solution from its source. Clone it next to your app's folder:

```
git clone --branch 3.5.5 https://github.com/approov/approov-service-net-httpclient.git
```

The service layer wraps the Approov SDK, which you get from your Approov account with the `approov` CLI. Run these commands in the `approov-service-net-httpclient` folder:

```
approov sdk -getLibrary libs/approov.aar
approov sdk -getLibrary iOS.Binding/libs/Approov.xcframework
```

Then reference the service layer from your app's `.csproj`, with the path to where you cloned it:

```xml
<ItemGroup>
  <ProjectReference Include="..\..\approov-service-net-httpclient\ApproovService.MAUI\ApproovService.MAUI.csproj" />
</ItemGroup>
```

The service layer targets `net9.0-android` and `net9.0-ios`, so your app must target these too. See the service layer's [README](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/README.md) for details of the SDK files.

## USING THE APPROOV SERVICE

Before using the `ApproovService` class, you need to initialize it with a configuration string. This will have been provided in your Approov onboarding email (it will be something like `#123456#K/XPlLtfcwnWkzv99Wj5VmAxo4CrU267J1KlQyoz8Qo=`). Then make your API calls with an `ApproovHttpClient` in place of `HttpClient`:

```C#
using Approov;
...
ApproovService.Initialize("<enter-your-config-string-here>");
ApproovHttpClient httpClient = new ApproovHttpClient();
```

`ApproovHttpClient` is an `HttpClient` that adds the Approov token, substitutes secrets, signs requests and pins the connections to your protected API domains. If you would like to use your own `HttpMessageHandler`, wrap it in an `ApproovMessageHandler`:

```C#
HttpClient httpClient = new HttpClient(new ApproovMessageHandler(handler));
```

Use the asynchronous `HttpClient` methods. The synchronous `Send` throws `NotSupportedException`.

Errors raise an `ApproovException`, which is a subclass of `Exception`, with a descriptive `Message` and a `ShouldRetry` value saying whether the operation may be attempted again. The `ApproovException` class is further subclassed by `InitializationFailureException` indicating an initialization error, `ConfigurationFailureException` in the case of the Approov SDK being incorrectly configured, `PinningErrorException` if a pinning mismatch occurs, and `NetworkingErrorException` for a networking problem. A `PermanentException` indicates an unrecoverable error and a `RejectionException` indicates the current device failed Approov's checks; in this case, further information is provided in the `ARC` and `RejectionReasons` properties, as long as it has been [enabled](https://approov.io/docs/latest/approov-cli-tool-reference/#policy-command).

The service layer signs each request that carries an Approov token with the installation message signing key, by default. To turn signing off, call this after `Initialize`:

```C#
ApproovService.SetServiceMutator(ApproovServiceMutatorDefault.Shared);
```

Each successful `Initialize` resets the service layer's settings, so make any other `ApproovService` calls after it.

## ANDROID MANIFEST CHANGES
The following app permissions need to be available in the manifest to use Approov:

```xml
<uses-permission android:name="android.permission.ACCESS_NETWORK_STATE" />
<uses-permission android:name="android.permission.INTERNET" />
```

The Approov SDK declares its own app label. To keep yours, add `tools:replace="android:label"` to the `<application>` element (with `xmlns:tools="http://schemas.android.com/tools"` on `<manifest>`), as the Shapes app does in `ShapesApp/Platforms/Android/AndroidManifest.xml`.

Please [read this](https://approov.io/docs/latest/approov-usage-documentation/#targetting-android-11-and-above) section of the reference documentation if targetting Android 11 (API level 30) or above.

## IOS ENTITLEMENT

The Approov SDK keeps its installation key in the keychain. On the iOS simulator this needs a keychain group entitlement, or requests go out without a message signature. The Shapes app has one in `ShapesApp/Platforms/iOS/Entitlements.plist`, set with `CodesignEntitlements` in `ShapesApp.csproj`.

## CHECKING IT WORKS

Initially you won't have set which API domains to protect, so the service layer will not add anything. It will have called Approov though and made contact with the Approov cloud service. You will see logging from Approov saying `UNKNOWN_URL`.

Your Approov onboarding email should contain a link allowing you to access [Live Metrics Graphs](https://approov.io/docs/latest/approov-usage-documentation/#metrics-graphs). After you've run your app with Approov integration you should be able to see the results in the live metrics within a minute or so. At this stage you could even release your app to get details of your app population and the attributes of the devices they are running upon.

## NEXT STEPS
To actually protect your APIs and/or secrets there are some further steps. Approov provides two different options for protection:

* [API PROTECTION](API-PROTECTION.md): You should use this if you control the backend API(s) being protected and are able to modify them to ensure that a valid Approov token is being passed by the app. An [Approov Token](https://approov.io/docs/latest/approov-usage-documentation/#approov-tokens) is short lived cryptographically signed JWT proving the authenticity of the call.

* [SECRETS PROTECTION](SECRETS-PROTECTION.md): This allows app secrets, including API keys for 3rd party services, to be protected so that they no longer need to be included in the released app code. These secrets are only made available to valid apps at runtime.

Note that it is possible to use both approaches side-by-side in the same app.

See [REFERENCE](REFERENCE.md) for a complete list of all of the `ApproovService` methods.
