using System;
using System.Collections.Generic;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Session;

/// <summary>
/// Checks <see cref="SessionOptions"/> when the host starts: the lifetime of a session and the interval of the
/// stamp check have to be greater than zero, so a missing setting stops the start too. A failure names the full
/// setting, such as <c>Session:Lifetime</c>, and never its value.
/// </summary>
internal sealed class SessionOptionsValidator : IValidateOptions<SessionOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, SessionOptions options)
    {
        List<string> failures = [];
        if (options.Lifetime <= TimeSpan.Zero)
        {
            failures.Add(item: MustBePositive(setting: nameof(SessionOptions.Lifetime)));
        }

        if (options.StampCheckInterval <= TimeSpan.Zero)
        {
            failures.Add(item: MustBePositive(setting: nameof(SessionOptions.StampCheckInterval)));
        }

        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private static string MustBePositive(string setting)
    {
        return $"The setting {SessionOptions.SectionName}:{setting} must be greater than zero.";
    }
}
