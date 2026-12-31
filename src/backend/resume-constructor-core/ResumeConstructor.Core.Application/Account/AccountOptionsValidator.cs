using System;
using System.Collections.Generic;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// Checks <see cref="AccountOptions"/> when the host starts: the least length of a password is at least one, so a
/// missing setting stops the start too, the greatest length is not below the least, and the mail interval is not
/// negative. A failure names the full setting, such as <c>Account:PasswordMinLength</c>, and never its value.
/// </summary>
internal sealed class AccountOptionsValidator : IValidateOptions<AccountOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, AccountOptions options)
    {
        List<string> failures = [];
        if (options.PasswordMinLength < 1)
        {
            failures.Add(item: Failure(setting: nameof(AccountOptions.PasswordMinLength), rule: "must be at least 1"));
        }

        if (options.PasswordMaxLength < options.PasswordMinLength)
        {
            failures.Add(
                    item: Failure(
                            setting: nameof(AccountOptions.PasswordMaxLength),
                            rule: $"must not be less than {AccountOptions.SectionName}:"
                                    + nameof(AccountOptions.PasswordMinLength)));
        }

        if (options.MailInterval < TimeSpan.Zero)
        {
            failures.Add(item: Failure(setting: nameof(AccountOptions.MailInterval), rule: "must not be negative"));
        }

        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private static string Failure(string setting, string rule)
    {
        return $"The setting {AccountOptions.SectionName}:{setting} {rule}.";
    }
}
