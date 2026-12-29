using System.Security.Claims;
using Audacia.Log.AspNetCore.Configuration;
using Audacia.Log.AspNetCore.Telemetry;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Moq;

namespace Audacia.Log.AspNetCore.Tests.Attributes;

public class IncludeClaimsTests
{
    /// <summary>
    /// A claim is included when its type matches.
    /// </summary>
    [Test]
    public async Task IncludeClaims_MatchesOnClaimTypeAsync()
    {
        // Arrange
        const string includeClaim = "client_id";

        // Act
        var claims = await GetLoggedClaimsAsync(includeClaim).ConfigureAwait(false);

        // Assert
        Assert.That(claims, Is.EqualTo("{ \"client_id\": \"test-client\" }"));
    }

    /// <summary>
    /// Claims are included when the identity name matches, as in 4.x.
    /// </summary>
    [Test]
    public async Task IncludeClaims_MatchesOnIdentityNameForBackwardsCompatibilityAsync()
    {
        // Arrange
        const string includeClaim = "jane";

        // Act
        var claims = await GetLoggedClaimsAsync(includeClaim).ConfigureAwait(false);

        // Assert
        Assert.That(claims, Does.Contain("\"jane\": \"test-client\""));
    }

    /// <summary>
    /// No claims are logged when nothing matches.
    /// </summary>
    [Test]
    public async Task IncludeClaims_NoMatch_LogsNoClaimsAsync()
    {
        // Arrange
        const string includeClaim = "unknown";

        // Act
        var claims = await GetLoggedClaimsAsync(includeClaim).ConfigureAwait(false);

        // Assert
        Assert.That(claims, Is.Null);
    }

    private static async Task<object?> GetLoggedClaimsAsync(string includeClaim)
    {
        var config = Options.Create(new LogActionFilterConfig { IncludeClaims = [includeClaim] });
        var filter = new LogClaimsActionFilterAttribute(config);

        var identity = new ClaimsIdentity(
            [new Claim("name", "jane"), new Claim("client_id", "test-client")],
            "TestAuthType",
            "name",
            "role");
        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        var context = new ActionExecutingContext(
            new ActionContext(httpContext, new RouteData(), new ActionDescriptor { FilterDescriptors = [] }, new ModelStateDictionary()),
            [],
            new Dictionary<string, object?>(),
            Mock.Of<Controller>());

        await filter.OnActionExecutionAsync(
            context,
            () => Task.FromResult(new ActionExecutedContext(context, [], Mock.Of<Controller>()))).ConfigureAwait(false);

        return httpContext.Items.TryGetValue(HttpContextItemKeys.ActionClaims, out var claims) ? claims : null;
    }
}
