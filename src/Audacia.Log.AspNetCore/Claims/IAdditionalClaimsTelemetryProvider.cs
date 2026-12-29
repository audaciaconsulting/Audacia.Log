using System.Collections.Generic;
using System.Security.Claims;

namespace Audacia.Log.AspNetCore.Claims;

/// <summary>
/// Provides additional claim-derived values for request telemetry.
/// </summary>
public interface IAdditionalClaimsTelemetryProvider
{
    /// <summary>
    /// Gets additional claims.
    /// </summary>
    /// <param name="claims">User claims <see cref="Claim"/> collection.</param>
    /// <returns>Values to add, keyed by <see cref="ClaimsData.Type"/>.</returns>
    List<ClaimsData> GetClaims(IEnumerable<Claim> claims);
}