using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using Audacia.Log.AspNetCore.Configuration;
using Audacia.Log.AspNetCore.Constants;
using Audacia.Log.AspNetCore.Redaction;
using Microsoft.Extensions.Options;

namespace Audacia.Log.AspNetCore.Telemetry;

/// <summary>
/// Adds redacted request and response bodies to HTTP dependency telemetry.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by dependency injection.")]
internal sealed class DependencyTelemetryEnricher
{
    private readonly LogDependencyFilterConfig _config;

    private readonly int _maxDepth = 32;

    private readonly List<string> _excludeProperties =
    [
        "username",
        "password",
        "access_token",
        "email",
        "token",
        "bearer",
        "name",
        "firstname",
        "lastname",
        "phonenumber",
        "dateofbirth"
    ];

    /// <summary>
    /// Initializes a new instance of the <see cref="DependencyTelemetryEnricher"/> class.
    /// </summary>
    /// <param name="options">Dependency filter configuration.</param>
    public DependencyTelemetryEnricher(IOptions<LogDependencyFilterConfig> options)
    {
        _config = options.Value;

        if (_config.MaxDepth > 0)
        {
            _maxDepth = _config.MaxDepth;
        }

        _excludeProperties.AddRange(_config.ExcludeArguments
            .Where(argument => !_excludeProperties.Contains(argument, System.StringComparer.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Enriches the dependency activity.
    /// </summary>
    /// <param name="activity">Dependency activity.</param>
    /// <param name="response">Response of the dependency call.</param>
    public void Enrich(Activity activity, HttpResponseMessage response)
    {
        if (_config.DisableHttpTracking)
        {
            return;
        }

        if (!_config.DisableHttpResponseBody)
        {
            AddBody(activity, TelemetryPropertyNames.ResponseBody, response.Content);
        }

        if (!_config.DisableHttpRequestBody)
        {
            AddBody(activity, TelemetryPropertyNames.RequestBody, response.RequestMessage?.Content);
        }
    }

    [SuppressMessage("Usage", "VSTHRD002:Avoid problematic synchronous waits", Justification = "Enrichment callbacks are synchronous and cannot be awaited.")]
    private void AddBody(Activity activity, string tagName, HttpContent? content)
    {
        if (content == null)
        {
            return;
        }

        var body = content.ReadAsStringAsync().GetAwaiter().GetResult();

        if (TryRedact(body, out var redactedBody))
        {
            activity.SetTag(tagName, JsonSerializer.Serialize(redactedBody));
        }
    }

    private bool TryRedact(string body, [NotNullWhen(true)] out RedactionDictionary? redactedBody)
    {
        redactedBody = null;

        // Empty or non-JSON bodies are not captured.
        if (string.IsNullOrWhiteSpace(body) || !TryDeserialize(body, out var bodyObject))
        {
            return false;
        }

        var bodyDictionary = new Dictionary<string, object?> { { "Value", bodyObject } };
        redactedBody = new RedactionDictionary(bodyDictionary, _maxDepth, _excludeProperties);

        return true;
    }

    private static bool TryDeserialize(string body, [NotNullWhen(true)] out object? bodyObject)
    {
        try
        {
            bodyObject = JsonSerializer.Deserialize<object>(body);
        }
        catch (JsonException)
        {
            bodyObject = null;
        }

        return bodyObject != null;
    }
}
