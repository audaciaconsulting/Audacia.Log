using System;
using Audacia.Log.AspNetCore.Attributes;
using Audacia.Log.AspNetCore.Claims;
using Audacia.Log.AspNetCore.Configuration;
using Audacia.Log.AspNetCore.Telemetry;
using Microsoft.ApplicationInsights.AspNetCore.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Audacia.Log.AspNetCore.Extensions;

/// <summary>Extension methods for configuring logging services for an ASP.NET Core application.</summary>
public static class ServiceCollectionExtensions
{
    private const string ConnectionStringEnvironmentVariable = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    private const string ConnectionStringConfigurationKey = "ApplicationInsights:ConnectionString";

    /// <summary>
    /// Configures Application Insights using the <c>ApplicationInsights</c> configuration section, then the optional <paramref name="configureOptions"/>.
    /// When no connection string is configured, Application Insights is not registered and a warning is logged at startup.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration.</param>
    /// <param name="configureOptions">Optionally configures Application Insights options.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="configuration"/> is <see langword="null"/>.</exception>
    /// <returns>The service collection.</returns>
    public static IServiceCollection ConfigureApplicationInsights(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<ApplicationInsightsServiceOptions>? configureOptions = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        if (!HasConnectionString(configuration, configureOptions))
        {
            services.AddHostedService<ApplicationInsightsDisabledWarning>();
            return services;
        }

        return configureOptions == null
            ? services.AddApplicationInsightsTelemetry()
            : services.AddApplicationInsightsTelemetry(configureOptions);
    }

    /// <summary>
    /// Configures logging of the request and responses body for all actions.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is <see langword="null"/>.</exception>
    /// <returns>The service collection.</returns>
    public static IServiceCollection ConfigureActionContentLogging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddHttpContextAccessor();
        services.Configure<LogActionFilterConfig>(configuration.GetSection(LogActionFilterConfig.Location));

        return services;
    }

    /// <summary>
    /// Adds the action arguments captured by <see cref="LogRequestBodyActionFilterAttribute"/> to request telemetry.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddActionRequestBodyTelemetry(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddRequestEnrichment(options => options.RequestBody = true);
    }

    /// <summary>
    /// Adds the response body captured by <see cref="LogResponseBodyActionFilterAttribute"/> to request telemetry.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddActionResponseBodyTelemetry(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddRequestEnrichment(options => options.ResponseBody = true);
    }

    /// <summary>
    /// Configures logging of the bodies of HTTP dependency requests.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/> is <see langword="null"/>.</exception>
    /// <returns>The service collection.</returns>
    public static IServiceCollection ConfigureDependencyBodyContentLogging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddHttpContextAccessor();
        services.Configure<LogDependencyFilterConfig>(configuration.GetSection(LogDependencyFilterConfig.Location));

        return services;
    }

    /// <summary>
    /// Adds redacted request and response bodies to HTTP dependency telemetry.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddDependencyBodyTelemetry(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddDependencyEnrichment();
    }

    /// <summary>
    /// Adds the user id, roles and claims captured by <see cref="LogClaimsActionFilterAttribute"/> to request telemetry.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddClaimsTelemetry(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return AddClaimsTelemetry(
            services,
            new CustomAdditionalClaimsTelemetryProvider(_ => []));
    }

    /// <summary>
    /// Adds the user id, roles and claims captured by <see cref="LogClaimsActionFilterAttribute"/>, plus claims from
    /// <paramref name="additionalClaimsTelemetryProvider"/>, to request telemetry.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="additionalClaimsTelemetryProvider">Additional claims telemetry provider.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddClaimsTelemetry(
        this IServiceCollection services,
        IAdditionalClaimsTelemetryProvider additionalClaimsTelemetryProvider)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton(additionalClaimsTelemetryProvider);

        return services.AddRequestEnrichment(options => options.Claims = true);
    }

    /// <summary>
    /// Determines if there is a connection string available from the configuration providers.
    /// </summary>
    private static bool HasConnectionString(
        IConfiguration configuration,
        Action<ApplicationInsightsServiceOptions>? configureOptions)
    {
        if (!string.IsNullOrWhiteSpace(configuration[ConnectionStringEnvironmentVariable]) ||
            !string.IsNullOrWhiteSpace(configuration[ConnectionStringConfigurationKey]) ||
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable)))
        {
            return true;
        }

        if (configureOptions == null)
        {
            return false;
        }

        var options = new ApplicationInsightsServiceOptions();
        configureOptions(options);

        return !string.IsNullOrWhiteSpace(options.ConnectionString);
    }
}
