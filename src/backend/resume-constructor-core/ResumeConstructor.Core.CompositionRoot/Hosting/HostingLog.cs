using Microsoft.Extensions.Logging;

namespace ResumeConstructor.Core.CompositionRoot.Hosting;

/// <summary>The host's own log messages, source-generated with fixed event ids.</summary>
internal static partial class HostingLog
{
    /// <summary>The event id of the startup line that names the environment.</summary>
    internal const int ServiceStartingEventId = 1000;

    /// <summary>Logs that the service is starting, with its environment name, before it binds its address.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="environment">The hosting environment name.</param>
    [LoggerMessage(
            EventId = ServiceStartingEventId,
            Level = LogLevel.Information,
            Message = "ResumeConstructor API is starting in the {Environment} environment")]
    internal static partial void ServiceStarting(ILogger logger, string environment);
}
