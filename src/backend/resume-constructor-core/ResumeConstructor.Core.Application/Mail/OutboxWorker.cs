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
/// The one hosted worker of the product: it sends the queued e-mails while the host runs. It waits on
/// <see cref="OutboxSignal"/> with the poll time of the settings as the time-out, and runs one pass of
/// <see cref="OutboxSender"/> after each wait: at once when a use case said that it queued an e-mail, and
/// after one poll time when nobody did. The worker waits before every pass, also the first, so it runs no pass
/// when the host starts; a row that an earlier run left behind leaves at the first time-out or at the first
/// notification. The worker lives as long as the host, and the sender is made per unit of work, so each pass
/// gets a scope of its own; this class is the one place of the layer that opens a scope. A pass that fails is
/// logged as a warning and the worker goes on; only the stop of the host ends it.
/// </summary>
internal sealed class OutboxWorker : BackgroundService
{
    /// <summary>Initializes a new instance of the <see cref="OutboxWorker"/> class.</summary>
    /// <param name="scopes">The factory that opens the scope of a pass.</param>
    /// <param name="signal">The signal the worker waits on between two passes.</param>
    /// <param name="options">The settings that hold the poll time, the longest wait between two passes.</param>
    /// <param name="logger">The logger that gets the warning of a failed pass.</param>
    [SuppressMessage(
            category: "ApiDesign",
            checkId: "RS0030:Do not use banned APIs",
            Justification = "A hosted service is a singleton and opens one scope for each unit of work (record 0001).")]
    public OutboxWorker(
            IServiceScopeFactory scopes,
            OutboxSignal signal,
            IOptions<MailOptions> options,
            ILogger<OutboxWorker> logger)
    {
        _scopes = scopes;
        _signal = signal;
        _pollInterval = options.Value.PollInterval;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            _ = await _signal.WaitAsync(timeout: _pollInterval, cancellationToken: stoppingToken);
            await TryRunPassAsync(cancellationToken: stoppingToken);
        }
    }

    [SuppressMessage(
            category: "ApiDesign",
            checkId: "RS0030:Do not use banned APIs",
            Justification = "A hosted service is a singleton and opens one scope for each unit of work (record 0001).")]
    private readonly IServiceScopeFactory _scopes;

    private readonly OutboxSignal _signal;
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
