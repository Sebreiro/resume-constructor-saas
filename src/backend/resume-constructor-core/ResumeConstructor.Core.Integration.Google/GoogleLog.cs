using System;
using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// The log messages of the client of the identity provider, source-generated with fixed event ids. The project
/// has the event ids from 6000 to 6999. No message holds a code, a token, a state value, a nonce, a verifier, a
/// subject, an e-mail address, the client secret or the text of an exception: a message of the token library
/// can hold parts of a token, so a failure is named by the type of its exception only. A caller hands over the
/// exception, and this class takes its type name and nothing else from it.
/// </summary>
internal static partial class GoogleLog
{
    /// <summary>The event id of the warning that the configuration of the provider could not be loaded.</summary>
    internal const int ConfigurationLoadFailedEventId = 6000;

    /// <summary>The event id of the warning that a code could not be redeemed.</summary>
    internal const int RedeemFailedEventId = 6001;

    /// <summary>The event id of the warning that the token endpoint refused a code.</summary>
    internal const int ExchangeRefusedEventId = 6002;

    /// <summary>The event id of the warning that the load at the start of the host did not end.</summary>
    internal const int WarmUpFailedEventId = 6003;

    /// <summary>
    /// Logs that the discovery document or the keys of the provider could not be loaded, with the type of the
    /// exception and nothing else of it.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The exception that ended the load; only its type is written.</param>
    internal static void ConfigurationLoadFailed(ILogger logger, Exception exception)
    {
        ConfigurationLoadFailed(logger: logger, exceptionType: TypeName(exception: exception));
    }

    /// <summary>
    /// Logs that a code could not be redeemed: the exchange did not end, its answer could not be read, or the ID
    /// token did not pass a check. The type of the exception is written and nothing else of it.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The exception that ended the redemption; only its type is written.</param>
    internal static void RedeemFailed(ILogger logger, Exception exception)
    {
        RedeemFailed(logger: logger, exceptionType: TypeName(exception: exception));
    }

    /// <summary>
    /// Logs that the load of the configuration at the start of the host did not end: it took longer than its
    /// bound, or it ended in a way the cache does not log. The type of the exception is written and nothing
    /// else of it.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The exception that ended the load; only its type is written.</param>
    internal static void WarmUpFailed(ILogger logger, Exception exception)
    {
        WarmUpFailed(logger: logger, exceptionType: TypeName(exception: exception));
    }

    /// <summary>
    /// Logs that the token endpoint of the provider refused a code, with the status code of its answer and
    /// nothing of the body.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="statusCode">The status code of the answer of the token endpoint.</param>
    [LoggerMessage(
            EventId = ExchangeRefusedEventId,
            Level = LogLevel.Warning,
            Message = "The token endpoint of the identity provider refused a code: {StatusCode}")]
    internal static partial void ExchangeRefused(ILogger logger, int statusCode);

    [LoggerMessage(
            EventId = ConfigurationLoadFailedEventId,
            Level = LogLevel.Warning,
            Message = "The configuration of the identity provider could not be loaded: {ExceptionType}")]
    private static partial void ConfigurationLoadFailed(ILogger logger, string exceptionType);

    [LoggerMessage(
            EventId = RedeemFailedEventId,
            Level = LogLevel.Warning,
            Message = "A code of the identity provider could not be redeemed: {ExceptionType}")]
    private static partial void RedeemFailed(ILogger logger, string exceptionType);

    [LoggerMessage(
            EventId = WarmUpFailedEventId,
            Level = LogLevel.Warning,
            Message = "The configuration of the identity provider was not loaded at the start of the host: "
                    + "{ExceptionType}")]
    private static partial void WarmUpFailed(ILogger logger, string exceptionType);

    private static string TypeName(Exception exception)
    {
        Type type = exception.GetType();
        return type.FullName ?? type.Name;
    }
}
