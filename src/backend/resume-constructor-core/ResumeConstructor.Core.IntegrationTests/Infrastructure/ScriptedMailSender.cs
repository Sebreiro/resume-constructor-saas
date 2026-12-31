using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Integration.Abstractions.Mail;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// A mail port that follows a script: its first sends fail, as many as the test said, and every later send is
/// recorded and written nowhere. A test puts it in place of the mail catcher through the test services of the
/// factory, as an <see cref="IMailSender"/>. A failure is an <see cref="InvalidOperationException"/> whose text
/// holds <see cref="FailureText"/> and the recipient, as the failure of a real mail service can, so a test can
/// prove that neither reaches a log.
/// </summary>
internal sealed class ScriptedMailSender : IMailSender
{
    /// <summary>Fails while the script says so, and records the e-mail afterwards.</summary>
    /// <param name="message">The e-mail to send.</param>
    /// <param name="cancellationToken">A token that cancels the call; the sender never reads it.</param>
    /// <returns>A completed task when the e-mail was recorded.</returns>
    /// <exception cref="InvalidOperationException">The send is one of the sends that the script fails.</exception>
    public Task SendAsync(MailMessageDto message, CancellationToken cancellationToken)
    {
        int call = Interlocked.Increment(location: ref _calls);
        if (call <= _failures)
        {
            throw new InvalidOperationException(message: $"{FailureText} {message.Recipient}");
        }

        _sent.Enqueue(item: message);
        return Task.CompletedTask;
    }

    /// <summary>The text that every failure of the sender carries, before the recipient.</summary>
    internal const string FailureText = "The scripted mail service refused the e-mail for";

    /// <summary>The number of failures of a sender that never sends.</summary>
    internal const int Always = int.MaxValue;

    /// <summary>Initializes a new instance of the <see cref="ScriptedMailSender"/> class.</summary>
    /// <param name="failures">How many sends fail before the sender records one; <see cref="Always"/> for all.</param>
    internal ScriptedMailSender(int failures)
    {
        _failures = failures;
    }

    /// <summary>Gets how many e-mails were handed to the sender so far, the failed ones included.</summary>
    internal int Calls => Volatile.Read(location: ref _calls);

    /// <summary>Gets the e-mails the sender recorded so far, the oldest first.</summary>
    internal IReadOnlyList<MailMessageDto> Sent => [.. _sent];

    private readonly ConcurrentQueue<MailMessageDto> _sent = new();
    private readonly int _failures;
    private int _calls;
}
