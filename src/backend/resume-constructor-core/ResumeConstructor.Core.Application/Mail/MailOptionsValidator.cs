using System;
using System.Collections.Generic;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// Checks <see cref="MailOptions"/> when the host starts: the sender name and the sender address must hold a
/// text, and every time and the count must be greater than zero, so a missing setting stops the start too. A
/// failure names the full setting, such as <c>Mail:SenderAddress</c>, and never its value.
/// </summary>
internal sealed class MailOptionsValidator : IValidateOptions<MailOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, MailOptions options)
    {
        List<string> failures = [];
        AddUnlessGiven(failures: failures, value: options.SenderName, setting: nameof(MailOptions.SenderName));
        AddUnlessGiven(failures: failures, value: options.SenderAddress, setting: nameof(MailOptions.SenderAddress));
        AddUnlessPositive(
                failures: failures,
                isPositive: options.PollInterval > TimeSpan.Zero,
                setting: nameof(MailOptions.PollInterval));
        AddUnlessPositive(
                failures: failures,
                isPositive: options.MaxAttempts > 0,
                setting: nameof(MailOptions.MaxAttempts));
        AddUnlessPositive(
                failures: failures,
                isPositive: options.RetryBaseDelay > TimeSpan.Zero,
                setting: nameof(MailOptions.RetryBaseDelay));
        AddUnlessPositive(
                failures: failures,
                isPositive: options.TakeTimeout > TimeSpan.Zero,
                setting: nameof(MailOptions.TakeTimeout));
        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private static void AddUnlessGiven(List<string> failures, string value, string setting)
    {
        if (string.IsNullOrWhiteSpace(value: value))
        {
            failures.Add(item: $"The setting {MailOptions.SectionName}:{setting} is missing or empty.");
        }
    }

    private static void AddUnlessPositive(List<string> failures, bool isPositive, string setting)
    {
        if (!isPositive)
        {
            failures.Add(item: $"The setting {MailOptions.SectionName}:{setting} must be greater than zero.");
        }
    }
}
