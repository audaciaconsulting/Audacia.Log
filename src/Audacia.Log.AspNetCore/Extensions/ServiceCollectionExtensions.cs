using System;
using System.Linq;
using Audacia.Log.AspNetCore.Attributes;
using Audacia.Log.AspNetCore.Claims;
using Audacia.Log.AspNetCore.Configuration;
using Audacia.Log.AspNetCore.Telemetry;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.AspNetCore.Extensions;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Audacia.Log.AspNetCore.Extensions;

/// <summary>Extension methods for configuring logging services for an ASP.NET Core application.</summary>
public static class ServiceCollectionExtensions
{
    private const string ConnectionStringEnvironmentVariable = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    private const string ConnectionStringConfigurationKey = "ApplicationInsights:ConnectionString";

    private const string ApplicationInsightsSection = "ApplicationInsights";

    private const string ApplicationVersionConfigurationKey = "version";

    /// <summary>
    /// Configures Application Insights using the <c>ApplicationInsights</c> configuration section, then the optional <paramref name="configureOptions"/>.
    /// When no connection string is configured, a <see cref="TelemetryClient"/> that sends nothing is registered instead and a warning is logged at startup.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration.</param>
    /// <param name="configureOptions">Optionally configures Application Insights options. Called once.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="configuration"/> is <see langword="null"/>.</exception>
    /// <returns>The service collection.</returns>
    public static IServiceCollection ConfigureApplicationInsights(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<ApplicationInsightsServiceOptions>? configureOptions = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var options = CreateOptions(configuration);
        configureOptions?.Invoke(options);

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return AddDisabledTelemetry(services);
        }

        return services.AddApplicationInsightsTelemetry(options);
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
    /// Binds options from configuration as the SDK does, because the SDK copies every property from this instance onto its own options.
    /// </summary>
    private static ApplicationInsightsServiceOptions CreateOptions(IConfiguration configuration)
    {
        var options = new ApplicationInsightsServiceOptions();
        configuration.GetSection(ApplicationInsightsSection).Bind(options);

        var connectionString = new[]
        {
            configuration[ConnectionStringEnvironmentVariable],
            configuration[ConnectionStringConfigurationKey],
            Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable)
        }.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        if (connectionString != null)
        {
            options.ConnectionString = connectionString;
        }

        var version = configuration[ApplicationVersionConfigurationKey];
        if (!string.IsNullOrWhiteSpace(version))
        {
            options.ApplicationVersion = version;
        }

        return options;
    }

    private static IServiceCollection AddDisabledTelemetry(IServiceCollection services)
    {
        services.TryAddSingleton(_ => new TelemetryConfiguration { DisableTelemetry = true });
        services.TryAddSingleton(provider => new TelemetryClient(provider.GetRequiredService<TelemetryConfiguration>()));
        services.AddHostedService<ApplicationInsightsDisabledWarning>();

        return services;
    }
}
