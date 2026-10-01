# SHAPES EXAMPLE

This quickstart is written specifically for iOS and Android apps using .NET MAUI for making the API calls that you wish to protect with Approov. This quickstart provides a step-by-step example of integrating Approov into an app using a simple `Shapes` example that shows a geometric shape based on a request to an API backend that can be protected with Approov. Please note that this example uses NET9.

## WHAT YOU WILL NEED
* Access to a trial or paid Approov account
* The `approov` command line tool [installed](https://approov.io/docs/latest/approov-installation/) with access to your account
* [Visual Studio](https://visualstudio.microsoft.com/vs) for Windows (2022 version 17.8.3 used in this guide)
* Mac OS machine with a recent version of Xcode and Mac OS to be accessed from Visual Studio using the `Pair To Mac` function if building iOS ShapesApp
* The contents of the folder containing this README
* An Apple mobile device with iOS 15 or higher or an Android 6.0+ device. Alternatively, iOS simulator or Android emulator would suffice
* The [approov-service-net-httpclient](https://github.com/approov/approov-service-net-httpclient) repository, cloned alongside this one (see [ADD THE APPROOV SERVICE LAYER](#add-the-approov-service-layer))

## ADD THE APPROOV SERVICE LAYER

Complete this setup before the first build, including Stage 1: the project references the service layer even while its runtime integration is commented out.

The Approov integration is provided by the [approov-service-net-httpclient](https://github.com/approov/approov-service-net-httpclient) repository. Clone it as a sibling of this quickstart repository and check out the tag that this guide uses (`3.5.5`):

```
git clone https://github.com/approov/approov-service-net-httpclient.git
cd approov-service-net-httpclient
git checkout 3.5.5
```

The `ShapesApp` project already contains the required `ProjectReference`, which expects the service layer repository to be located alongside this one:

```xml
<ProjectReference Include="..\..\approov-service-net-httpclient\ApproovService.MAUI\ApproovService.MAUI.csproj" />
```

This service layer is an open source wrapper that lets you use Approov with `HttpClient`. The native Approov SDKs are **not bundled**. Complete the [native SDK download steps](README.md#obtain-the-native-sdks-before-building) for the platforms you intend to build, using SDK `3.5.3` and the exact paths shown there.

Your project structure should now look like this:

![Final Project View](readme-images/final-project-view.png)

## RUNNING THE SHAPES APP WITHOUT APPROOV

Open the `ShapesApp.sln` solution in the `ShapesApp` folder using `File->Open` in Visual Studio. The application targets both iOS and Android. We will target iOS in this document however there are minor differences with the Android application, i.e. codesigning and generating `.ipa` or `.apk` files. Regardless of which OS you choose to target, the source code is shared and is available in the common file `MainPage.xaml.cs`. You can target your prefered platform by selecting the Build target of Visual Studio.

If running the iOS application, select the `Info.plist` file and change the Bundle Identifier to contain a unique string (i.e. your company name), since Apple will reject the default one. Select the appropriate device/simulator target and run the ShapesApp application.

Once the application is running you will see two buttons:

<p>
    <img src="readme-images/app-startup.png" width="256" title="Shapes App Startup">
</p>

Click on the `Hello` button and you should see this:

<p>
    <img src="readme-images/hello-okay.png" width="256" title="Hello Okay">
</p>

This checks the connectivity by connecting to the endpoint `https://shapes.approov.io/v1/hello`. Now press the `Shape` button and you will see this:

<p>
    <img src="readme-images/shapes-good.png" width="256" title="Shapes Good">
</p>

This contacts `https://shapes.approov.io/v1/shapes` to get the name of a random shape. It gets the http status code 200  because this endpoint is protected with a secret key which we hard coded in the source code, and therefore can be easily extracted from the app. Next, you will add Approov into the app so that it can generate valid Approov tokens and get shapes using an approov token.

## ENSURE THE SHAPES API IS PROTECTED

In order for Approov tokens to be generated for `https://shapes.approov.io/v3/shapes` it is necessary to inform Approov about it: 

```
approov api -add shapes.approov.io
```

Tokens for this domain will be automatically signed with the specific secret for this domain, rather than the normal one for your account. 

## MODIFY THE APP TO USE APPROOV

> **This is Stage 2 (endpoint `v3`).** The app will now send a verified Approov token alongside the API key.

Every change here is in `MainPage.xaml.cs`, guided by the `STAGE` comments already in the file. Make the following five edits.

**1. Switch the endpoint to `v3`** — the endpoint that checks the Approov token (as well as the API key):

```C#
const string ENDPOINT_VERSION = "v3";
```

**2. Add your Approov configuration string.** The SDK needs this to identify your account. It was included in your Approov onboarding email (something like `#123456#K/XPlLtfcwnWkzv99Wj5VmAxo4CrU267J1KlQyoz8Qo=`). Replace the placeholder:

```C#
const string APPROOV_CONFIG = "<enter-your-config-string-here>";
```

**3. Enable the Approov service layer** by uncommenting the `using Approov;` directive near the top of the file:

```C#
using Approov;
```

**4. Use `ApproovHttpClient` instead of `HttpClient`.** Comment out the Stage 1 field declaration and uncomment the Stage 2 one:

```C#
//private static HttpClient httpClient;
private static ApproovHttpClient httpClient;
```

**5. Initialize Approov, disable signing for this stage and create the client.** In the constructor, comment out the Stage 1 line and uncomment the three Stage 2 lines:

```C#
// STAGE 1 — comment this out
//httpClient = new HttpClient();

// STAGE 2 — uncomment these
ApproovService.Initialize(APPROOV_CONFIG);
ApproovService.SetServiceMutator(ApproovServiceMutatorDefault.Shared);
httpClient = new ApproovHttpClient();
```

Service layer `3.5.5` attempts message signing by default. `ApproovServiceMutatorDefault.Shared` explicitly selects the base mutator without signing, so Stage 2 demonstrates token-only protection. Keep this line in place when you move to Stage 3; the signer registration replaces it. Reapply custom configuration after initialization, which resets the service mutator.

`ApproovHttpClient` is a drop-in replacement for `HttpClient`. It automatically adds the `Approov-Token` header and applies TLS certificate pinning to protected requests.

### ADD YOUR SIGNING CERTIFICATE TO APPROOV
You should add the signing certificate used to sign apps so that Approov can recognize your app as being official.

Codesigning must also be enabled, if you need assistance please check [Microsoft's codesigning support](https://docs.microsoft.com/en-us/xamarin/ios/deploy-test/provisioning/) or [Android deploy signing](https://docs.microsoft.com/en-us/xamarin/android/deploy-test/signing/?tabs=macos). 

### Android
Add the local certificate used to sign apps in Android Studio. The following assumes it is in PKCS12 format:

```
approov appsigncert -add ~/.android/debug.keystore -storePassword android -autoReg
```

Note, on Windows you need to substitute \ for / in the above command and the full path specified for the user home directory instead of ~.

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

Make sure you have selected the correct build mode (Release) and target device (Generic Device) settings. 

![Target Device](readme-images/target-device.png)

Select the `Build` menu and then `Publish`. Once the archive file is ready you can either `Ad Hoc`, `Enterprise` or `Play Store` depending on the platform, sign it and save it to disk.

![Build IPA Result](readme-images/build-ipa-result.png)

Install the `ApproovShapes.ipa` or `.apk` file on the device. You will need to remove the old app from the device first.
If using a recent Mac OS Version (greater than Catalina) and targeting iOS, simply drag the `ipa` file to the device. Alternatively, using `Xcode` you can select `Window`, then `Devices and Simulators` and after selecting your device click on the small `+` sign to locate the `ipa` archive you would like to install. For Android you will need to use the command line tools provided by Google.

![Install IPA Visual Studio](readme-images/install-ipa.png)

Launch the app and press the `Shape` button. You should now see this (or another shape):

<p>
    <img src="readme-images/shapes-good.png" width="256" title="Shapes Good">
</p>

This means that the app is getting a validly signed Approov token to present to the shapes endpoint.

## WHAT IF I DON'T GET SHAPES

If you still don't get a valid shape then there are some things you can try. Remember this may be because the device you are using has some characteristics that cause rejection for the currently set [Security Policy](https://approov.io/docs/latest/approov-usage-documentation/#security-policies) on your account:

* Ensure that the version of the app you are running is signed with the correct certificate.
* Look at the [`syslog`](https://developer.apple.com/documentation/os/logging) output from the device. Information about any Approov token fetched or an error is printed, e.g. `Approov: Approov token for host: https://approov.io : {"anno":["debug","allow-debug"],"did":"/Ja+kMUIrmd0wc+qECR0rQ==","exp":1589484841,"ip":"2a01:4b00:f42d:2200:e16f:f767:bc0a:a73c","sip":"YM8iTv"}`. You can easily [check](https://approov.io/docs/latest/approov-usage-documentation/#loggable-tokens) the validity.
* Use `approov metrics` to see [Live Metrics](https://approov.io/docs/latest/approov-usage-documentation/#metrics-graphs) of the cause of failure.
* You can use a debugger or emulator/simulator and get valid Approov tokens on a specific device by ensuring you are [forcing a device ID to pass](https://approov.io/docs/latest/approov-usage-documentation/#forcing-a-device-id-to-pass). As a shortcut, you can use the `latest` as discussed so that the `device ID` doesn't need to be extracted from the logs or an Approov token.
* Also, you can use a debugger or Android emulator and get valid Approov tokens on any device if you [mark the signing certificate as being for development](https://approov.io/docs/latest/approov-usage-documentation/#development-app-signing-certificates).
## SHAPES APP WITH MESSAGE SIGNING (v5)

> **This is Stage 3 (endpoint `v5`).** It builds directly on the Stage 2 changes you made.

Message signing adds a second, independent proof to each request: on top of the Approov token, the app attaches an [RFC 9421](https://www.rfc-editor.org/rfc/rfc9421) HTTP message signature (`Signature` / `Signature-Input` headers) that the backend verifies. The `v5/shapes` endpoint requires the API key **and** a valid Approov token **and** a valid message signature.

Apply the following edits in `MainPage.xaml.cs`:

**1. Change the endpoint version:**

```C#
const string ENDPOINT_VERSION = "v5";
```

**2. Uncomment the message-signing namespace** at the top of the file:

```C#
using Approov.Util.Sig;
```

**3. Register the message signer** in the constructor, right after creating the `ApproovHttpClient`. Uncomment all three lines in the Stage 3 registration block. This replaces the base mutator selected in Stage 2:

```C#
ApproovService.SetServiceMutator(
    new ApproovDefaultMessageSigning().SetDefaultFactory(
        ApproovDefaultMessageSigning.GenerateDefaultSignatureParametersFactory()));
```

The factory uses **installation message signing** (`ecdsa-p256-sha256`) over `@method`, `@target-uri`, the Approov token and trace-ID headers, plus optional `Authorization`, `Content-Length` and `Content-Type` headers when present. It includes `created` and a 15-second `expires` lifetime. See [USAGE](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/USAGE.md#http-message-signing) for body-digest behavior, custom covered components and account signing.

**4. Enable installation public-key inclusion for your Approov account** so the backend can verify the signature:

```
approov policy -setInstallPubKey on
```

This account-wide policy change requires an `admin` role and CLI confirmation. It includes the installation public key in the token's `ipk` claim; it is not a per-domain switch. See [installation-signing setup](https://approov.io/docs/latest/approov-usage-documentation/#enabling-installation-message-signing) for details. Check the setting with `approov policy -getInstallPubKey`, then rebuild and run.

**iOS simulator.** The `ShapesApp` project includes `Platforms/iOS/Entitlements.plist`, which gives the app a keychain access group (`$(AppIdentifierPrefix)$(CFBundleIdentifier)`). The Approov SDK stores its installation key in the keychain. Without this entitlement, the simulator rejects the key (`errSecMissingEntitlement`, `-34018`). The request then goes out without a signature, and the service layer logs `message signing failed; proceeding unsigned`. If you add installation message signing to your own app, add the same entitlement and set `CodesignEntitlements` for iOS, as `ShapesApp.csproj` does.

Press the `Get Shape` button. A shape with an `OK` status means the API key, the Approov token **and** the message signature were all accepted by `v5/shapes`.

### Verify that an unsigned request is rejected

Keep `ENDPOINT_VERSION = "v5"`, the API key, your Approov configuration and the account policy unchanged. Comment out all three lines of the Stage 3 signer registration. Keep the Stage 2 line below active, after `Initialize`:

```C#
ApproovService.SetServiceMutator(ApproovServiceMutatorDefault.Shared);
```

Rebuild, restart the app and press `Get Shape`. The request still carries an Approov token, but has no message signature, so `v5/shapes` must reject it. An HTTP `200` means the negative control has not demonstrated signature enforcement.

Uncomment the Stage 3 registration again, rebuild and restart. Confirm that the signed request succeeds. Removing a custom signer without selecting the base mutator, or passing `null` to `SetServiceMutator`, restores default signing and does not create an unsigned control.

## SHAPES APP WITH SECRETS PROTECTION

This section illustrates an alternative option for Approov protection when you are **not able to modify the backend** to add an Approov token check. Instead of verifying a token server-side, Approov protects the API key itself: the key is removed from the app and delivered at runtime only to app instances that pass attestation. This substantially improves your protection and prevents the key being abused if it is extracted from the app.

The steps below are a worked example for the Shapes app. See [SECRETS PROTECTION](SECRETS-PROTECTION.md) for the full set of options (query-parameter substitution, fetching secrets explicitly, handling rejections and more).

This continues from the Approov integration you added in [MODIFY THE APP TO USE APPROOV](#modify-the-app-to-use-approov). Keep `ApproovService.Initialize(...)` and `new ApproovHttpClient()` in place — secret substitution only works over the Approov networking stack. The `shapes.approov.io` domain you already added with `approov api -add` is reused here.

**1. Point back at the API-key-only endpoint.** The `v1/shapes` endpoint checks only the API key (no Approov token), so set the endpoint version back to `v1` in `MainPage.xaml.cs`:

```C#
const string ENDPOINT_VERSION = "v1";
```

**2. Remove the real API key from the app.** Replace the hard-coded key with a placeholder value, so the shipped app no longer contains the secret:

```C#
// before
const string SHAPES_API_KEY = "yXClypapWNHIifHUWmBIyPFAm";
// after
const string SHAPES_API_KEY = "shapes_api_key_placeholder";
```

**3. Register the real secret with Approov.** Tell Approov to map the placeholder to the real API key. Approov will deliver the real value only to apps that pass attestation:

```
approov secstrings -addKey shapes_api_key_placeholder -predefinedValue yXClypapWNHIifHUWmBIyPFAm
```

> Note that this command requires an [admin role](https://approov.io/docs/latest/approov-usage-documentation/#account-access-roles).

**4. Enable header substitution in the app.** Tell the `ApproovService` that the `Api-Key` header is subject to substitution. Add this single line in the constructor, immediately after `httpClient = new ApproovHttpClient();`:

```C#
ApproovService.AddSubstitutionHeader("Api-Key", null);
```

At runtime the interceptor rewrites the outgoing `Api-Key` header, swapping `shapes_api_key_placeholder` for the real key — but only when the app passes attestation.

**5. Build, run and press the `Get Shape` button.** You should now see this (or another shape):

<p>
    <img src="readme-images/shapes-good.png" width="256" title="Shapes Good">
</p>

This means the app obtained the real API key at runtime and used it to call the Shapes endpoint, even though the key is no longer embedded anywhere in the app.
