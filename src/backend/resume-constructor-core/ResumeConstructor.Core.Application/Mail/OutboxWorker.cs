using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// The one hosted worker of the product: it sends the queued e-mails while the host runs. It waits on a timer
/// with the poll time of the settings, driven by the clock of the host, and runs one pass of
/// <see cref="OutboxSender"/> at each tick. The first tick comes one poll time after the start, so the worker
/// runs no pass when the host starts. The worker lives as long as the host, and the sender is made per unit of
/// work, so each pass gets a scope of its own; this class is the one place of the layer that opens a scope. A
/// pass that fails is logged as a warning and the worker goes on; only the stop of the host ends it.
/// </summary>
internal sealed class OutboxWorker : BackgroundService
{
    /// <summary>Initializes a new instance of the <see cref="OutboxWorker"/> class.</summary>
    /// <param name="scopes">The factory that opens the scope of a pass.</param>
    /// <param name="timeProvider">The clock that drives the timer of the worker.</param>
    /// <param name="options">The settings that hold the poll time.</param>
    /// <param name="logger">The logger that gets the warning of a failed pass.</param>
    [SuppressMessage(
            category: "ApiDesign",
            checkId: "RS0030:Do not use banned APIs",
            Justification = "A hosted service is a singleton and opens one scope for each unit of work (record 0001).")]
    public OutboxWorker(
            IServiceScopeFactory scopes,
            TimeProvider timeProvider,
            IOptions<MailOptions> options,
            ILogger<OutboxWorker> logger)
    {
        _scopes = scopes;
        _timeProvider = timeProvider;
        _pollInterval = options.Value.PollInterval;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(period: _pollInterval, timeProvider: _timeProvider);
        while (await timer.WaitForNextTickAsync(cancellationToken: stoppingToken))
        {
            await TryRunPassAsync(cancellationToken: stoppingToken);
        }
    }

    [SuppressMessage(
            category: "ApiDesign",
            checkId: "RS0030:Do not use banned APIs",
            Justification = "A hosted service is a singleton and opens one scope for each unit of work (record 0001).")]
    private readonly IServiceScopeFactory _scopes;

    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _pollInterval;
    private readonly ILogger<OutboxWorker> _logger;

    private async Task TryRunPassAsync(CancellationToken cancellationToken)
    {
        try
        {
            await RunPassAsync(cancellationToken: cancellationToken);
        }
        catch (Exception exception)
                when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            MailLog.PassFailed(logger: _logger, exception: exception);
        }
    }

    [SuppressMessage(
            category: "ApiDesign",
            checkId: "RS0030:Do not use banned APIs",
            Justification = "A hosted service is a singleton and opens one scope for each unit of work (record 0001).")]
    private async Task RunPassAsync(CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
        OutboxSender sender = scope.ServiceProvider.GetRequiredService<OutboxSender>();
        await sender.SendDueAsync(cancellationToken: cancellationToken);
    }
}
