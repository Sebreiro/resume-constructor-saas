using System;
using System.Collections.Generic;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// Checks <see cref="AccountStoreOptions"/> when the host starts: every count and every time span has to be
/// greater than zero, so a missing setting stops the start too. A failure names the full setting, such as
/// <c>Account:PasswordHashIterations</c>, and never its value.
/// </summary>
internal sealed class AccountStoreOptionsValidator : IValidateOptions<AccountStoreOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, AccountStoreOptions options)
    {
        List<string> failures = [];
        AddUnlessPositive(
                failures: failures,
                isPositive: options.PasswordHashIterations > 0,
                setting: nameof(AccountStoreOptions.PasswordHashIterations));
        AddUnlessPositive(
                failures: failures,
                isPositive: options.LockoutMaxFailedAttempts > 0,
                setting: nameof(AccountStoreOptions.LockoutMaxFailedAttempts));
        AddUnlessPositive(
                failures: failures,
                isPositive: options.LockoutDuration > TimeSpan.Zero,
                setting: nameof(AccountStoreOptions.LockoutDuration));
        AddUnlessPositive(
                failures: failures,
                isPositive: options.VerificationLinkLifetime > TimeSpan.Zero,
                setting: nameof(AccountStoreOptions.VerificationLinkLifetime));
        AddUnlessPositive(
                failures: failures,
                isPositive: options.ResetLinkLifetime > TimeSpan.Zero,
                setting: nameof(AccountStoreOptions.ResetLinkLifetime));
        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private static void AddUnlessPositive(List<string> failures, bool isPositive, string setting)
    {
        if (!isPositive)
        {
            failures.Add(
                    item: $"The setting {AccountStoreOptions.SectionName}:{setting} must be greater than zero.");
        }
    }
}
