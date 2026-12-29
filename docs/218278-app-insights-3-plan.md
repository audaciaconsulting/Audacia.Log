# 218278 – Application Insights SDK 3.x upgrade

Upgrade `Audacia.Log.AspNetCore` to Application Insights SDK 3.2.0 (OpenTelemetry-based) and release as 5.0.0. Remove the legacy `Audacia.Log` and `Audacia.Log.AspNet4` projects. Also covers #190633.

## Decisions

- Target `net10.0` only.
- Delete `Audacia.Log` and `Audacia.Log.AspNet4` (legacy, not published by the pipeline; existing NuGet versions remain).
- The four `*TelemetryInitialiser`/`Initializer` classes are deleted; logic moves to internal code behind the existing extension methods. Public property-name constants move to a small public class.
- Live Metrics: remove API key handling; SDK defaults, with a `ConfigureApplicationInsights` overload accepting `Action<ApplicationInsightsServiceOptions>` (e.g. to set `Credential`).
- Never throw at startup: skip App Insights registration when no connection string is configured.
- Accept SDK default sampling (5 traces/sec); verify volumes against the baseline.
- Duplicate logs from multiple logging pipelines are a consumer configuration issue; document only.

## New project standards

All new projects:

- `Audacia.CodeAnalysis` package reference (`PrivateAssets=all`), matching existing projects.
- `<IsPackable>false</IsPackable>`.
- `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.

## Phase 0 – Setup and baseline (on 2.x)

- [x] Delete `Audacia.Log` and `Audacia.Log.AspNet4` projects and remove them from the solution.
- [x] Remove them from `dependency-track.pipeline.yaml` (`audaciaLogProjectPaths`); add new projects as appropriate.
- [x] Organise the repo: projects moved to `src/`, `tests/` and `testHarnesses/` (solution stays at the root), with matching solution folders; paths updated in projects, solution, pipelines and `.gitignore`. Test app files grouped into `Controllers`, `Requests`, `Authentication`, `Logging`, `Extensions`.
  - `Src`: `Audacia.Log.AspNetCore`
  - `Tests`: `Audacia.Log.AspNetCore.Tests`
  - `TestHarnesses`: `Audacia.Log.AspNetCore.TestApp`
- [x] Add `Audacia.Log.AspNetCore.TestApp` (`net10.0`, minimal ASP.NET Core API, controllers).
  - References `Audacia.Log.AspNetCore`; wires up every extension method.
  - Endpoints:
    - authenticated action with `sub`/`role` claims (fake auth handler)
    - POST with body containing redactable fields (`password`, `email`)
    - action returning an object (response body capture)
    - action making an outgoing `HttpClient` call (dependency body capture)
    - action writing `ILogger` logs at each level, and one throwing an exception
    - action with `[LogFilter]` overrides
  - `public partial class Program` so tests can host it via `WebApplicationFactory`.
  - Connection string in `appsettings.Development.json`, added manually while testing; never committed. File is gitignored (not committed); port and Development environment are set in the app, as `launchSettings.json` is gitignored by repo convention.
- [x] Update `build.yaml` `excludePaths` to exclude the test harness as well as test projects.
- [ ] Run the test app against a dev App Insights resource; record results in `docs/218278-baseline.md` (queries prepared).

## Phase 1 – Upgrade `Audacia.Log.AspNetCore`

- [ ] Retarget from `netstandard2.1` to `net10.0`.
- [ ] Replace `Microsoft.AspNetCore.Mvc*` 2.3.x packages with `<FrameworkReference Include="Microsoft.AspNetCore.App" />`. Remove all redundant packages and pins (`Microsoft.AspNetCore.Mvc.Core`, `Mvc.Formatters.Json`, `WebUtilities`, `Microsoft.Extensions.Options*`, `System.Net.Http`, `System.Security.Cryptography.Xml`, `System.Text.RegularExpressions`; check `Newtonsoft.Json` is still used) and the `LangVersion` pin.
- [ ] `Microsoft.ApplicationInsights.AspNetCore` 3.2.0; remove explicit `Microsoft.ApplicationInsights` reference.
- [ ] Reference `OpenTelemetry.Instrumentation.AspNetCore` and `OpenTelemetry.Instrumentation.Http` directly, at the versions the SDK depends on (1.19.x).
- [ ] Replace the telemetry initialisers with internal enrichers (tag names unchanged):
  - [ ] One combined hook per instrumentation: a single `EnrichWithHttpResponse` (claims, request body, response body, reading `HttpContext.Items` set by the action filters) and a single `EnrichWithHttpResponseMessage` (dependency bodies). Each `Add*Telemetry` method switches on its part rather than setting the delegate.
  - [ ] Chain any existing delegate (set by the SDK or the consumer) via `PostConfigure`, so nothing is overwritten.
  - [ ] Delete `LogClaimsActionTelemetryInitialiser`, `LogRequestBodyActionTelemetryInitialiser`, `LogResponseBodyActionTelemetryInitialiser`, `HttpDependencyBodyCaptureTelemetryInitializer`.
  - [ ] Move public constants (`RequestBodyCustomProperty`, `ResponseBodyCustomProperty`) to a public class, and internal `HttpContext.Items` keys (`ActionUserId`, `ActionUserRoles`, `ActionClaims`, `ActionArguments`, `ActionResponseBody`) to an internal class used by the action filters.
- [ ] `ServiceCollectionExtensions`:
  - [ ] Keep public method signatures; register via instrumentation options / `ConfigureOpenTelemetryTracerProvider`.
  - [ ] Remove QuickPulse handling (`APPINSIGHTS_QUICKPULSEAUTHAPIKEY`, `ApplicationInsights:QuickPulseApiKey`, `ConfigureTelemetryModule<QuickPulseTelemetryModule>`). Covers #190633.
  - [ ] Add `ConfigureApplicationInsights(services, configuration, Action<ApplicationInsightsServiceOptions>)` overload; existing overload delegates to it.
  - [ ] Skip App Insights registration when no connection string is configured, checking both `ApplicationInsights:ConnectionString` and `APPLICATIONINSIGHTS_CONNECTION_STRING`. Enrichment registrations must then be harmless no-ops.
  - [ ] Log a startup warning when App Insights is skipped (e.g. hosted service).
  - [ ] Fix `AddActionResponseBodyTelemetry` registering the request initialiser.
  - [ ] Dependency body capture: skip empty bodies instead of parsing them as JSON (currently throws for requests without content).
- [ ] `LogClaimsActionFilterAttribute`: match `IncludeClaims` on claim type **or** the current `claim.Subject.Name` (currently only the latter, so configured claim types never match), to avoid regressing anyone relying on it.

## Phase 2 – Tests

- [ ] Integration tests in `Audacia.Log.AspNetCore.Tests` via `WebApplicationFactory<Program>` + `OpenTelemetry.Exporter.InMemory`:
  - claims, request body and response body tags on request telemetry
  - redaction of excluded fields; `[LogFilter]` overrides
  - dependency request/response body tags (stub `HttpMessageHandler`)
  - each `Add*Telemetry` registers the correct enrichment; combinations don't overwrite each other or an existing delegate
  - startup succeeds and logs a warning with no connection string; env var connection string is detected
- [ ] Dummy connection string (`InstrumentationKey=00000000-0000-0000-0000-000000000000`) for tests that need App Insights registered. Disable offline storage; assert only against the in-memory exporter (no reliance on network calls).
- [x] Confirm the pipeline runs the test project (template runs `**/*Tests/*.csproj`).

## Phase 3 – Documentation

Update all documentation, at every level. Keep it concise: only what consumers need, no repetition.

- [ ] Root `README.md`: remove `Audacia.Log` / `Audacia.Log.Net4` references and their changelog links; describe the single package and the test harness.
- [ ] `src/Audacia.Log.AspNetCore/README.md`:
  - sample config: remove `QuickPulseApiKey`; connection string (no instrumentation key)
  - registration and the new options overload; Live Metrics via Entra auth (`Credential`)
  - remove the `HttpDependencyBodyCaptureTelemetryInitializer` section; document the extension methods instead
  - behaviour with no connection string; sampling change
  - logging: use `ILogger` (captured by the SDK); Serilog users should forward to providers; avoid duplicate pipelines
  - migration notes from 4.x: .NET 10 minimum, removed types and settings, telemetry schema/sampling changes
- [ ] XML doc comments on changed/new public APIs.
- [x] Test harness: short README on running it and adding the connection string locally.

## Phase 4 – Verification

- [ ] Run the test app against the dev resource; compare with the Phase 0 baseline (dimension names, telemetry counts, sampling).
- [ ] Check Live Metrics.

## Phase 5 – Final steps

- [ ] Increment major version: `Audacia.Log.AspNetCore` 4.1.5 → 5.0.0.
- [ ] Add a `CHANGELOG.md` entry listing breaking changes.
- [ ] `dotnet list package --vulnerable --include-transitive` – no new vulnerabilities from the OpenTelemetry dependencies.
- [ ] Run all unit tests: `dotnet test Audacia.Log.sln` – all pass.

## Risks

| Risk | Mitigation |
|---|---|
| `customDimensions` names change and break consumer dashboards/alerts | Baseline comparison (Phase 0 vs 4) |
| Sampling default changes telemetry volume | Compare with baseline; document |
| Direct `AddApplicationInsightsTelemetry` calls still throw without a connection string | Document |
| `HttpContext` unavailable when enriching | Use instrumentation enrich callbacks, not processors |
| Synchronous body reads in HttpClient enrichment | Integration test with real `HttpClient`; check stream reuse |
| Consumers on < .NET 10 can't upgrade | Major version; 4.x remains available |
| Consumers using `Audacia.Log` (Serilog sink) alongside 5.0 get a 2.x/3.x conflict | Document `ILogger` route; legacy packages no longer maintained |
| Consumers referencing deleted initialiser classes directly | Changelog and migration notes |
