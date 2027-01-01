using System;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// The log message of the callback of a trip to Google, source-generated with a fixed event id. API has the event
/// ids from 4000 to 4999. The message holds no code, no state value, no subject, no address and not the text of
/// the exception, which can hold any of them: a failure is named by the type of its exception only.
/// </summary>
internal static partial class GoogleCallbackLog
{
    /// <summary>The event id of the error that a callback ended with an exception.</summary>
    internal const int CallbackFailedEventId = 4000;

    /// <summary>
    /// Logs that a callback ended with an exception, with the type of the exception and nothing else of it.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The exception that ended the work; only its type is written.</param>
    internal static void CallbackFailed(ILogger logger, Exception exception)
    {
        Type type = exception.GetType();
        CallbackFailed(logger: logger, exceptionType: type.FullName ?? type.Name);
    }

    [LoggerMessage(
            EventId = CallbackFailedEventId,
            Level = LogLevel.Error,
            Message = "The callback of a sign-in or a connect with Google failed: {ExceptionType}")]
    private static partial void CallbackFailed(ILogger logger, string exceptionType);
}
