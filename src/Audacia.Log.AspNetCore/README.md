# Audacia.Log.AspNetCore

Standardised Application Insights configuration for ASP.NET Core applications, built on the Application Insights SDK 3.x (OpenTelemetry). Requires .NET 10.

## Setup

Add a connection string to `appsettings.json`, or set the `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable (which takes precedence):

```json
{
  "ApplicationInsights": {
    "ConnectionString": ""
  }
}
```

Register in `Program.cs`:

```csharp
using Audacia.Log.AspNetCore.Extensions;

builder.Services.ConfigureApplicationInsights(builder.Configuration);
```

The optional third parameter configures `ApplicationInsightsServiceOptions`, for example to authenticate with Microsoft Entra ID (requires `Azure.Identity`):

```csharp
builder.Services.ConfigureApplicationInsights(builder.Configuration, options => options.Credential = new DefaultAzureCredential());
```

If no connection string is found, telemetry is disabled: a `TelemetryClient` that sends nothing is registered, a warning is logged and the application still starts.

### Sampling

The SDK samples traces at 5 per second by default. To change this, set `TracesPerSecond`, or set `SamplingRatio` (0–1) for fixed-rate sampling, in the `ApplicationInsights` section.

### Live Metrics

Live Metrics is enabled by default (`EnableQuickPulseMetricStream`). API key authentication is no longer supported; use Entra ID authentication (`Credential` above) to secure it.

### Logging

Use `ILogger`. Logs are sent to Application Insights as traces through the OpenTelemetry logger provider, so filter them using the `OpenTelemetry` provider alias:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    },
    "OpenTelemetry": {
      "LogLevel": {
        "Microsoft": "Warning"
      }
    }
  }
}
```

If you use Serilog, configure it to write to the Microsoft logging providers (`writeToProviders: true`) rather than adding a separate Application Insights sink, to avoid duplicate telemetry.

## Optional enrichment

Each enrichment has a filter, which captures data during the action, and an extension method, which adds it to the request telemetry. Register both.

| Data | Filter | Extension method | Telemetry properties |
|---|---|---|---|
| User ID, roles and included claims | `LogClaimsActionFilterAttribute` | `AddClaimsTelemetry()` | `UserId`, `UserRoles`, `UserClaims` |
| Action arguments | `LogRequestBodyActionFilterAttribute` | `AddActionRequestBodyTelemetry()` | `Arguments` |
| Response body | `LogResponseBodyActionFilterAttribute` | `AddActionResponseBodyTelemetry()` | `ResponseBody` |

```csharp
using Audacia.Log.AspNetCore.Attributes;
using Audacia.Log.AspNetCore.Extensions;

builder.Services
    .ConfigureActionContentLogging(builder.Configuration)
    .AddClaimsTelemetry()
    .AddActionRequestBodyTelemetry()
    .AddActionResponseBodyTelemetry();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<LogClaimsActionFilterAttribute>();
    options.Filters.Add<LogRequestBodyActionFilterAttribute>();
    options.Filters.Add<LogResponseBodyActionFilterAttribute>();
});
```

To log additional claim-derived values, pass a provider to `AddClaimsTelemetry`:

```csharp
builder.Services.AddClaimsTelemetry(new CustomAdditionalClaimsTelemetryProvider(claims =>
[
    new ClaimsData { Type = "tenant", Data = claims.Single(claim => claim.Type == "tenant_id").Value }
]));
```

### HTTP dependency bodies

Adds redacted request and response bodies (`RequestBody`, `ResponseBody`) to outgoing `HttpClient` dependency telemetry. Empty and non-JSON bodies are skipped.

```csharp
builder.Services
    .ConfigureDependencyBodyContentLogging(builder.Configuration)
    .AddDependencyBodyTelemetry();
```

## Configuration

Excluded names are case-insensitive and match any name containing them; for example, `password` also excludes `NewPassword`. Common sensitive names (such as `password`, `token` and `email`) are excluded by default.

```json
{
  "LogActionFilter": {
    "IdClaimType": "sub",
    "RoleClaimType": "role",
    "DisableBodyContent": false,
    "MaxDepth": 10,
    "ExcludeArguments": [ "apikey" ],
    "IncludeClaims": [ "client_id" ]
  },
  "LogDependencyFilter": {
    "DisableHttpTracking": false,
    "DisableHttpRequestBody": false,
    "DisableHttpResponseBody": false,
    "MaxDepth": 10,
    "ExcludeArguments": [ "secret", "credential" ]
  }
}
```

`IncludeClaims` matches on claim type, case-insensitively; repeated claims are combined. `MaxDepth` defaults to 32 and limits how deeply bodies are logged.

### Per action

Use `LogFilterAttribute` to override the configuration for an action:

```csharp
[LogFilter(DisableBodyContent = true)]
public IActionResult SetPassword(...)

[LogFilter(ExcludeArguments = new[] { "password" }, MaxDepth = 3)]
public IActionResult Login(string username, string password)
```

## Migrating from 4.x

- **.NET 10** is required, and the Application Insights SDK is now 3.x. Read Microsoft's [migration guide](https://learn.microsoft.com/azure/azure-monitor/app/migrate-to-opentelemetry) for SDK-wide changes, such as telemetry schema differences.
- **Removed:** the telemetry initialisers (use the extension methods above), `ApplicationInsights:QuickPulseApiKey`, `APPINSIGHTS_QUICKPULSEAUTHAPIKEY` and `EnableAdaptiveSampling`.
- **Namespaces:** attributes moved to `Audacia.Log.AspNetCore.Attributes`, claims types to `.Claims`, `ServiceCollectionExtensions` to `.Extensions` and `TelemetryPropertyNames` to `.Constants`.
- **`RedactionDictionary`** is now internal.
- **Log levels** for Application Insights are now set under `Logging:OpenTelemetry`, not `Logging:ApplicationInsights`.
- **Sampling** is rate-limited (5 traces/sec) by default; see [Sampling](#sampling).
- **Enrichment** applies only to requests and dependencies collected automatically, not to manual `TelemetryClient.TrackRequest` or `TrackDependency` calls.
- **HTTP dependency bodies** are now redacted.
- **`IncludeClaims`** matches on claim type only. 4.x matched the user's name, which logged all of the user's claims.
- **Telemetry values** (`UserClaims`, `Arguments`, `ResponseBody`) are now compact, correctly encoded JSON.
