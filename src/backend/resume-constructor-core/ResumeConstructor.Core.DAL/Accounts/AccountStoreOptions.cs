using System;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The numbers of the account store, bound from the section <c>Account</c> of the settings: how a password is
/// hashed, when an account is locked and how long the two links live. The setters are private; the binder writes
/// them. <see cref="AccountStoreOptionsValidator"/> refuses a host whose values are not positive.
/// </summary>
internal sealed class AccountStoreOptions
{
    /// <summary>Gets how many times the hash function runs over a password.</summary>
    public int PasswordHashIterations { get; private set; }

    /// <summary>Gets how many failed sign-ins in a row lock an account.</summary>
    public int LockoutMaxFailedAttempts { get; private set; }

    /// <summary>Gets how long an account stays locked.</summary>
    public TimeSpan LockoutDuration { get; private set; }

    /// <summary>Gets how long the link that verifies an address can be used.</summary>
    public TimeSpan VerificationLinkLifetime { get; private set; }

    /// <summary>Gets how long the link that sets a new password can be used.</summary>
    public TimeSpan ResetLinkLifetime { get; private set; }

    /// <summary>The name of the section of the settings that holds the values.</summary>
    internal const string SectionName = "Account";
}
