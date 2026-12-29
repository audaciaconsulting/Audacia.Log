using System.Security.Claims;
using System.Text.Json;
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
        Claim[] claims = [new("name", "jane"), new("client_id", "test-client")];

        // Act
        var loggedClaims = await GetLoggedClaimsAsync("client_id", claims).ConfigureAwait(false);

        // Assert
        Assert.That(loggedClaims, Is.EqualTo("""{"client_id":"test-client"}"""));
    }

    /// <summary>
    /// Claim types are matched case-insensitively.
    /// </summary>
    [Test]
    public async Task IncludeClaims_MatchesCaseInsensitivelyAsync()
    {
        // Arrange
        Claim[] claims = [new("client_id", "test-client")];

        // Act
        var loggedClaims = await GetLoggedClaimsAsync("CLIENT_ID", claims).ConfigureAwait(false);

        // Assert
        Assert.That(loggedClaims, Is.EqualTo("""{"client_id":"test-client"}"""));
    }

    /// <summary>
    /// Repeated claims of an included type are combined into one value.
    /// </summary>
    [Test]
    public async Task IncludeClaims_CombinesRepeatedClaimTypesAsync()
    {
        // Arrange
        Claim[] claims = [new("aud", "api-one"), new("aud", "api-two")];

        // Act
        var loggedClaims = await GetLoggedClaimsAsync("aud", claims).ConfigureAwait(false);

        // Assert
        Assert.That(loggedClaims, Is.EqualTo("""{"aud":"api-one, api-two"}"""));
    }

    /// <summary>
    /// Claim values are JSON-encoded, so they cannot add properties.
    /// </summary>
    [Test]
    public async Task IncludeClaims_EncodesClaimValuesAsync()
    {
        // Arrange
        const string maliciousValue = "x\", \"UserId\": \"admin\\";
        Claim[] claims = [new("client_id", maliciousValue)];

        // Act
        var loggedClaims = await GetLoggedClaimsAsync("client_id", claims).ConfigureAwait(false);

        // Assert
        using var document = JsonDocument.Parse(loggedClaims!);
        using var enumerator = document.RootElement.EnumerateObject();
        var properties = enumerator.ToList();
        Assert.That(properties, Has.Count.EqualTo(1));
        Assert.That(properties[0].Value.GetString(), Is.EqualTo(maliciousValue));
    }

    /// <summary>
    /// The user's name no longer matches, so their claims are not all logged under it.
    /// </summary>
    [Test]
    public async Task IncludeClaims_DoesNotMatchOnIdentityNameAsync()
    {
        // Arrange
        Claim[] claims = [new("name", "jane"), new("client_id", "test-client")];

        // Act
        var loggedClaims = await GetLoggedClaimsAsync("jane", claims).ConfigureAwait(false);

        // Assert
        Assert.That(loggedClaims, Is.Null);
    }

    /// <summary>
    /// No claims are logged when nothing matches.
    /// </summary>
    [Test]
    public async Task IncludeClaims_NoMatch_LogsNoClaimsAsync()
    {
        // Arrange
        Claim[] claims = [new("client_id", "test-client")];

        // Act
        var loggedClaims = await GetLoggedClaimsAsync("unknown", claims).ConfigureAwait(false);

        // Assert
        Assert.That(loggedClaims, Is.Null);
    }

    private static async Task<string?> GetLoggedClaimsAsync(string includeClaim, Claim[] claims)
    {
        var config = Options.Create(new LogActionFilterConfig { IncludeClaims = [includeClaim] });
        var filter = new LogClaimsActionFilterAttribute(config);

        var identity = new ClaimsIdentity(claims, "TestAuthType", "name", "role");
        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        var context = new ActionExecutingContext(
            new ActionContext(httpContext, new RouteData(), new ActionDescriptor { FilterDescriptors = [] }, new ModelStateDictionary()),
            [],
            new Dictionary<string, object?>(),
            Mock.Of<Controller>());

        await filter.OnActionExecutionAsync(
            context,
            () => Task.FromResult(new ActionExecutedContext(context, [], Mock.Of<Controller>()))).ConfigureAwait(false);

        return httpContext.Items.TryGetValue(HttpContextItemKeys.ActionClaims, out var loggedClaims) ? loggedClaims as string : null;
    }
}
