# Approov Tutorial: .NET MAUI HttpClient

**This tutorial is for .NET MAUI apps on Android and iOS that use [HttpClient](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient) for their API calls.** It adds Approov to a sample app with the [Approov .NET MAUI HttpClient package](https://github.com/approov/approov-service-net-httpclient). Using another language or networking library? See the [other quickstarts](https://approov.io/resource/quickstarts/).

The sample app, Shapes, asks an API for a random shape. Right now, anyone who copies the app's API key gets a shape too. **After this tutorial, only your app does.**

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/how-it-works-dark.svg">
  <img alt="Now the Shapes app and anyone with a copied API key both get a shape. After this tutorial the app proves to the Approov cloud that it is genuine, gets a token and sends it with a signed request, so a copied key is rejected." src="readme-images/how-it-works-light.svg">
</picture>

## How the .NET MAUI HttpClient package works

You don't rewrite your networking code. `ApproovHttpClient` is an `HttpClient` with an Approov message handler. Send your requests through it, and the handler adds what Approov needs to each one. In this tutorial that is a one-line change, in step 6.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/package-dark.svg">
  <img alt="Your code builds requests as before and sends them through an ApproovHttpClient, which is an HttpClient. Its Approov message handler adds the Approov token, fills in secure strings, signs the request, and checks the connection goes to the real API. The handler uses the Approov SDK, which talks to the Approov cloud." src="readme-images/package-light.svg">
</picture>

To add Approov to your own app later, follow the [package README](https://github.com/approov/approov-service-net-httpclient).

## What you will do

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/journey-dark.svg">
  <img alt="What the API checks as you go: API key only at step 1, an Approov token from step 7, a signature from step 8, and at step 9 the API key is delivered at runtime as a secure string." src="readme-images/journey-light.svg">
</picture>

Nine steps, about 20 minutes. Each line of code you change is marked with a `STEP` comment and its number.

## Before you start

* An Approov account. Your **config string** is in your onboarding email.
* The [Approov CLI](https://docs.approov.io/getting-started/cli-installation/), signed in. Step 9 needs an admin role.
* The [.NET 9 SDK with the .NET MAUI workload](https://learn.microsoft.com/en-us/dotnet/maui/get-started/installation), set up for Android or iOS.
* For Android: an emulator or phone with Android 6.0 or later.
* For iOS: a Mac with Xcode, and an iPhone simulator or an iPhone with iOS 15 or later.
* This repo:

    ```sh
    git clone https://github.com/approov/quickstart-maui-httpclient.git
    ```

## Run it

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/step-1-dark.svg">
  <img alt="Step 1 of 9, run it. Changes: run the app." src="readme-images/step-1-light.svg">
</picture>

### Run the app

Start an emulator or simulator, or plug in a phone. Then build and run the app from the `ShapesApp` folder:

```sh
cd quickstart-maui-httpclient/ShapesApp
dotnet build -t:Run -f net9.0-android
```

For iOS, use `-f net9.0-ios`. You can also open `ShapesApp.sln` in Visual Studio or Rider and run it from there. Tap **Get shape**.

<img src="readme-images/shapes-good.png" width="240" alt="The Shapes app showing a rectangle, with only the API key segment of the protection meter filled">

The meter at the top shows what the API checks. Right now it checks only an API key, and the key is inside the app. **Anyone who copies the key gets a shape too.**

<details>
<summary>What else is on the screen</summary>

* **Say hello** checks that the app can reach `https://shapes.approov.io/hello`.
* When a request fails, the card under the shape says why and what to check.
* Each result is also logged, for example `Shapes GET /v3/shapes 400 token_missing <request ID>`: in logcat under the `DOTNET` tag on Android, and in the device log on iOS. Include that line if you contact Approov support.
* Each request sends `X-Approov-Quickstart: quickstart-maui-httpclient`, so the Shapes API can count how many people reach each step.
* You change only `ShapesApp/MauiProgram.cs` and `ShapesApp/MainPage.xaml.cs`, plus `ShapesApp/ShapesApp.csproj` in step 2. The screen and the request code are in `ShapesApp/Shapes/`.
</details>

<details>
<summary>If it does not build or run</summary>

* **Pick the simulator** with `-p:_DeviceName=:v2:udid=<UDID>`. `xcrun simctl list devices` shows the UDIDs.
* **Xcode is newer than the iOS workload.** The .NET 9 iOS workload asks for one Xcode version, for example Xcode 16.4. To build with a newer Xcode, add `-p:ValidateXcodeVersion=false`. If `-t:Run` then can't start the simulator, build without it, and install and start the app yourself:

    ```sh
    dotnet build -f net9.0-ios -p:ValidateXcodeVersion=false
    xcrun simctl install booted "$(find bin/Debug/net9.0-ios -name ShapesApp.app -type d | head -1)"
    xcrun simctl launch booted com.companyname.shapesapp
    ```

* **On an iPhone,** set `ApplicationId` in `ShapesApp/ShapesApp.csproj` to an ID of your own. Apple rejects the default one. Then run:

    ```sh
    dotnet build -t:Run -f net9.0-ios -p:RuntimeIdentifier=ios-arm64 -p:_DeviceName=<UDID>
    ```

    Without `RuntimeIdentifier`, the project builds a simulator app even with an iPhone plugged in. This needs an Apple development certificate and a provisioning profile for your ID. See Microsoft's [Launch the app on a device](https://learn.microsoft.com/en-us/dotnet/maui/ios/cli#launch-the-app-on-a-device).
</details>

## Set up Approov

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/part-setup-dark.svg">
  <img alt="You change ShapesApp.csproj, MauiProgram.cs and MainPage.xaml.cs, and run approov sdk -getLibrary, approov api -add and approov forcepass -getDevKey in the terminal, so the Approov cloud knows your API and your app." src="readme-images/part-setup-light.svg">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/step-2-dark.svg">
  <img alt="Step 2 of 9, set up Approov. Changes: terminal, ShapesApp.csproj." src="readme-images/step-2-light.svg">
</picture>

### Add the package

The package has no NuGet release yet, so you build it from its source, together with the app.

1. From the folder that holds `quickstart-maui-httpclient`, clone the package at version 3.5.5:

    ```sh
    git clone --branch 3.5.5 https://github.com/approov/approov-service-net-httpclient.git
    ```

    The two folders must sit side by side:

    ```
    approov-service-net-httpclient/
    quickstart-maui-httpclient/
    ```

2. Get the Approov SDK for Android and iOS from your account. Run this in the `approov-service-net-httpclient` folder, so the files land where the package looks for them:

    ```sh
    cd approov-service-net-httpclient
    approov sdk -getLibrary libs/approov.aar
    approov sdk -getLibrary iOS.Binding/libs/Approov.xcframework
    ```

3. In `ShapesApp/ShapesApp.csproj`, uncomment the `STEP 2` lines: delete the `<!--` before `<ItemGroup>` and the `-->` after `</ItemGroup>`. They then read:

    ```xml
      <ItemGroup>
        <ProjectReference Include="..\..\approov-service-net-httpclient\ApproovService.MAUI\ApproovService.MAUI.csproj" />
      </ItemGroup>
    ```

This tutorial was tested with the package 3.5.5 and the Approov SDK 3.7.0.

<details>
<summary>About the SDK files</summary>

The Approov SDK is not open source, so the package repo does not hold it. `approov sdk -getLibrary` gets the newest SDK your account can use. To get a set version, and to check which version you have, see the package's [libs/README.md](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/libs/README.md) and [iOS.Binding/libs/README.md](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/iOS.Binding/libs/README.md).
</details>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/step-3-dark.svg">
  <img alt="Step 3 of 9, set up Approov. Changes: terminal." src="readme-images/step-3-light.svg">
</picture>

### Tell Approov about the API

```sh
approov api -add shapes.approov.io
```

<details>
<summary>Why</summary>

The package adds an Approov token only to requests to domains you add here. Approov signs tokens for `shapes.approov.io` with a key the Shapes API knows, so the API can check them.
</details>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/step-4-dark.svg">
  <img alt="Step 4 of 9, set up Approov. Changes: MauiProgram.cs." src="readme-images/step-4-light.svg">
</picture>

### Start Approov when the app starts

In `ShapesApp/MauiProgram.cs`, uncomment the two `STEP 4` lines. Replace `<enter-your-config-string-here>` with your config string:

```csharp
using Approov;
...
        ApproovService.Initialize("<enter-your-config-string-here>");
```

The config string tells the Approov SDK which account your app belongs to, and holds that account's public key. It looks like `#123456#K/XPlLtfcwnWkzv99Wj5VmAxo4CrU267J1KlQyoz8Qo=`. It is not a secret. If you can't find it, run `approov sdk -getConfigString`.

<details>
<summary>In your own app</summary>

`CreateMauiApp` runs once, when the app starts, so Approov starts before the first request. `Initialize` resets the package's settings, so the lines you uncomment in steps 5 and 9 come after it.

If `Initialize` does not accept the config string, it throws, and here the app stops at launch. In your own app, catch the exception and start Approov in bypass mode, as the [package README](https://github.com/approov/approov-service-net-httpclient#initializing-approov-service) shows.
</details>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/step-5-dark.svg">
  <img alt="Step 5 of 9, set up Approov. Changes: terminal, MauiProgram.cs." src="readme-images/step-5-light.svg">
</picture>

### Let your debug build pass

1. Get your account's development key:

    ```sh
    approov forcepass -getDevKey
    ```

2. In `MauiProgram.cs`, uncomment the `STEP 5` line, under the `STEP 4` line. Replace `<enter-your-dev-key-here>` with the key:

    ```csharp
    #if DEBUG
            ApproovService.SetDevKey("<enter-your-dev-key-here>");
    #endif
    ```

**Never ship the dev key.** Any app that holds it passes Approov's checks. `#if DEBUG` keeps it out of release builds. Don't commit it to a public repo either.

<details>
<summary>Why, and other ways</summary>

Approov gives a valid token only to an app it recognizes, on a device that passes your security policy. A debug build on an emulator or simulator fails those checks. The [development key](https://docs.approov.io/operations/app-signing-certificates/development-and-testing/#using-a-development-key) makes a build that holds it pass, on Android and iOS, also under the debugger. The line comes after `Initialize`, because `SetDevKey` throws before Approov starts.

Other ways:

* On Android, register the .NET for Android debug certificate as a [development certificate](https://docs.approov.io/operations/app-signing-certificates/development-and-testing/). On Windows the keystore is `%LOCALAPPDATA%\Xamarin\Mono for Android\debug.keystore`.

    ```sh
    approov appsigncert -add ~/Library/Application\ Support/Xamarin/Mono\ for\ Android/debug.keystore -storePassword android -autoReg -dev
    ```

* Force one device to pass. Run the app once with Approov, then run `approov forcepass -addDevice latest`.
* On an iPhone, [register your Apple development certificate](https://docs.approov.io/getting-started/add-app-signing-certificates/).
</details>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/step-6-dark.svg">
  <img alt="Step 6 of 9, set up Approov. Changes: MainPage.xaml.cs." src="readme-images/step-6-light.svg">
</picture>

### Send requests through Approov

In `ShapesApp/MainPage.xaml.cs`, uncomment the `STEP 6` using. Then swap the two `STEP 6` client lines:

```csharp
        //httpClient = new HttpClient();
        httpClient = new ApproovHttpClient();
```

<details>
<summary>What this client does</summary>

For each request to a domain you added in step 3, it:

* fetches an Approov token and sends it in the `Approov-Token` header
* checks that the connection goes to the real API, using Approov's [Managed Trust Roots](https://docs.approov.io/security-configuration/dynamic-pinning/#managed-trust-roots), so a proxy can't read or change the request
* signs the request, which the API checks from step 8

**Say hello** uses the same client. `/hello` does not check the token.

If your app builds its own `HttpMessageHandler`, wrap it in an `ApproovMessageHandler` instead. See the [package README](https://github.com/approov/approov-service-net-httpclient#custom-http-message-handler).
</details>

## Prove it's your app

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/part-token-dark.svg">
  <img alt="The app proves to the Approov cloud that it is genuine and gets a token. Its request carries the API key, the Approov token and a signature, and the Shapes API checks all three." src="readme-images/part-token-light.svg">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/step-7-dark.svg">
  <img alt="Step 7 of 9, prove it's your app. Changes: MainPage.xaml.cs, run the app." src="readme-images/step-7-light.svg">
</picture>

### Check the Approov token

In `MainPage.xaml.cs`, change `v1` to `v3` in `endpointVersion`:

```csharp
    static string endpointVersion = "v3";
```

Stop the app. From the `ShapesApp` folder, run it again with `dotnet build -t:Run -f net9.0-android` (or `-f net9.0-ios`), and tap **Get shape**. You should see:

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/meter-v3-dark.svg">
  <img alt="Protection meter with API key and Approov on, Signature off" src="readme-images/meter-v3-light.svg">
</picture>

**A copied key is no longer enough.** The v3 endpoint also needs a valid Approov token, and only your app, on a device that passed Approov's checks, gets one. No shape? See [If you don't get a shape](#if-you-dont-get-a-shape).

<details>
<summary>Why not Hot Reload</summary>

The package has native code, so the app needs a full build after step 2. In steps 8 and 9, stop the app and run it again too. Hot Reload does not pick up these changes, because the app reads the URL, the API key and the Approov settings only once, when it starts.
</details>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/step-8-dark.svg">
  <img alt="Step 8 of 9, prove it's your app. Changes: terminal, MainPage.xaml.cs, run the app." src="readme-images/step-8-light.svg">
</picture>

### Sign each request

The package already signs each request that carries a token, so there is no code to uncomment.

1. Put each app install's public key in its token, so the API can check signatures:

    ```sh
    approov policy -setInstallPubKey on
    ```

2. In `MainPage.xaml.cs`, change `v3` to `v5` in `endpointVersion`.

Run the app again, with the command from step 7, and tap **Get shape**. You should see:

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/meter-v5-dark.svg">
  <img alt="Protection meter with API key, Approov and Signature all on" src="readme-images/meter-v5-light.svg">
</picture>

<details>
<summary>Why sign requests</summary>

A token proves the app is genuine, but someone who captures a token could attach it to a different request until it expires. A signature covers the request itself, and is made with a key that never leaves this app install: it is held in the Android Keystore or the iOS keychain. The package adds `Signature` and `Signature-Input` headers to each request that carries a token.

On the iOS simulator, the SDK needs a keychain group to keep that key, or requests go out unsigned. The Shapes app has one in `ShapesApp/Platforms/iOS/Entitlements.plist`. Add the same to your own app.

If message signing is off for your account, you still get a shape, and the meter says the requests are not signed. To turn signing off in the app, call `ApproovService.SetServiceMutator(ApproovServiceMutatorDefault.Shared)` after `Initialize`. More in [message signing](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/USAGE.md#http-message-signing).
</details>

## Runtime Secrets

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/part-secret-dark.svg">
  <img alt="Your code sends a placeholder. The Approov package swaps in the real key, which the Approov cloud delivers at runtime as a secure string only to a genuine app, and the Shapes API gets the real key." src="readme-images/part-secret-light.svg">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="readme-images/step-9-dark.svg">
  <img alt="Step 9 of 9, Runtime Secrets. Changes: MainPage.xaml.cs, terminal, MauiProgram.cs, run the app." src="readme-images/step-9-light.svg">
</picture>

### Deliver the API key at runtime

Use this when you can't change the API, for example when a third party runs it. With Approov Runtime Secrets, the key no longer ships in your app. Approov stores it as a **secure string** and delivers it at runtime, only to your genuine app.

1. In `MainPage.xaml.cs`, change `v5` back to `v1` in `endpointVersion`, and replace the API key with a placeholder:

    ```csharp
        string shapes_api_key = "shapes_api_key_placeholder";
    ```

2. Store the real key in Approov as a secure string:

    ```sh
    approov secstrings -addKey shapes_api_key_placeholder -predefinedValue yXClypapWNHIifHUWmBIyPFAm
    ```

3. In `MauiProgram.cs`, uncomment the `STEP 9` line.

Run the app again, with the command from step 7, and tap **Get shape**. You get a shape, **but the key is no longer in the app.** The app sends the placeholder, and the package swaps in the secure string just before the request leaves, only on a device that passed Approov's checks.

<details>
<summary>More about secure strings</summary>

The `STEP 9` line tells the package that the `Api-Key` header holds the name of a [secure string](https://docs.approov.io/backend-integration/secure-strings/). You can use both approaches in one app: tokens for the APIs you run, secure strings for the ones you don't.
</details>

## If you don't get a shape

The card under the shape says what went wrong. Tap the copy button to copy the request ID for support.

<img src="readme-images/shapes-token-missing.png" width="240" alt="The Shapes app showing a token_missing rejection with a hint">

| The card shows | Check |
|---|---|
| `token_missing` | Step 6 is done, and `approov api -list` shows `shapes.approov.io` (step 3). |
| `token_signature_invalid` | The device failed Approov's checks. Check the dev key in step 5, and that you run a Debug build. |
| `api_key_invalid` | In step 9, check the `secstrings` command and the `STEP 9` line. |
| Not sent, with an ARC | Approov stopped the request. Send the ARC to support, or [decode it](https://docs.approov.io/app-integration/frontend/attestation/#decoding-an-attestation-response-code). |
| Not sent, pinning check | A proxy such as Charles or mitmproxy is intercepting traffic. Turn it off. |

If the app stops at launch after step 4, `Initialize` did not accept the config string. The log shows an `InitializationFailureException`. Copy the config string again.

<details>
<summary>Still stuck</summary>

* Read the package's log. It logs under the `Approov` tag in logcat on Android, and with an `[Approov]` prefix in the device log on iOS. More in [logging](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/USAGE.md#logging).

    ```sh
    adb logcat -s Approov DOTNET
    ```

    On the iOS simulator, start the app with `xcrun simctl launch --console-pty booted com.companyname.shapesapp` to see the log in the terminal.

* See your account's results with `approov metrics`. They show up within a minute.
* If your device fails your security policy, for example because it is rooted, force the device that fetched a token most recently to pass:

    ```sh
    approov forcepass -addDevice latest
    ```
</details>

## Next: your own app

The Shapes API did the server side for you. For your own app:

1. Add Approov with the [package README](https://github.com/approov/approov-service-net-httpclient).
2. [Check Approov tokens on your backend](https://docs.approov.io/getting-started/integrate-backend/). Until your backend checks them, your API is not protected.
3. [Register your release signing certificate](https://docs.approov.io/getting-started/add-app-signing-certificates/).
4. [Go live](https://docs.approov.io/getting-started/go-live/): monitor first, then reject requests without a valid token.
