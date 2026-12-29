# Changelog

## 5.0.0 - 2026-12-29

Breaking release; see the README's "Migrating from 4.x" section.

### Changed

- Updated to Application Insights SDK 3.2.0 (OpenTelemetry-based) and retargeted to .NET 10.
- Replaced the telemetry initialisers with OpenTelemetry enrichment; telemetry property names are unchanged.
- Moved types to new namespaces: `Attributes`, `Claims`, `Extensions` and `Constants`.
- `RedactionDictionary` is now internal.
- Application Insights log levels are now set under `Logging:OpenTelemetry`.
- Sampling is rate-limited to 5 traces per second by default.
- Enrichment overwrites properties with the same name instead of throwing.

### Added

- Optional `configureOptions` parameter on `ConfigureApplicationInsights`, e.g. for Entra ID authentication.
- When no connection string is configured, telemetry is disabled (a `TelemetryClient` that sends nothing is registered) and a warning is logged, instead of failing.

### Removed

- QuickPulse API key support (`ApplicationInsights:QuickPulseApiKey`, `APPINSIGHTS_QUICKPULSEAUTHAPIKEY`); use Entra ID authentication for Live Metrics.
- `LogClaimsActionTelemetryInitialiser`, `LogRequestBodyActionTelemetryInitialiser`, `LogResponseBodyActionTelemetryInitialiser` and `HttpDependencyBodyCaptureTelemetryInitializer`.
- Explicit `Microsoft.AspNetCore.Mvc*` 2.3.x and other redundant package references.

### Fixed

- HTTP dependency request and response bodies are now redacted.
- Empty and non-JSON dependency bodies are skipped instead of throwing.
- `AddActionResponseBodyTelemetry` now enables response body enrichment (it previously registered request body enrichment).
- `IncludeClaims` matches on claim type, case-insensitively, instead of the user's name, which logged all of the user's claims.
- Claim values and redacted values are JSON-encoded, so they can no longer inject properties. Values are now compact JSON.
- The `configureOptions` callback passed to `ConfigureApplicationInsights` is called once.

## 4.1.5 - 2026-11-23

### Changed

- Updated System.Security.Cryptography.Xml to version 10.0.15.
- Updated Microsoft.AspNetCore.Mvc to version 2.3.14.
- Updated Microsoft.Extensions.Options to version 10.0.15.
- Updated Microsoft.Extensions.Options.ConfigurationExtensions to version 10.0.15.
- Pinned Microsoft.AspNetCore.WebUtilities package version to 2.3.14 to address security vulnerability.

## 4.1.4 - 2026-11-09

### Changed

- Update System.Security.Cryptography.Xml dependency to version 10.0.14 to address security vulnerability.
- Updated vulnerable dependencies in the unit test project (not published to NuGet).

## 4.1.3 - 2026-11-02

### Added

- No new functionality added.

### Changed

- Installed pinned version of Microsoft.Extensions.Options at version 10.0.14.
- Updated Microsoft.Extensions.Options.ConfigurationExtensions dependency to version 10.0.14.
- Updated vulnerable dependencies in the unit test project (not published to NuGet).

## 4.1.2 - 2026-10-30

### Added

- No new functionality added.

### Changed

- Updated Audacia.CodeAnalysis to version 2.1.0.
- Updated Microsoft.AspNetCore.Mvc to version 2.3.13.
- Updated Microsoft.Extensions.Options.ConfigurationExtensions to version 10.0.13.
- Updated System.Security.Cryptography.Xml to version 10.0.13.

## 4.1.1 - 2026-06-10

### Added
- No new functionality added

### Removed
- No functionality removed

### Changed
- Upgraded System.Security.Cryptography.Xml package version to address security vulnerability.
  - https://github.com/dotnet/announcements/issues/419
- Upgraded Audacia.CodeAnalysis package versions.
- Upgaded coverlet.collector package version.
- Upgraded Microsoft.AspNetCore.Mvc package version.

## 4.1.0 - 2026-05-06
### Added 
- No new functionality added

### Removed
- No functionality removed

### Changed
- Upgraded all package dependencies to the latest compatible versions.
- Upgraded test project to .NET 10.

## 4.0.3 - 2025-06-16
### Added
- Bug fix LogFilter attribute without `ExcludeArguments` throw null reference exception

## 4.0.2 - 2025-03-06
### Added
- No new functionality added

### Changed
- No functionality changed

### Fixed
- Reverted changes to the LogFilter attribute arguments back to compile-time constant types. ([#11](https://github.com/audaciaconsulting/Audacia.Log/pull/11))

## 4.0.1 - 2024-11-20
### Added
- No new functionality added

### Changed
- No functionality changed

### Fixed
- Updated vulnerable dependencies ([#8](https://github.com/audaciaconsulting/Audacia.Log/pull/8))

## 4.0.0 - 2024-10-07

### Added

- A new telemetry initialiser and Action filter for enrich response body from ASPNET API actions. (
  See `LogResponseBodyActionTelemetryInitialiser` and `LogResponseBodyActionFilterAttribute`)
- A new telemetry initialiser to enrich dependency telemetry with the request and response body if configured. (
  See `HttpDependencyBodyCaptureTelemetryInitializer`)

### Changed

- **Breaking:** Renamed `AddRequestBodyTelemetry` to `AddActionRequestBodyTelemetry` and setup from `service.AddRequestBodyTelemetry()` to `services.AddActionRequestBodyTelemetry()`
- Added configuration to enforce code analysis for `Audacia.Log`, `Audacia.Log.AspNetCore`
  and `Audacia.Log.AspNetCore.Tests`.
    - Fixed all violation from enforce static analysis.

## 3.0.0 - 2024-07-25

### Added

- No new functionality added

### Changed

- Split telemetry initialiser in to claims and request
  body ([4339ae3](https://github.com/audaciaconsulting/Audacia.Log/pull/1/commits/4339ae3a396061c256c00d82b7a2e0a90e1bd2d1))