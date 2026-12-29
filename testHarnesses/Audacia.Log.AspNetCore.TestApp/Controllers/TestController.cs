using Audacia.Log.AspNetCore.Attributes;
using Audacia.Log.AspNetCore.TestApp.Logging;
using Audacia.Log.AspNetCore.TestApp.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Audacia.Log.AspNetCore.TestApp.Controllers;

/// <summary>
/// One endpoint per telemetry feature of <c>Audacia.Log.AspNetCore</c>.
/// </summary>
/// <param name="httpClientFactory">HTTP client factory.</param>
/// <param name="logger">Logger.</param>
[ApiController]
[Authorize]
[Route("api/test")]
public sealed class TestController(IHttpClientFactory httpClientFactory, ILogger<TestController> logger) : ControllerBase
{
    /// <summary>
    /// Named <see cref="HttpClient"/> used for outgoing dependency calls.
    /// </summary>
    public const string DownstreamClientName = "Downstream";

    /// <summary>
    /// Claims telemetry: user id, roles and included claims.
    /// </summary>
    /// <returns>OK.</returns>
    [HttpGet("claims")]
    public IActionResult Claims()
    {
        return Ok();
    }

    /// <summary>
    /// Request body telemetry, with redaction.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <returns>No content.</returns>
    [HttpPost("request-body")]
    public IActionResult RequestBody(TestRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return NoContent();
    }

    /// <summary>
    /// Response body telemetry, with redaction.
    /// </summary>
    /// <returns>Response payload.</returns>
    [HttpGet("response-body")]
    public ActionResult<TestRequest> ResponseBody()
    {
        return CreateSample();
    }

    /// <summary>
    /// Request body telemetry disabled via <see cref="LogFilterAttribute"/>.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <returns>Echoed payload.</returns>
    [HttpPost("filtered/disabled")]
    [LogFilter(DisableBodyContent = true)]
    public ActionResult<TestRequest> FilterDisabled(TestRequest request)
    {
        return request;
    }

    /// <summary>
    /// Additional argument excluded via <see cref="LogFilterAttribute"/>.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <returns>Echoed payload.</returns>
    [HttpPost("filtered/exclude")]
    [LogFilter(ExcludeArguments = new[] { "notes" })]
    public ActionResult<TestRequest> FilterExclude(TestRequest request)
    {
        return request;
    }

    /// <summary>
    /// Dependency body telemetry: makes an outgoing call to <see cref="Echo"/>.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Downstream response.</returns>
    [HttpGet("dependency")]
    public async Task<ActionResult<TestRequest?>> DependencyAsync(CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient(DownstreamClientName);
        using var response = await client
            .PostAsJsonAsync(new Uri("api/test/echo", UriKind.Relative), CreateSample(), cancellationToken)
            .ConfigureAwait(false);

        return await response.Content
            .ReadFromJsonAsync<TestRequest>(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Downstream target for <see cref="DependencyAsync"/>.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <returns>Echoed payload.</returns>
    [AllowAnonymous]
    [HttpPost("echo")]
    public ActionResult<TestRequest> Echo(TestRequest request)
    {
        return request;
    }

    /// <summary>
    /// Trace telemetry at each log level.
    /// </summary>
    /// <returns>No content.</returns>
    [HttpGet("logs")]
    public IActionResult Logs()
    {
        TestAppLog.TraceMessage(logger);
        TestAppLog.DebugMessage(logger);
        TestAppLog.InformationMessage(logger);
        TestAppLog.WarningMessage(logger);
        TestAppLog.ErrorMessage(logger);
        TestAppLog.CriticalMessage(logger);

        return NoContent();
    }

    /// <summary>
    /// Exception telemetry from an unhandled exception.
    /// </summary>
    /// <returns>Never returns.</returns>
    [HttpGet("exception")]
    public IActionResult Exception()
    {
        throw new InvalidOperationException("Test exception from Audacia.Log.AspNetCore.TestApp.");
    }

    private static TestRequest CreateSample()
    {
        return new TestRequest
        {
            Notes = "safe notes",
            Password = "should-be-redacted",
            Email = "redact@example.com",
            Address = new TestAddress { City = "Leeds", PhoneNumber = "07000000000" }
        };
    }
}
