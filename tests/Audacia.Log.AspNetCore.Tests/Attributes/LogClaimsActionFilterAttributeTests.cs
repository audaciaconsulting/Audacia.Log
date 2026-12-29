using System.Security.Claims;
using Audacia.Log.AspNetCore.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Moq;
using ClaimTypes = Audacia.Log.AspNetCore.Claims.ClaimTypes;

namespace Audacia.Log.AspNetCore.Tests.Attributes;

public class LogClaimsActionFilterAttributeTests
{
    private readonly string _userId = Guid.NewGuid().ToString();

    private readonly string _role = "admin";

    /// <summary>
    /// Default claim types populate the user ID and roles.
    /// </summary>
    [Test]
    public async Task WhenUsingLogClaimsActionFilterItAddsUserIdAndRoleToHttpContextItemsAsync()
    {
        // Arrange
        IOptions<LogActionFilterConfig> config = Options.Create(new LogActionFilterConfig());

        var filterAttribute = new LogClaimsActionFilterAttribute(config);

        var context = GetExecutingContext(ClaimTypes.Sub, ClaimTypes.Role);

        Task<ActionExecutedContext> NextAsync()
        {
            var actionExecutedContext = new ActionExecutedContext(context, [], Mock.Of<Controller>());
            return Task.FromResult(actionExecutedContext);
        }

        Assert.That(context.HttpContext.Items, Has.Count.EqualTo(0));

        // Act
        await filterAttribute.OnActionExecutionAsync(context, NextAsync);

        // Assert
        Assert.That(context.HttpContext.Items, Has.Count.EqualTo(2));

        Assert.That(context.HttpContext.Items.Single(pair => pair.Key.ToString() == "ActionUserId").Value?.ToString() == _userId, Is.EqualTo(true));

        Assert.That(context.HttpContext.Items.Single(pair => pair.Key.ToString() == "ActionUserRoles").Value?.ToString() == _role, Is.EqualTo(true));
    }

    /// <summary>
    /// Configured claim types override the defaults.
    /// </summary>
    [Test]
    public async Task WhenUsingLogClaimsActionFilterYouCanOverrideUserIdAndRoleTypeAsync()
    {
        // Arrange
        IOptions<LogActionFilterConfig> config = Options.Create(new LogActionFilterConfig()
        {
            IdClaimType = "oid",
            RoleClaimType = "access"
        });

        var filterAttribute = new LogClaimsActionFilterAttribute(config);

        var context = GetExecutingContext("oid", "access");

        // Act
        await filterAttribute.OnActionExecutionAsync(context, NextAsync);

        // Assert
        Assert.That(context.HttpContext.Items.Single(keyValuePair => keyValuePair.Key.ToString() == "ActionUserId").Value?.ToString() == _userId, Is.EqualTo(true));

        Assert.That(context.HttpContext.Items.Single(keyValuePair => keyValuePair.Key.ToString() == "ActionUserRoles").Value?.ToString() == _role, Is.EqualTo(true));

        Task<ActionExecutedContext> NextAsync()
        {
            var actionExecutedContext = new ActionExecutedContext(context, [], Mock.Of<Controller>());
            return Task.FromResult(actionExecutedContext);
        }
    }

    private ActionExecutingContext GetExecutingContext(string userIdClaimType, string roleClaimType)
    {
        var modelState = new ModelStateDictionary();

        var claims = new List<Claim>()
        {
                new(userIdClaimType, _userId),
                new(roleClaimType, _role)
        };

        var identity = new ClaimsIdentity(claims, "TestAuthType");

        var contextUser = new ClaimsPrincipal(identity);

        var httpContext = new DefaultHttpContext()
        {
            User = contextUser
        };

        return new ActionExecutingContext(
            new ActionContext(
                   httpContext: httpContext,
                   routeData: new RouteData(),
                   actionDescriptor: new ActionDescriptor() { FilterDescriptors = [] },
                   modelState: modelState),
            [],
            new Dictionary<string, object?>(),
            new Mock<Controller>().Object);
    }
}
