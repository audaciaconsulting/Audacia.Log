using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Instrumentation.AspNetCore;
using OpenTelemetry.Instrumentation.Http;

namespace Audacia.Log.AspNetCore.Telemetry;

/// <summary>
/// Registers a single enrichment hook per instrumentation, chained after any existing hook.
/// </summary>
internal static class TelemetryEnrichmentServiceCollectionExtensions
{
    /// <summary>
    /// Enables request enrichment, registering the hook on first use.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="enable">Enables the required enrichments.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddRequestEnrichment(
        this IServiceCollection services,
        Action<RequestEnrichmentOptions> enable)
    {
        services.Configure(enable);

        if (services.Any(descriptor => descriptor.ServiceType == typeof(RequestTelemetryEnricher)))
        {
            return services;
        }

        services.AddSingleton<RequestTelemetryEnricher>();
        services.AddOptions<AspNetCoreTraceInstrumentationOptions>()
            .PostConfigure<RequestTelemetryEnricher>((options, enricher) =>
            {
                var existing = options.EnrichWithHttpResponse;
                options.EnrichWithHttpResponse = (activity, response) =>
                {
                    existing?.Invoke(activity, response);
                    enricher.Enrich(activity, response);
                };
            });

        return services;
    }

    /// <summary>
    /// Enables HTTP dependency enrichment, registering the hook on first use.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddDependencyEnrichment(this IServiceCollection services)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(DependencyTelemetryEnricher)))
        {
            return services;
        }

        services.AddSingleton<DependencyTelemetryEnricher>();
        services.AddOptions<HttpClientTraceInstrumentationOptions>()
            .PostConfigure<DependencyTelemetryEnricher>((options, enricher) =>
            {
                var existing = options.EnrichWithHttpResponseMessage;
                options.EnrichWithHttpResponseMessage = (activity, response) =>
                {
                    existing?.Invoke(activity, response);
                    enricher.Enrich(activity, response);
                };
            });

        return services;
    }
}
