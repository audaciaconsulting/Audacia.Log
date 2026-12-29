using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Audacia.Log.AspNetCore.Claims;
using Audacia.Log.AspNetCore.Constants;
using Audacia.Log.AspNetCore.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Audacia.Log.AspNetCore.Telemetry;

/// <summary>
/// Adds data captured by the action filters to request telemetry.
/// </summary>
/// <param name="options">Enabled enrichments.</param>
/// <param name="additionalClaimsTelemetryProvider">Optional provider of additional claims.</param>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by dependency injection.")]
internal sealed class RequestTelemetryEnricher(
    IOptions<RequestEnrichmentOptions> options,
    IAdditionalClaimsTelemetryProvider? additionalClaimsTelemetryProvider = null)
{
    /// <summary>
    /// Enriches the request activity.
    /// </summary>
    /// <param name="activity">Request activity.</param>
    /// <param name="response">Response of the request.</param>
    public void Enrich(Activity activity, HttpResponse response)
    {
        var httpContext = response.HttpContext;
        var enabled = options.Value;

        if (enabled.Claims)
        {
            AddClaims(activity, httpContext);
        }

        if (enabled.RequestBody && httpContext.HasFormData())
        {
            TrySetTag(activity, httpContext, TelemetryPropertyNames.Arguments, HttpContextItemKeys.ActionArguments);
        }

        if (enabled.ResponseBody)
        {
            TrySetTag(activity, httpContext, TelemetryPropertyNames.ResponseBody, HttpContextItemKeys.ActionResponseBody);
        }
    }

    private void AddClaims(Activity activity, HttpContext httpContext)
    {
        TrySetTag(activity, httpContext, TelemetryPropertyNames.UserId, HttpContextItemKeys.ActionUserId);
        TrySetTag(activity, httpContext, TelemetryPropertyNames.UserRoles, HttpContextItemKeys.ActionUserRoles);
        TrySetTag(activity, httpContext, TelemetryPropertyNames.UserClaims, HttpContextItemKeys.ActionClaims);

        if (additionalClaimsTelemetryProvider == null)
        {
            return;
        }

        foreach (var claimsData in additionalClaimsTelemetryProvider.GetClaims(httpContext.User.Claims))
        {
            activity.SetTag(claimsData.Type, claimsData.Data);
        }
    }

    private static void TrySetTag(Activity activity, HttpContext httpContext, string tagName, string itemKey)
    {
        if (httpContext.Items.TryGetValue(itemKey, out var value) && value != null)
        {
            activity.SetTag(tagName, value.ToString());
        }
    }
}
