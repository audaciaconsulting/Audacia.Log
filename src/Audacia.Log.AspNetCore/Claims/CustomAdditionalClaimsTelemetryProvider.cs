using System;
using System.Collections.Generic;
using System.Security.Claims;

namespace Audacia.Log.AspNetCore.Claims;

/// <summary>
/// Implements <see cref="IAdditionalClaimsTelemetryProvider"/> to get additional claims.
/// </summary>
/// <param name="claimsGetter">Claims getter.</param>
public class CustomAdditionalClaimsTelemetryProvider(Func<IEnumerable<Claim>, List<ClaimsData>> claimsGetter) : IAdditionalClaimsTelemetryProvider
{
    /// <summary>
    /// Gets additional claims.
    /// </summary>
    /// <param name="claims">User claims <see cref="Claim"/> collection.</param>
    /// <returns>List of <see cref="ClaimsData"/>.</returns>
    public List<ClaimsData> GetClaims(IEnumerable<Claim> claims)
    {
        return claimsGetter(claims);
    }
}
