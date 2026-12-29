# Audacia.Log.AspNetCore.TestApp

Throwaway test harness exercising every feature of `Audacia.Log.AspNetCore`. Not packaged.

## Run

1. Create `appsettings.Development.json` (gitignored) with your Application Insights connection string:
   ```json
   { "ApplicationInsights": { "ConnectionString": "<connection string>" } }
   ```
2. `dotnet run` – listens on `http://localhost:5080`; every request is authenticated as a fake test user.
3. Send the requests in `TestApp.http`.
