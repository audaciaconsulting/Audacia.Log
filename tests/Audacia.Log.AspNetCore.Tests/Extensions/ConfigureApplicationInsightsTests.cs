using Audacia.Log.AspNetCore.Extensions;
using Audacia.Log.AspNetCore.Telemetry;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.AspNetCore.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Audacia.Log.AspNetCore.Tests.Extensions;

[NonParallelizable]
public class ConfigureApplicationInsightsTests
{
    private const string ConnectionString = "InstrumentationKey=00000000-0000-0000-0000-000000000000";

    private const string EnvironmentVariable = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    /// <summary>
    /// A connection string in <c>ApplicationInsights:ConnectionString</c> registers Application Insights.
    /// </summary>
    [Test]
    public void ConnectionStringInConfiguration_RegistersApplicationInsights()
    {
        // Arrange
        var settings = new Dictionary<string, string?> { ["ApplicationInsights:ConnectionString"] = ConnectionString };

        // Act
        var services = Configure(settings);

        // Assert
        AssertRegistered(services);
    }

    /// <summary>
    /// A connection string in the environment variable's configuration key registers Application Insights.
    /// </summary>
    [Test]
    public void ConnectionStringInEnvironmentVariableKey_RegistersApplicationInsights()
    {
        // Arrange
        var settings = new Dictionary<string, string?> { [EnvironmentVariable] = ConnectionString };

        // Act
        var services = Configure(settings);

        // Assert
        AssertRegistered(services);
    }

    /// <summary>
    /// A connection string in the process environment registers Application Insights.
    /// </summary>
    [Test]
    public void ConnectionStringInProcessEnvironment_RegistersApplicationInsights()
    {
        // Arrange
        var original = Environment.GetEnvironmentVariable(EnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(EnvironmentVariable, ConnectionString);

            // Act
            var services = Configure([]);

            // Assert
            AssertRegistered(services);
        }
        finally
        {
            Environment.SetEnvironmentVariable(EnvironmentVariable, original);
        }
    }

    /// <summary>
    /// A connection string set in the options callback registers Application Insights.
    /// </summary>
    [Test]
    public void ConnectionStringInOptionsCallback_RegistersApplicationInsights()
    {
        // Arrange
        static void ConfigureOptions(ApplicationInsightsServiceOptions options)
        {
            options.ConnectionString = ConnectionString;
        }

        // Act
        var services = Configure([], ConfigureOptions);

        // Assert
        AssertRegistered(services);
    }

    /// <summary>
    /// Without a connection string, Application Insights is skipped and the warning is registered.
    /// </summary>
    [Test]
    public void NoConnectionString_SkipsApplicationInsightsAndRegistersWarning()
    {
        // Arrange
        Dictionary<string, string?> settings = [];

        // Act
        var services = Configure(settings);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(TelemetryClient)), Is.False);
            Assert.That(services.Any(descriptor => descriptor.ImplementationType == typeof(ApplicationInsightsDisabledWarning)), Is.True);
        });
    }

    private static ServiceCollection Configure(
        Dictionary<string, string?> settings,
        Action<ApplicationInsightsServiceOptions>? configureOptions = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();

        services.ConfigureApplicationInsights(configuration, configureOptions);

        return services;
    }

    private static void AssertRegistered(ServiceCollection services)
    {
        Assert.Multiple(() =>
        {
            Assert.That(services.Any(descriptor => descriptor.ServiceType == typeof(TelemetryClient)), Is.True);
            Assert.That(
                services.Any(descriptor => descriptor.ServiceType == typeof(IHostedService) &&
                                           descriptor.ImplementationType == typeof(ApplicationInsightsDisabledWarning)),
                Is.False);
        });
    }
}
