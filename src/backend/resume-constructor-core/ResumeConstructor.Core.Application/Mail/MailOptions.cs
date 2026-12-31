using System;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// The settings of the e-mails, bound from the section <c>Mail</c> of the settings: who sends them, how often
/// the mail worker looks for queued e-mails, and how a failed send is tried again. The setters are private; the
/// binder writes them. <see cref="MailOptionsValidator"/> refuses a host without a sender or with a time or a
/// count that is not positive.
/// </summary>
internal sealed class MailOptions
{
    /// <summary>Gets the name the e-mails are sent under.</summary>
    public string SenderName { get; private set; } = string.Empty;

    /// <summary>Gets the e-mail address the e-mails are sent from.</summary>
    public string SenderAddress { get; private set; } = string.Empty;

    /// <summary>Gets the time between two passes of the mail worker, which is also its wait before the first.</summary>
    public TimeSpan PollInterval { get; private set; }

    /// <summary>Gets how many times sending one e-mail is tried before its row is parked.</summary>
    public int MaxAttempts { get; private set; }

    /// <summary>Gets the wait before the second try of a failed send; each later try waits longer.</summary>
    public TimeSpan RetryBaseDelay { get; private set; }

    /// <summary>Gets how long a taken row belongs to its taker before it is given back to the queue.</summary>
    public TimeSpan TakeTimeout { get; private set; }

    /// <summary>The name of the section of the settings that holds the values.</summary>
    internal const string SectionName = "Mail";
}
