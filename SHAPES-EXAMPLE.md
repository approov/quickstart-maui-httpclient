# SHAPES EXAMPLE

This quickstart is written specifically for iOS and Android apps that use .NET MAUI and `HttpClient` to make the API calls that you wish to protect with Approov. It is a step-by-step example of integrating Approov into an app, using a simple `Shapes` app that shows a geometric shape from an API backend that can be protected with Approov.

## WHAT YOU WILL NEED
* Access to a trial or paid Approov account
* The `approov` command line tool [installed](https://approov.io/docs/latest/approov-installation/) with access to your account
* The .NET 9 SDK with the .NET MAUI workload, and an IDE for it: [Visual Studio](https://visualstudio.microsoft.com/vs) 2022 17.12 or later on Windows, or Visual Studio Code or Rider on a Mac
* A Mac with Xcode to build the iOS app (on Windows, use the `Pair to Mac` function of Visual Studio)
* The contents of the folder containing this README
* An iOS device or simulator with iOS 15 or later, or an Android device or emulator with Android 6.0 (API level 23) or later

## RUNNING THE SHAPES APP WITHOUT APPROOV

Open the `ShapesApp.sln` solution in the `ShapesApp` folder. The application targets both iOS and Android, from the same source code. Select the platform and the device or simulator in your IDE and run the app. From the command line, `dotnet build -t:Run -f net9.0-android` in the `ShapesApp` folder runs it on the connected Android device or emulator.

If you run the iOS app on a device, change the `ApplicationId` in `ShapesApp/ShapesApp.csproj` to a unique value (for example with your company name), since Apple rejects the default one.

The app has one screen. The protection meter at the top shows which checks the Shapes API makes for the endpoint the app calls, and the two buttons call the API:

<p>
    <img src="readme-images/app-idle.png" width="256" title="Shapes app on launch">
</p>

Tap `Say hello`. This checks the connection by calling `https://shapes.approov.io/hello`:

<p>
    <img src="readme-images/app-hello.png" width="256" title="Hello">
</p>

Now tap `Get shape`. The app calls `https://shapes.approov.io/v1/shapes` and shows the shape it gets back:

<p>
    <img src="readme-images/app-shape-v1.png" width="256" title="A shape from v1">
</p>

The status code is 200 because this endpoint is protected only with an API key, which is in the source code and can be extracted from the app easily. The meter shows this: only the API key segment is filled. Next, you will add Approov into the app so that it can generate valid Approov tokens and get shapes using an Approov token.

The app writes one line to the log for each result, for example `Shapes GET /v1/shapes 200 - 6e91b433-a320-444d-99fb-31a61410ed39`: the path, the status, the error code and the request ID. You see it in your IDE's output, in `adb logcat` on Android and in the device log on iOS. Send this line to Approov support if you need help.

The code you change in this guide is in `ShapesApp/MainPage.xaml.cs`. The screen and the request code are in the `ShapesApp/Shapes` folder; you do not need to change them.

## ADD THE APPROOV SERVICE LAYER

The Approov service layer for .NET MAUI, [approov-service-net-httpclient](https://github.com/approov/approov-service-net-httpclient), is not published on NuGet yet, so you add it to the solution from its source. Clone it next to the folder of this repository, at the release this guide was tested with:

```
git clone --branch 3.5.5 https://github.com/approov/approov-service-net-httpclient.git
```

The two folders must sit side by side:

```
approov-service-net-httpclient/
quickstart-maui-httpclient/
```

The service layer uses the Approov SDK, which you get from your Approov account. Run these commands in the `approov-service-net-httpclient` folder, so the SDK files land where the build expects them:

```
approov sdk -getLibrary libs/approov.aar
approov sdk -getLibrary iOS.Binding/libs/Approov.xcframework
```

The first command gets the Android SDK, the second the iOS SDK. This guide was tested with Approov SDK 3.7.0. See the service layer's [README](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/README.md) for more about the SDK files.

Then uncomment the `ProjectReference` in `ShapesApp/ShapesApp.csproj` (lines 37 to 42), so it becomes:

```xml
  <ItemGroup>
    <ProjectReference Include="..\..\approov-service-net-httpclient\ApproovService.MAUI\ApproovService.MAUI.csproj" />
  </ItemGroup>
```

## ENSURE THE SHAPES API IS PROTECTED

In order for Approov tokens to be generated for `https://shapes.approov.io/v3/shapes` it is necessary to inform Approov about it:

```
approov api -add shapes.approov.io
```

Tokens for this domain will be automatically signed with the specific secret for this domain, rather than the normal one for your account.

## MODIFY THE APP TO USE APPROOV

First, change the endpoint the app calls to the one that also checks for an Approov token. Change `endpointVersion` in `ShapesApp/MainPage.xaml.cs` (line 11) from `v1` to `v3`:

```C#
    static string endpointVersion = "v3";
```

If you run the app now and tap `Get shape`, the meter fills the Approov segment, and the API rejects the request because it has no Approov token. The card shows the reason and what to check:

<p>
    <img src="readme-images/app-token-missing.png" width="256" title="v3 without an Approov token">
</p>

To add Approov, change these lines in `ShapesApp/MainPage.xaml.cs`:

- Line 3: comment out `using System.Net.Http;`, and line 5: uncomment `using Approov;`.
- Line 21: comment out `private static HttpClient httpClient;`, and line 23: uncomment `private static ApproovHttpClient httpClient;`.
- Line 29: comment out `httpClient = new HttpClient();`, and lines 31 and 32: uncomment the `ApproovService.Initialize` and `new ApproovHttpClient()` lines.

The code then looks like this:

```C#
//using System.Net.Http;
/* UNCOMMENT the line below to use Approov SDK */
using Approov;
...
    /* COMMENT this line if using Approov */
    //private static HttpClient httpClient;
    /* UNCOMMENT this line if using Approov */
    private static ApproovHttpClient httpClient;

    public MainPage()
    {
        InitializeComponent();
        /* COMMENT out the line to use Approov SDK */
        //httpClient = new HttpClient();
        /* UNCOMMENT the lines below to use Approov SDK */
        ApproovService.Initialize("<enter-your-config-string-here>");
        httpClient = new ApproovHttpClient();
```

The Approov SDK needs a configuration string to identify the account associated with the app. It will have been provided in the Approov onboarding email (it will be something like `#123456#K/XPlLtfcwnWkzv99Wj5VmAxo4CrU267J1KlQyoz8Qo=`). Copy this string replacing the text `<enter-your-config-string-here>`.

`ApproovHttpClient` adds the `Approov-Token` header and applies pinning to the connections, to ensure that no Man-in-the-Middle can eavesdrop on any communication being made.

### ADD YOUR SIGNING CERTIFICATE TO APPROOV
You should add the signing certificate used to sign apps so that Approov can recognize your app as being official.

Codesigning must also be enabled, if you need assistance please check [Microsoft's codesigning support](https://learn.microsoft.com/en-us/dotnet/maui/ios/deployment/provision) or [Android deploy signing](https://learn.microsoft.com/en-us/dotnet/maui/android/deployment/).

### Android
.NET for Android signs debug builds with its own debug keystore. On a Mac it is in `~/Library/Application Support/Xamarin/Mono for Android/debug.keystore`, and on Windows in `%LOCALAPPDATA%\Xamarin\Mono for Android\debug.keystore`. Add it to Approov (the store password is `android`):

```
approov appsigncert -add ~/Library/Application\ Support/Xamarin/Mono\ for\ Android/debug.keystore -storePassword android -autoReg
```

See [Android App Signing Certificates](https://approov.io/docs/latest/approov-usage-documentation/#android-app-signing-certificates) if your keystore format is not recognized or if you have any issues adding the certificate. This also provides information about adding certificates for when releasing to the Play Store. Note also that you need to apply specific [Android Obfuscation](https://approov.io/docs/latest/approov-usage-documentation/#android-obfuscation) rules when creating an app release.

### iOS
These are available in your Apple development account portal. Go to the initial screen showing program resources:

![Apple Program Resources](readme-images/program-resources.png)

Click on `Certificates` and you will be presented with the full list of development and distribution certificates for the account. Click on the certificate being used to sign applications from your particular Xcode installation and you will be presented with the following dialog:

![Download Certificate](readme-images/download-cert.png)

Now click on the `Download` button and a file with a `.cer` extension is downloaded, e.g. `development.cer`. Add it to Approov with:

```
approov appsigncert -add development.cer -autoReg
```

If it is not possible to download the correct certificate from the portal then it is also possible to [add app signing certificates from the app](https://approov.io/docs/latest/approov-usage-documentation/#adding-apple-app-signing-certificates-from-app).

> **IMPORTANT:** Apps built to run on the iOS simulator are not code signed and thus auto-registration does not work for them. In this case you can consider [forcing a device ID to pass](https://approov.io/docs/latest/approov-usage-documentation/#forcing-a-device-id-to-pass) to get a valid attestation.

## RUNNING THE SHAPES APP WITH APPROOV

Run the app again. For a release build, select the `Release` configuration, then publish the app from your IDE (`Build` then `Publish` in Visual Studio) and install the `.ipa` or `.apk` on the device. You will need to remove the old app from the device first.

![Target Device](readme-images/target-device.png)

Tap `Get shape`. You should now see this (or another shape):

<p>
    <img src="readme-images/app-shape-v3.png" width="256" title="A shape from v3 with Approov">
</p>

This means that the app is getting a validly signed Approov token to present to the shapes endpoint. The meter shows both the API key and the Approov segments filled.

## WHAT IF I DON'T GET SHAPES

If you don't get a valid shape, the card says why: the status, the error code from the Shapes API, the reason and what to check. Remember this may be because the device you are using has some characteristics that cause rejection for the currently set [Security Policy](https://approov.io/docs/latest/approov-usage-documentation/#security-policies) on your account. Some things you can also try:

* Ensure that the version of the app you are running is signed with the correct certificate.
* Look at the log output from the device. Information about any Approov token fetched or an error is printed, as well as the app's `Shapes GET` line for each request. You can easily [check](https://approov.io/docs/latest/approov-usage-documentation/#loggable-tokens) the validity of a loggable token.
* Use `approov metrics` to see [Live Metrics](https://approov.io/docs/latest/approov-usage-documentation/#metrics-graphs) of the cause of failure.
* You can use a debugger or emulator/simulator and get valid Approov tokens on a specific device by ensuring you are [forcing a device ID to pass](https://approov.io/docs/latest/approov-usage-documentation/#forcing-a-device-id-to-pass). As a shortcut, you can use the `latest` as discussed so that the `device ID` doesn't need to be extracted from the logs or an Approov token.
* Also, you can use a debugger or Android emulator and get valid Approov tokens on any device if you [mark the signing certificate as being for development](https://approov.io/docs/latest/approov-usage-documentation/#development-app-signing-certificates).

## SHAPES APP WITH INSTALLATION MESSAGE SIGNING

This section shows how to add message signing as an additional layer of protection in addition to an Approov token.

The v5 endpoint checks the installation message signature only. If your app also sends an account message signature, the endpoint accepts it but does not check it. Account signatures use a secret that is private to your Approov account, and the Shapes server is shared by every account. A request that carries only an account signature is rejected.

1. Change `endpointVersion` in `ShapesApp/MainPage.xaml.cs` (line 11) to `v5`. The v5 endpoint performs a message signature check in addition to the Approov token check.

```C#
    static string endpointVersion = "v5";
```

2. There is no code to add: the service layer signs each request that carries an Approov token by default, with the installation message signing key. Line 34 of `MainPage.xaml.cs` turns signing off; leave it commented.

3. Configure Approov to add the public message signing key to the Approov token. This key is used by the v5 endpoint to perform its message signature check.

```
approov policy -setInstallPubKey on
```

4. Build and run the app again and tap `Get shape`. You should see a shape, and all three segments of the protection meter filled: API key, Approov and Signature.

<p>
    <img src="readme-images/app-shape-v5.png" width="256" title="A shape from v5 with a message signature">
</p>

This indicates that in addition to the app obtaining a validly signed Approov token, the message also has a valid signature. The v5 endpoint reports which signature it checked, and the meter fills the Signature segment only when the endpoint says the install signature was valid. If message signing is off for your account, you still get a shape, and the meter says that the requests are not signed. If you uncomment line 34, the request goes out without a signature and v5 rejects it with `signature_missing`.

On the iOS simulator the SDK keeps its installation key in the keychain, so the app has a keychain group entitlement (`ShapesApp/Platforms/iOS/Entitlements.plist`, set with `CodesignEntitlements` in `ShapesApp.csproj`). Without it the simulator refuses the key and requests go out unsigned. Add the same entitlement to your own app if you use message signing.

## SHAPES APP WITH SECRETS PROTECTION

This section provides an illustration of an alternative option for Approov protection if you are not able to modify the backend to add an Approov Token check.

Firstly, revert any previous change to `endpointVersion` (line 11), so the app uses `https://shapes.approov.io/v1/shapes/` that simply checks for an API key. The `shapes_api_key` (line 19) should also be changed to `shapes_api_key_placeholder`, removing the actual API key out of the code. Then uncomment the `AddSubstitutionHeader` line (line 36), keeping the other Approov lines from the steps above:

```C#
    static string endpointVersion = "v1";
    ...
    string shapes_api_key = "shapes_api_key_placeholder";
    ...
        ApproovService.AddSubstitutionHeader("Api-Key", null);
        httpClient.DefaultRequestHeaders.Add("Api-Key", shapes_api_key);
```

You must inform Approov that it should map `shapes_api_key_placeholder` to `yXClypapWNHIifHUWmBIyPFAm` (the actual API key) in requests as follows:

```
approov secstrings -addKey shapes_api_key_placeholder -predefinedValue yXClypapWNHIifHUWmBIyPFAm
```

> Note that this command requires an [admin role](https://approov.io/docs/latest/approov-usage-documentation/#account-access-roles).

Build and run and press the `Get shape` button. You should now see a shape from v1 again, as in the first section.

This means that the app is able to access the API key, even though it is no longer embedded in the app configuration, and provide it to the shapes request.
