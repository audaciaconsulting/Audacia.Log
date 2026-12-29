namespace Audacia.Log.AspNetCore.Constants;

/// <summary>
/// Names of the custom properties added to telemetry.
/// </summary>
public static class TelemetryPropertyNames
{
    /// <summary>
    /// Id of the user performing a request.
    /// </summary>
    public const string UserId = "UserId";

    /// <summary>
    /// Roles of the user performing a request.
    /// </summary>
    public const string UserRoles = "UserRoles";

    /// <summary>
    /// Included claims of the user performing a request.
    /// </summary>
    public const string UserClaims = "UserClaims";

    /// <summary>
    /// Redacted action arguments of a request.
    /// </summary>
    public const string Arguments = "Arguments";

    /// <summary>
    /// Redacted body of an HTTP dependency request.
    /// </summary>
    public const string RequestBody = "RequestBody";

    /// <summary>
    /// Redacted body of a request's response, or of an HTTP dependency response.
    /// </summary>
    public const string ResponseBody = "ResponseBody";
}
