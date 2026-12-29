namespace Audacia.Log.AspNetCore.TestApp.Logging;

/// <summary>
/// Source-generated log messages, one per level.
/// </summary>
internal static partial class TestAppLog
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Trace, Message = "Test trace message")]
    public static partial void TraceMessage(ILogger logger);

    [LoggerMessage(EventId = 2, Level = LogLevel.Debug, Message = "Test debug message")]
    public static partial void DebugMessage(ILogger logger);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Test information message")]
    public static partial void InformationMessage(ILogger logger);

    [LoggerMessage(EventId = 4, Level = LogLevel.Warning, Message = "Test warning message")]
    public static partial void WarningMessage(ILogger logger);

    [LoggerMessage(EventId = 5, Level = LogLevel.Error, Message = "Test error message")]
    public static partial void ErrorMessage(ILogger logger);

    [LoggerMessage(EventId = 6, Level = LogLevel.Critical, Message = "Test critical message")]
    public static partial void CriticalMessage(ILogger logger);
}
