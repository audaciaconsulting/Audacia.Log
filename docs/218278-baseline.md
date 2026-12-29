# 218278 – Telemetry baseline

Captured from `Audacia.Log.AspNetCore.TestApp` against a dev App Insights resource. Run every request in `TestApp.http` once, wait a few minutes for ingestion, then run each query with the time range covering the run.

| | 2.x (4.1.5) | 3.x (5.0.0) |
|---|---|---|
| Date run | | |

## 1. Item counts

```kusto
union requests, dependencies, traces, exceptions
| where timestamp > ago(1h)
| summarize count() by itemType
```

| itemType | 2.x | 3.x |
|---|---|---|
| request | | |
| dependency | | |
| trace | | |
| exception | | |

## 2. Requests and custom dimensions

```kusto
requests
| where timestamp > ago(1h)
| project timestamp, name, resultCode, customDimensions
| order by timestamp asc
```

Expected: `UserId`, `UserRoles`, `UserClaims` on all controller requests; `Arguments` on POSTs (password/email/phoneNumber redacted; nothing for `filtered/disabled`; `notes` also redacted for `filtered/exclude`); `ResponseBody` on object results.

2.x results:

3.x results:

## 3. Dependencies and custom dimensions

```kusto
dependencies
| where timestamp > ago(1h)
| project timestamp, name, type, target, resultCode, customDimensions
```

Expected: `RequestBody` and `ResponseBody` on the `POST api/test/echo` dependency, redacted.

2.x results:

3.x results:

## 4. Traces

```kusto
traces
| where timestamp > ago(1h)
| project timestamp, message, severityLevel, customDimensions
| order by timestamp asc
```

Expected: one trace per level from `GET logs` (subject to configured log levels), each correlated with its request (`operation_Id`).

2.x results:

3.x results:

## 5. Exceptions

```kusto
exceptions
| where timestamp > ago(1h)
| project timestamp, type, outerMessage, operation_Name, customDimensions
```

2.x results:

3.x results:

## 6. Custom dimension keys (schema comparison)

```kusto
union requests, dependencies, traces, exceptions
| where timestamp > ago(1h)
| summarize keys = make_set(bag_keys(customDimensions)) by itemType
```

| itemType | 2.x keys | 3.x keys |
|---|---|---|
| request | | |
| dependency | | |
| trace | | |
| exception | | |
