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

public class LogResponseBodyActionFilterAttributeTests
{
    private static readonly object Response = new { City = "Leeds", Password = "secret-password" };

    /// <summary>
    /// The response body is stored with sensitive properties redacted.
    /// </summary>
    [Test]
    public async Task WhenUsingLogResponseBodyActionFilterItAddsRedactedResponseBodyAsync()
    {
        // Arrange
        var filterAttribute = new LogResponseBodyActionFilterAttribute(Options.Create(new LogActionFilterConfig()));

        var context = GetExecutingContext(new ActionDescriptor { FilterDescriptors = [] });

        // Act
        await filterAttribute.OnResultExecutionAsync(context, () => NextAsync(context));

        // Assert
        var responseBody = context.HttpContext.Items[HttpContextItemKeys.ActionResponseBody]?.ToString();
        Assert.That(responseBody, Does.Contain("Leeds"));
        Assert.That(responseBody, Does.Not.Contain("secret-password"));
    }

    /// <summary>
    /// <c>[LogFilter(DisableBodyContent = true)]</c> prevents the response body being stored.
    /// </summary>
    [Test]
    public async Task WhenUsingLogResponseBodyActionFilter_LogFilterDisablesBodyContent_DoesNotAddResponseBodyAsync()
    {
        // Arrange
        var filterAttribute = new LogResponseBodyActionFilterAttribute(Options.Create(new LogActionFilterConfig()));

        var actionDescriptor = new ActionDescriptor
        {
            FilterDescriptors = [new(new LogFilterAttribute { DisableBodyContent = true }, FilterScope.Action)]
        };

        var context = GetExecutingContext(actionDescriptor);

        // Act
        await filterAttribute.OnResultExecutionAsync(context, () => NextAsync(context));

        // Assert
        Assert.That(context.HttpContext.Items, Has.Count.EqualTo(0));
    }

    private static ResultExecutingContext GetExecutingContext(ActionDescriptor actionDescriptor)
    {
        var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), actionDescriptor, new ModelStateDictionary());

        return new ResultExecutingContext(actionContext, [], new ObjectResult(Response), Mock.Of<Controller>());
    }

    private static Task<ResultExecutedContext> NextAsync(ResultExecutingContext context)
    {
        return Task.FromResult(new ResultExecutedContext(context, [], context.Result, Mock.Of<Controller>()));
    }
}
