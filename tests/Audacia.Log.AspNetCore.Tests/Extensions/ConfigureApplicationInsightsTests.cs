using Audacia.Log.AspNetCore.Extensions;
using Audacia.Log.AspNetCore.Telemetry;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.AspNetCore.Extensions;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Audacia.Log.AspNetCore.Tests.Extensions;

[NonParallelizable]
public class ConfigureApplicationInsightsTests
{
    private const string ConnectionString = "InstrumentationKey=00000000-0000-0000-0000-000000000000";

    private const string EnvironmentVariable = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    /// <summary>
    /// A connection string in <c>ApplicationInsights:ConnectionString</c> enables Application Insights.
    /// </summary>
    [Test]
    public void ConnectionStringInConfiguration_EnablesApplicationInsights()
    {
        // Arrange
        var settings = new Dictionary<string, string?> { ["ApplicationInsights:ConnectionString"] = ConnectionString };

        // Act
        var services = Configure(settings);

        // Assert
        AssertEnabled(services);
    }

    /// <summary>
    /// A connection string in the environment variable's configuration key enables Application Insights.
    /// </summary>
    [Test]
    public void ConnectionStringInEnvironmentVariableKey_EnablesApplicationInsights()
    {
        // Arrange
        var settings = new Dictionary<string, string?> { [EnvironmentVariable] = ConnectionString };

        // Act
        var services = Configure(settings);

        // Assert
        AssertEnabled(services);
    }

    /// <summary>
    /// A connection string in the process environment enables Application Insights.
    /// </summary>
    [Test]
    public void ConnectionStringInProcessEnvironment_EnablesApplicationInsights()
    {
        // Arrange
        var original = Environment.GetEnvironmentVariable(EnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(EnvironmentVariable, ConnectionString);

            // Act
            var services = Configure([]);

            // Assert
            AssertEnabled(services);
        }
        finally
        {
            Environment.SetEnvironmentVariable(EnvironmentVariable, original);
        }
    }

    /// <summary>
    /// A connection string set in the options callback enables Application Insights.
    /// </summary>
    [Test]
    public void ConnectionStringInOptionsCallback_EnablesApplicationInsights()
    {
        // Arrange
        static void ConfigureOptions(ApplicationInsightsServiceOptions options)
        {
            options.ConnectionString = ConnectionString;
        }

        // Act
        var services = Configure([], ConfigureOptions);

        // Assert
        AssertEnabled(services);
    }

    /// <summary>
    /// The options callback runs once, and its changes are applied on top of configuration.
    /// </summary>
    [Test]
    public void OptionsCallback_RunsOnceAndKeepsConfiguration()
    {
        // Arrange
        var calls = 0;
        var settings = new Dictionary<string, string?>
        {
            ["ApplicationInsights:ConnectionString"] = ConnectionString,
            ["ApplicationInsights:SamplingRatio"] = "0.5"
        };

        void ConfigureOptions(ApplicationInsightsServiceOptions options)
        {
            calls++;
            options.EnableQuickPulseMetricStream = false;
        }

        // Act
        using var provider = Configure(settings, ConfigureOptions).BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ApplicationInsightsServiceOptions>>().Value;

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(options.ConnectionString, Is.EqualTo(ConnectionString));
            Assert.That(options.SamplingRatio, Is.EqualTo(0.5f));
            Assert.That(options.EnableQuickPulseMetricStream, Is.False);
        });
    }

    /// <summary>
    /// Without a connection string, a <see cref="TelemetryClient"/> that sends nothing is registered and the warning is logged.
    /// </summary>
    [Test]
    public void NoConnectionString_RegistersDisabledTelemetryClientAndWarning()
    {
        // Arrange
        Dictionary<string, string?> settings = [];

        // Act
        var services = Configure(settings);

        // Assert
        using var provider = services.BuildServiceProvider();
        var telemetryClient = provider.GetRequiredService<TelemetryClient>();
        Assert.Multiple(() =>
        {
            Assert.That(provider.GetRequiredService<TelemetryConfiguration>().DisableTelemetry, Is.True);
            Assert.That(() => telemetryClient.TrackEvent("event"), Throws.Nothing);
            Assert.That(services.Any(descriptor => descriptor.ImplementationType == typeof(ApplicationInsightsDisabledWarning)), Is.True);
        });
    }

    private static ServiceCollection Configure(
        Dictionary<string, string?> settings,
        Action<ApplicationInsightsServiceOptions>? configureOptions = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);

        services.ConfigureApplicationInsights(configuration, configureOptions);

        return services;
    }

    private static void AssertEnabled(ServiceCollection services)
    {
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ApplicationInsightsServiceOptions>>().Value;

        Assert.Multiple(() =>
        {
            Assert.That(options.ConnectionString, Is.EqualTo(ConnectionString));
            Assert.That(services.Any(descriptor => descriptor.ImplementationType == typeof(ApplicationInsightsDisabledWarning)), Is.False);
        });
    }
}
