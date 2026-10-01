# Changelog

Versions in this file identify the quickstart, independently of the service layer and native SDK versions.

## 3.3.0 — Unreleased

- Upgrade the sample to .NET 9, with iOS 15 and Android API 23 as the minimum OS versions.
- Consume the service layer through a sibling `ProjectReference` to [approov-service-net-httpclient](https://github.com/approov/approov-service-net-httpclient) tag `3.5.5`, and document the separate native SDK `3.5.3` downloads.
- Replace `ApproovService.CreateHttpClient()` with `new ApproovHttpClient()`.
- Organize the Shapes example into API-key-only (`v1`), token-only (`v3`) and token-plus-message-signing (`v5`) stages, with explicit signing control and an unsigned `v5` negative control.
- Add USAGE.md and CHANGELOG.md, and rewrite the README.
- Add Android manifest label-merge handling (`tools:replace="android:label"`) for the Approov SDK.
- Add an iOS keychain entitlement (`Platforms/iOS/Entitlements.plist`) so that installation message signing works on the simulator.
- Show an error instead of throwing when the Shapes server returns an unexpected Hello or Shape response.
