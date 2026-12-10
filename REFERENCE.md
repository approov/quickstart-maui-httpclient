# Reference
Both iOS and Android applications can access the Approov SDK enabled API by using the static methods defined in the `ApproovService` class. These are available if you import:

```C#
using Approov;
```

The full reference for service layer 3.5.5 is the service layer's own [REFERENCE.md](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/REFERENCE.md), with more examples in its [USAGE.md](https://github.com/approov/approov-service-net-httpclient/blob/3.5.5/USAGE.md). This page lists the methods you are most likely to need.

Various methods may throw an `ApproovException` if there is a problem. The property `Message` provides a descriptive message.

If a method throws a `NetworkingErrorException` (a subclass of `ApproovException`) then this indicates the problem was caused by a networking issue, and a user initiated retry should be allowed.

If a method throws a `RejectionException` (a subclass of `ApproovException`) then this indicates the problem was that the app failed attestation. An additional property, `ARC`, provides the [Attestation Response Code](https://approov.io/docs/latest/approov-usage-documentation/#attestation-response-code), which could be provided to the user for communication with your app support to determine the reason for failure, without this being revealed to the end user. The property `RejectionReasons` provides the [Rejection Reasons](https://approov.io/docs/latest/approov-usage-documentation/#rejection-reasons) if the feature is enabled, providing a comma separated list of reasons why the app attestation was rejected.

## Initialize
Initializes the Approov SDK and thus enables the Approov features. The `config` will have been provided in the initial onboarding or email or can be [obtained](https://approov.io/docs/latest/approov-usage-documentation/#getting-the-initial-sdk-configuration) using the approov CLI. Each successful initialization resets the service layer's settings, so make other `ApproovService` calls after it.

```C#
void ApproovService.Initialize(string config, string? comment = null)
```

An empty `config` puts the service layer in bypass mode, where requests go out without Approov. This only works before a successful initialization.

## ApproovHttpClient
An `HttpClient` that uses Approov for every request: it adds the Approov token, substitutes secrets, signs requests and pins the connections to the protected API domains.

```C#
ApproovHttpClient httpClient = new ApproovHttpClient();
```

To use your own `HttpMessageHandler`, wrap it in an `ApproovMessageHandler`:

```C#
HttpClient httpClient = new HttpClient(new ApproovMessageHandler(handler));
```

## SetServiceMutator
Sets the object that decides how the service layer handles each Approov result and signs requests. By default this is `ApproovDefaultMessageSigning`, which signs each request that carries an Approov token with the installation message signing key. To turn signing off:

```C#
void ApproovService.SetServiceMutator(ApproovServiceMutatorDefault.Shared)
```

## SetDevKey
[Sets a development key](https://approov.io/docs/latest/approov-usage-documentation/#using-a-development-key) in order to force an app to be passed. This can be used if the app has to be resigned in a test environment and would thus fail attestation otherwise.

```C#
void ApproovService.SetDevKey(string devKey)
```

## SetApproovTokenHeader
Sets the `header` that the Approov token is added on, as well as an optional `prefix` String (such as "`Bearer `"). By default the token is provided on `Approov-Token` with no prefix.

```C#
void ApproovService.SetApproovTokenHeader(string header, string prefix = "")
```

## SetBindingHeader
Sets a binding `header` that must be present on all requests using the Approov service. A header should be chosen whose value is unchanging for most requests (such as an Authorization header). A hash of the `header` value is included in the issued Approov tokens to bind them to the value. This may then be verified by the backend API integration.

```C#
void ApproovService.SetBindingHeader(string header)
```

## SetUseApproovStatusIfNoToken
If set to `true`, the token header carries the Approov fetch status (such as `NO_NETWORK`) when no token can be obtained. The backend can then tell why a token is missing.

```C#
void ApproovService.SetUseApproovStatusIfNoToken(bool use)
```

## AddSubstitutionHeader
Adds the name of a `header` which should be subject to [secure strings](https://approov.io/docs/latest/approov-usage-documentation/#secure-strings) substitution. This means that if the `header` is present then the value will be used as a key to look up a secure string value which will be substituted into the `header` value instead. This allows easy migration to the use of secure strings. A `requiredPrefix` may be specified to deal with cases such as the use of "`Bearer `" prefixed before values in an authorization header.

```C#
void ApproovService.AddSubstitutionHeader(string header, string? requiredPrefix)
```

## RemoveSubstitutionHeader
Removes a `header` previously added using `AddSubstitutionHeader`.

```C#
void ApproovService.RemoveSubstitutionHeader(string header)
```

## AddSubstitutionQueryParam
Adds a `key` name for a query parameter that should be subject to [secure strings](https://approov.io/docs/latest/approov-usage-documentation/#secure-strings) substitution. This means that if the query parameter is present in a URL then the value will be used as a key to look up a secure string value which will be substituted as the query parameter value instead. This allows easy migration to the use of secure strings.

```C#
void ApproovService.AddSubstitutionQueryParam(string key)
```

## RemoveSubstitutionQueryParam
Removes a query parameter `key` name previously added using `AddSubstitutionQueryParam`.

```C#
void ApproovService.RemoveSubstitutionQueryParam(string key)
```

## AddExclusionURLRegex
Adds an exclusion URL [regular expression](https://docs.microsoft.com/en-us/dotnet/standard/base-types/regular-expressions). If a URL for a request matches this regular expression then it will not be subject to any Approov protection.

```C#
void ApproovService.AddExclusionURLRegex(string pattern)
```

## RemoveExclusionURLRegex
Removes an exclusion URL regular expression previously added using `AddExclusionURLRegex`.

```C#
void ApproovService.RemoveExclusionURLRegex(string pattern)
```

## Precheck
Performs a precheck to determine if the app will pass attestation. This requires [secure strings](https://approov.io/docs/latest/approov-usage-documentation/#secure-strings) to be enabled for the account, although no strings need to be set up. This will likely require network access so may take some time to complete. It throws a `RejectionException` if the precheck failed, or another `ApproovException` if there was a problem.

```C#
void ApproovService.Precheck()
```

## GetDeviceID
Gets the [device ID](https://approov.io/docs/latest/approov-usage-documentation/#extracting-the-device-id) used by Approov to identify the particular device that the SDK is running on, or `null` in bypass mode.

```C#
string? ApproovService.GetDeviceID()
```

## SetDataHashInToken
Directly sets the [token binding](https://approov.io/docs/latest/approov-usage-documentation/#token-binding) hash to be included in subsequently fetched Approov tokens.

```C#
void ApproovService.SetDataHashInToken(string data)
```

## FetchApproovToken
Fetches an Approov token for the given `url`. The returned `IApproovTokenFetchResult` has the `Token` and the `Status`.

```C#
IApproovTokenFetchResult ApproovService.FetchApproovToken(string url)
```

## GetInstallMessageSignature and GetAccountMessageSignature
Get a signature for the given `message`, using the installation key or the account key. They return `null` in bypass mode.

```C#
string? ApproovService.GetInstallMessageSignature(string message)
string? ApproovService.GetAccountMessageSignature(string message)
```

## FetchSecureString
Fetches a [secure string](https://approov.io/docs/latest/approov-usage-documentation/#secure-strings) with the given `key`, or sets a new definition with `newDef`. The value is in the `SecureString` property of the result, which is `null` if the key is not defined. It throws a `RejectionException` if the app failed attestation, and a `NetworkingErrorException` for a networking problem.

```C#
IApproovTokenFetchResult ApproovService.FetchSecureString(string key, string? newDef = null)
```

## FetchCustomJWT
Fetches a [custom JWT](https://approov.io/docs/latest/approov-usage-documentation/#custom-jwts) with the given marshaled JSON `payload`.

```C#
IApproovTokenFetchResult ApproovService.FetchCustomJWT(string payload)
```
