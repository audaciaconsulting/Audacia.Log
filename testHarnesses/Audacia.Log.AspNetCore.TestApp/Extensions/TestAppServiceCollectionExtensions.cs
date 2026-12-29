using Audacia.Log.AspNetCore.Attributes;
using Audacia.Log.AspNetCore.Extensions;
using Audacia.Log.AspNetCore.TestApp.Authentication;
using Audacia.Log.AspNetCore.TestApp.Controllers;
using Microsoft.AspNetCore.Authentication;

namespace Audacia.Log.AspNetCore.TestApp.Extensions;

/// <summary>
/// Service registration for the test app.
/// </summary>
internal static class TestAppServiceCollectionExtensions
{
    /// <summary>
    /// Registers every <c>Audacia.Log.AspNetCore</c> feature plus the test app's own services.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddTestApp(this IServiceCollection services, IConfiguration configuration)
    {
        return services
            .AddAudaciaLogging(configuration)
            .AddFakeAuthentication()
            .AddDownstreamClient(configuration)
            .AddLoggedControllers();
    }

    private static IServiceCollection AddAudaciaLogging(this IServiceCollection services, IConfiguration configuration)
    {
        return services
            .ConfigureApplicationInsights(configuration)
            .ConfigureActionContentLogging(configuration)
            .AddClaimsTelemetry()
            .AddActionRequestBodyTelemetry()
            .AddActionResponseBodyTelemetry()
            .ConfigureDependencyBodyContentLogging(configuration)
            .AddDependencyBodyTelemetry();
    }

    private static IServiceCollection AddFakeAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(FakeAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, FakeAuthenticationHandler>(FakeAuthenticationHandler.SchemeName, null);

        return services.AddAuthorization();
    }

    private static IServiceCollection AddDownstreamClient(this IServiceCollection services, IConfiguration configuration)
    {
        var baseUrl = configuration["Downstream:BaseUrl"] ?? "http://localhost:5080/";
        services.AddHttpClient(TestController.DownstreamClientName, client => client.BaseAddress = new Uri(baseUrl));

        return services;
    }

    private static IServiceCollection AddLoggedControllers(this IServiceCollection services)
    {
        services.AddControllers(options =>
        {
            options.Filters.Add<LogClaimsActionFilterAttribute>();
            options.Filters.Add<LogRequestBodyActionFilterAttribute>();
            options.Filters.Add<LogResponseBodyActionFilterAttribute>();
        });

        return services;
    }
}
