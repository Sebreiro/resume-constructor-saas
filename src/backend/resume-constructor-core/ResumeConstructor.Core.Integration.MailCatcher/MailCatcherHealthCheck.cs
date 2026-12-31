using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Integration.MailCatcher;

/// <summary>
/// The health check of the local mail catcher. It resolves the folder of the setting <c>MailCatcher:Folder</c>
/// against the content root, as the catcher does, and makes the folder when it is missing: <c>Healthy</c> when
/// the folder is there afterwards, and <c>Unhealthy</c> when the file system refuses. The result has no
/// description, no exception and no data, so neither the folder nor an error of the file system can leave the
/// server through the health report.
/// </summary>
internal sealed class MailCatcherHealthCheck : IHealthCheck
{
    /// <summary>Initializes a new instance of the <see cref="MailCatcherHealthCheck"/> class.</summary>
    /// <param name="options">The settings of the catcher, which hold its folder.</param>
    /// <param name="environment">The host environment; its content root is the base of a relative folder.</param>
    public MailCatcherHealthCheck(IOptions<MailCatcherOptions> options, IHostEnvironment environment)
    {
        _options = options;
        _environment = environment;
    }

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
    {
        HealthCheckResult result = CanUseTheFolder() ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
        return Task.FromResult(result: result);
    }

    /// <summary>The name of the check in the health report.</summary>
    internal const string Name = "mail";

    /// <summary>
    /// The tag of the check. Signed-in users can work while e-mail is down, so a failing check makes the health
    /// endpoint answer <c>Degraded</c> and never <c>Unhealthy</c>.
    /// </summary>
    internal const string Tag = "non-critical";

    private readonly IOptions<MailCatcherOptions> _options;
    private readonly IHostEnvironment _environment;

    private bool CanUseTheFolder()
    {
        try
        {
            string folder = Path.GetFullPath(path: _options.Value.Folder, basePath: _environment.ContentRootPath);
            _ = Directory.CreateDirectory(path: folder);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
