using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.Integration.MailCatcher;

/// <summary>
/// The local mail catcher's own log messages, source-generated with fixed event ids. The catcher has the event
/// ids from 5000 to 5999. No message holds an e-mail address, a subject or a body.
/// </summary>
internal static partial class MailCatcherLog
{
    /// <summary>The event id of the line that names the file of a written e-mail.</summary>
    internal const int MailWrittenEventId = 5000;

    /// <summary>
    /// Logs that an e-mail was written, with the name of its file and nothing of the e-mail itself.
    /// </summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="fileName">The name of the file, without its folder.</param>
    [LoggerMessage(
            EventId = MailWrittenEventId,
            Level = LogLevel.Information,
            Message = "An e-mail was written to the file {FileName}")]
    internal static partial void MailWritten(ILogger logger, string fileName);
}
