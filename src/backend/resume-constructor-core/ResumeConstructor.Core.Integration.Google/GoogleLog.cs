using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// The log messages of the client of the identity provider, source-generated with fixed event ids. The project
/// has the event ids from 6000 to 6999. No message holds a code, a token, a state value, a nonce, a verifier, a
/// subject, an e-mail address, the client secret or the text of an exception: a message of the token library
/// can hold parts of a token, so a failure is named by the type of its exception only.
/// </summary>
internal static partial class GoogleLog
{
    /// <summary>The event id of the warning that the configuration of the provider could not be loaded.</summary>
    internal const int ConfigurationLoadFailedEventId = 6000;

    /// <summary>
    /// Logs that the discovery document or the keys of the provider could not be loaded, with the type of the
    /// exception and nothing else of it.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exceptionType">The full name of the type of the exception that ended the load.</param>
    [LoggerMessage(
            EventId = ConfigurationLoadFailedEventId,
            Level = LogLevel.Warning,
            Message = "The configuration of the identity provider could not be loaded: {ExceptionType}")]
    internal static partial void ConfigurationLoadFailed(ILogger logger, string exceptionType);
}
