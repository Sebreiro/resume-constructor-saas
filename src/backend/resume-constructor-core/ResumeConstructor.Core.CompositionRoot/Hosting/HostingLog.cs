using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.CompositionRoot.Hosting;

/// <summary>The host's own log messages, source-generated with fixed event ids.</summary>
internal static partial class HostingLog
{
    /// <summary>The event id of the startup line that names the environment.</summary>
    internal const int ServiceStartedEventId = 1000;

    /// <summary>Logs that the service started, with its environment name.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="environment">The hosting environment name.</param>
    [LoggerMessage(
            EventId = ServiceStartedEventId,
            Level = LogLevel.Information,
            Message = "ResumeConstructor API started in the {Environment} environment")]
    internal static partial void ServiceStarted(ILogger logger, string environment);
}
