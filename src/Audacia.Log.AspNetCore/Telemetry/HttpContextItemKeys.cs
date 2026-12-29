namespace Audacia.Log.AspNetCore.Telemetry;

/// <summary>
/// <see cref="Microsoft.AspNetCore.Http.HttpContext.Items"/> keys used to pass data from the action filters to telemetry.
/// </summary>
internal static class HttpContextItemKeys
{
    /// <summary>
    /// Included user claims.
    /// </summary>
    public const string ActionClaims = "ActionClaims";

    /// <summary>
    /// User id.
    /// </summary>
    public const string ActionUserId = "ActionUserId";

    /// <summary>
    /// User roles.
    /// </summary>
    public const string ActionUserRoles = "ActionUserRoles";

    /// <summary>
    /// Redacted action arguments.
    /// </summary>
    public const string ActionArguments = "ActionArguments";

    /// <summary>
    /// Redacted action response body.
    /// </summary>
    public const string ActionResponseBody = "ActionResponseBody";
}
