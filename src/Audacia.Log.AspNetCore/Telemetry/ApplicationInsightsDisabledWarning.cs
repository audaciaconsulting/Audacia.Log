using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Audacia.Log.AspNetCore.Telemetry;

/// <summary>
/// Logs a warning at startup when Application Insights is not registered because no connection string is configured.
/// </summary>
/// <param name="logger">Logger.</param>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by dependency injection.")]
internal sealed partial class ApplicationInsightsDisabledWarning(ILogger<ApplicationInsightsDisabledWarning> logger) : IHostedService
{
    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        LogDisabled(logger);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Warning,
        Message = "Application Insights is disabled: no connection string found in 'APPLICATIONINSIGHTS_CONNECTION_STRING' or 'ApplicationInsights:ConnectionString'.")]
    private static partial void LogDisabled(ILogger logger);
}
