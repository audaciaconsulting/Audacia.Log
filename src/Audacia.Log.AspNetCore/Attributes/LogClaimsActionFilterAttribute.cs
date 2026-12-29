using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Security.Claims;
using System.Security.Principal;
using System.Threading.Tasks;
using Audacia.Log.AspNetCore.Configuration;
using Audacia.Log.AspNetCore.Telemetry;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using ClaimTypes = Audacia.Log.AspNetCore.Claims.ClaimTypes;

namespace Audacia.Log.AspNetCore.Attributes;

/// <summary>
/// Attaches request content for each controller action to the <see cref="HttpContext"/> to be used later by Application Insights Telemetry.
/// </summary>
[SuppressMessage("Design", "CA1019:Define accessors for attribute arguments", Justification = "Registered as a DI-activated filter, not applied as an attribute.")]
public sealed class LogClaimsActionFilterAttribute : ActionFilterAttribute
{
    /// <summary>Gets the names of claims to include in the logs. If empty, no claims are included.</summary>
    public ICollection<string> IncludeClaims { get; } = new HashSet<string>();

    /// <summary>Gets the names of arguments to exclude from the logs.</summary>
    public ICollection<string> ExcludeArguments { get; } =
        [
            "username",
            "password",
            "email",
            "token",
            "bearer"
        ];

    /// <summary>
    /// Gets or sets id claim name.
    /// </summary>
    public string IdClaimName { get; set; } = ClaimTypes.Sub;

    /// <summary>
    /// Gets or sets role claim name.
    /// </summary>
    public string RoleClaimName { get; set; } = ClaimTypes.Role;

    /// <summary>
    /// Initializes a new instance of the <see cref="LogClaimsActionFilterAttribute"/> class.
    /// Creates a new instance of <see cref="ActionFilterAttribute"/>.
    /// </summary>
    /// <param name="options">Options for <see cref="LogActionFilterConfig"/>.</param>
    public LogClaimsActionFilterAttribute(IOptions<LogActionFilterConfig> options)
    {
        Configure(options?.Value);
    }

    /// <inheritdoc/>
    public override Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);

        var httpContext = context.HttpContext;

        if (httpContext != default)
        {
            Configure(GetControllerActionFilter(context!));

            AddUserInfo(httpContext.User, httpContext);

            AddClaims(
                httpContext.User,
                httpContext);
        }

        return base.OnActionExecutionAsync(context, next);
    }

    private void AddUserInfo(
        IPrincipal principal,
        HttpContext httpContext)
    {
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return;
        }

        if (principal is not { Identity: ClaimsIdentity identity })
        {
            return;
        }

        var userId = identity.FindFirst(IdClaimName)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            httpContext.Items.Add(HttpContextItemKeys.ActionUserId, userId);
        }

        var userRoles = identity.FindAll(RoleClaimName).Select(c => c.Value);
        if (userRoles.Any())
        {
            httpContext.Items.Add(HttpContextItemKeys.ActionUserRoles, string.Join(", ", userRoles));
        }
    }

    private void AddClaims(
        IPrincipal principal,
        HttpContext httpContext)
    {
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return;
        }

        if (principal is not { Identity: ClaimsIdentity identity })
        {
            return;
        }

        // Match on claim type, or on the identity name for backwards compatibility.
        var claims = identity.Claims
            .Select(claim => (Claim: claim, Key: GetIncludedClaimKey(claim)))
            .Where(match => match.Key != null)
            .Select(match => $"\"{match.Key}\": \"{match.Claim.Value}\"")
            .ToArray();

        if (claims.Any())
        {
            httpContext.Items.Add(
                HttpContextItemKeys.ActionClaims,
                $"{{ {string.Join(", ", claims)} }}");
        }
    }

    private string? GetIncludedClaimKey(Claim claim)
    {
        if (IncludeClaims.Contains(claim.Type))
        {
            return claim.Type;
        }

        var identityName = claim.Subject?.Name;

        return identityName != null && IncludeClaims.Contains(identityName) ? identityName : null;
    }

    private void Configure(LogActionFilterConfig? config)
    {
        if (config == null)
        {
            return;
        }

        SetExcludeArguments(config);

        SetIncludeClaims(config);

        IdClaimName = config.IdClaimType;

        RoleClaimName = config.RoleClaimType;
    }

    private void SetExcludeArguments(LogActionFilterConfig config)
    {
        foreach (var item in config.ExcludeArguments ?? Enumerable.Empty<string>())
        {
            if (ExcludeArguments.Contains(item, StringComparer.InvariantCultureIgnoreCase))
            {
                continue;
            }

            ExcludeArguments.Add(item);
        }
    }

    private void SetIncludeClaims(LogActionFilterConfig config)
    {
        foreach (var item in config.IncludeClaims ?? Enumerable.Empty<string>())
        {
            if (IncludeClaims.Contains(item, StringComparer.InvariantCultureIgnoreCase))
            {
                continue;
            }

            IncludeClaims.Add(item);
        }
    }

    private static LogActionFilterConfig? GetControllerActionFilter(ActionExecutingContext context)
    {
        // Get attribute for per request configuration
        return context.ActionDescriptor.FilterDescriptors
            .Select(descriptor => descriptor.Filter)
            .OfType<LogFilterAttribute>()
            .Select(
                attribute => new LogActionFilterConfig
                {
                    ExcludeArguments = [.. attribute.ExcludeArguments ?? []],
                    IncludeClaims = [.. attribute.IncludeClaims ?? []]
                })
            .FirstOrDefault();
    }
}
