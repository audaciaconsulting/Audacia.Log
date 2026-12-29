using System.Diagnostics.CodeAnalysis;

namespace Audacia.Log.AspNetCore.Telemetry;

/// <summary>
/// Which request telemetry enrichments are enabled.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by the options framework.")]
internal sealed class RequestEnrichmentOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether user id, roles and claims are added.
    /// </summary>
    public bool Claims { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether action arguments are added.
    /// </summary>
    public bool RequestBody { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the response body is added.
    /// </summary>
    public bool ResponseBody { get; set; }
}
