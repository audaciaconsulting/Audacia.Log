using System.Diagnostics;
using System.Text;
using Audacia.Log.AspNetCore.Configuration;
using Audacia.Log.AspNetCore.Constants;
using Audacia.Log.AspNetCore.Telemetry;
using Microsoft.Extensions.Options;

namespace Audacia.Log.AspNetCore.Tests.Telemetry;

public class DependencyTelemetryEnricherTests
{
    private const string Json = """{ "city": "Leeds", "password": "secret-password", "apiSecret": "abc123" }""";

    /// <summary>
    /// JSON request and response bodies are logged with sensitive and excluded fields redacted.
    /// </summary>
    [Test]
    public void JsonBodies_AddsRedactedRequestAndResponseBodies()
    {
        // Arrange
        var config = new LogDependencyFilterConfig { ExcludeArguments = ["secret"] };

        // Act
        using var activity = Enrich(config, Json, Json);

        // Assert
        var requestBody = activity.GetTagItem(TelemetryPropertyNames.RequestBody) as string;
        var responseBody = activity.GetTagItem(TelemetryPropertyNames.ResponseBody) as string;
        Assert.Multiple(() =>
        {
            Assert.That(requestBody, Does.Contain("Leeds").And.Not.Contain("secret-password").And.Not.Contain("abc123"));
            Assert.That(responseBody, Does.Contain("Leeds").And.Not.Contain("secret-password").And.Not.Contain("abc123"));
        });
    }

    /// <summary>
    /// Each item in a JSON array is redacted.
    /// </summary>
    [Test]
    public void JsonArrayBody_RedactsEachItem()
    {
        // Arrange
        var config = new LogDependencyFilterConfig();
        var responseBody = $"[{Json}, {Json}]";

        // Act
        using var activity = Enrich(config, requestBody: null, responseBody);

        // Assert
        Assert.That(activity.GetTagItem(TelemetryPropertyNames.ResponseBody) as string, Does.Contain("Leeds").And.Not.Contain("secret-password"));
    }

    /// <summary>
    /// Empty bodies add no tags.
    /// </summary>
    [Test]
    public void EmptyBodies_AddsNoTags()
    {
        // Arrange
        var config = new LogDependencyFilterConfig();

        // Act
        using var activity = Enrich(config, requestBody: null, responseBody: string.Empty);

        // Assert
        Assert.That(activity.TagObjects, Is.Empty);
    }

    /// <summary>
    /// A non-JSON response body is skipped without affecting the request body.
    /// </summary>
    [Test]
    public void NonJsonResponseBody_StillAddsRequestBody()
    {
        // Arrange
        var config = new LogDependencyFilterConfig();

        // Act
        using var activity = Enrich(config, Json, "<html></html>");

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.RequestBody), Is.Not.Null);
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.ResponseBody), Is.Null);
        });
    }

    /// <summary>
    /// <see cref="LogDependencyFilterConfig.DisableHttpTracking"/> adds no tags.
    /// </summary>
    [Test]
    public void DisableHttpTracking_AddsNoTags()
    {
        // Arrange
        var config = new LogDependencyFilterConfig { DisableHttpTracking = true };

        // Act
        using var activity = Enrich(config, Json, Json);

        // Assert
        Assert.That(activity.TagObjects, Is.Empty);
    }

    /// <summary>
    /// <see cref="LogDependencyFilterConfig.DisableHttpRequestBody"/> omits only the request body.
    /// </summary>
    [Test]
    public void DisableHttpRequestBody_AddsOnlyResponseBody()
    {
        // Arrange
        var config = new LogDependencyFilterConfig { DisableHttpRequestBody = true };

        // Act
        using var activity = Enrich(config, Json, Json);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.RequestBody), Is.Null);
            Assert.That(activity.GetTagItem(TelemetryPropertyNames.ResponseBody), Is.Not.Null);
        });
    }

    private static Activity Enrich(LogDependencyFilterConfig config, string? requestBody, string responseBody)
    {
        var enricher = new DependencyTelemetryEnricher(Options.Create(config));
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://example.com");
        if (requestBody != null)
        {
            request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");
        }

        using var response = new HttpResponseMessage();
        response.RequestMessage = request;
        response.Content = new StringContent(responseBody);

        var activity = new Activity("dependency");
        enricher.Enrich(activity, response);

        return activity;
    }
}
