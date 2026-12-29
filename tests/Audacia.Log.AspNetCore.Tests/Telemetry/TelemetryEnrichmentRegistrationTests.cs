using System.Diagnostics;
using System.Net.Http.Json;
using Audacia.Log.AspNetCore.Constants;
using Audacia.Log.AspNetCore.Extensions;
using Audacia.Log.AspNetCore.Telemetry;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenTelemetry.Instrumentation.AspNetCore;
using OpenTelemetry.Instrumentation.Http;

namespace Audacia.Log.AspNetCore.Tests.Telemetry;

public class TelemetryEnrichmentRegistrationTests
{
    /// <summary>
    /// All request enrichments share one hook, chained after an existing one.
    /// </summary>
    [Test]
    public void AllRequestEnrichments_RegisterOneHookChainedAfterExistingHook()
    {
        // Arrange
        var existingHookCalled = false;
        var services = new ServiceCollection();
        services.Configure<AspNetCoreTraceInstrumentationOptions>(options =>
            options.EnrichWithHttpResponse = (_, _) => existingHookCalled = true);

        // Act
        services.AddClaimsTelemetry().AddActionRequestBodyTelemetry().AddActionResponseBodyTelemetry();

        using var activity = EnrichRequest(services);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(existingHookCalled, Is.True);
            Assert.That(services.Count(descriptor => descriptor.ServiceType == typeof(RequestTelemetryEnricher)), Is.EqualTo(1));
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.UserId), Is.EqualTo("user"));
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.Arguments), Is.EqualTo("arguments"));
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.ResponseBody), Is.EqualTo("response"));
        });
    }

    /// <summary>
    /// Only the enabled enrichment adds tags.
    /// </summary>
    [Test]
    public void ResponseBodyEnrichmentOnly_AddsOnlyResponseBody()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddActionResponseBodyTelemetry();

        using var activity = EnrichRequest(services);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.UserId), Is.Null);
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.Arguments), Is.Null);
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.ResponseBody), Is.EqualTo("response"));
        });
    }

    /// <summary>
    /// Dependency enrichment is registered once, chained after an existing hook.
    /// </summary>
    [Test]
    public void DependencyEnrichment_ChainsAfterExistingHook()
    {
        // Arrange
        var existingHookCalled = false;
        var services = new ServiceCollection();
        services.Configure<HttpClientTraceInstrumentationOptions>(options =>
            options.EnrichWithHttpResponseMessage = (_, _) => existingHookCalled = true);
        using var activity = new Activity("dependency");
        using var response = new HttpResponseMessage { Content = JsonContent.Create(new { City = "Leeds" }) };

        // Act
        services.AddDependencyBodyTelemetry().AddDependencyBodyTelemetry();
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<HttpClientTraceInstrumentationOptions>>().CurrentValue;
        options.EnrichWithHttpResponseMessage!(activity, response);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(existingHookCalled, Is.True);
            Assert.That(services.Count(descriptor => descriptor.ServiceType == typeof(DependencyTelemetryEnricher)), Is.EqualTo(1));
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.ResponseBody) as string, Does.Contain("Leeds"));
        });
    }

    private static Activity EnrichRequest(ServiceCollection services)
    {
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<AspNetCoreTraceInstrumentationOptions>>().CurrentValue;

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Items[HttpContextItemKeys.ActionUserId] = "user";
        httpContext.Items[HttpContextItemKeys.ActionArguments] = "arguments";
        httpContext.Items[HttpContextItemKeys.ActionResponseBody] = "response";

        var activity = new Activity("request");
        options.EnrichWithHttpResponse!(activity, httpContext.Response);

        return activity;
    }
}
