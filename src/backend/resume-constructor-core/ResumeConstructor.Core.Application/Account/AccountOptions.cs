using System;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The numbers of the account rules of the application layer, bound from the section <c>Account</c> of the
/// settings: the two lengths of a password and the least time between two e-mails of one kind to one account.
/// The setters are private; the binder writes them. <see cref="AccountOptionsValidator"/> refuses a host whose
/// values are out of range.
/// </summary>
internal sealed class AccountOptions
{
    /// <summary>Gets the least length of a password, in characters.</summary>
    public int PasswordMinLength { get; private set; }

    /// <summary>Gets the greatest length of a password, in characters.</summary>
    public int PasswordMaxLength { get; private set; }

    /// <summary>
    /// Gets the least time between two e-mails of one kind to one account. Zero means no wait.
    /// </summary>
    public TimeSpan MailInterval { get; private set; }

    /// <summary>The name of the section of the settings that holds the values.</summary>
    internal const string SectionName = "Account";
}
