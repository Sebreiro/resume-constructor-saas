using System;
using System.Collections.Generic;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// Checks <see cref="RateLimitOptions"/> when the host starts. Every permit limit and every window has to be
/// greater than zero, so a missing setting stops the start too and no limit is switched off by a wrong number.
/// The sign-in window, less one of its <see cref="SignInLimitPolicy.Segments"/> segments, has to be longer than
/// the time an account stays locked: the sign-in limit gives a spent permit back when its segment leaves the
/// window, and it has to hold a client address that used up its tries until the lockout of an account has
/// ended. The rule is a second line and hides nothing by itself: a locked account is answered as an address
/// without an account, whichever client asks. A failure names the full setting, such as
/// <c>RateLimits:SignIn:PermitLimit</c>, and never its value.
/// </summary>
internal sealed class RateLimitOptionsValidator : IValidateOptions<RateLimitOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, RateLimitOptions options)
    {
        List<string> failures = [];
        AddUnlessPositive(failures: failures, entry: options.SignUp, limit: nameof(RateLimitOptions.SignUp));
        AddUnlessPositive(failures: failures, entry: options.SignIn, limit: nameof(RateLimitOptions.SignIn));
        AddUnlessPositive(
                failures: failures,
                entry: options.ResendVerification,
                limit: nameof(RateLimitOptions.ResendVerification));
        AddUnlessPositive(
                failures: failures,
                entry: options.ForgotPassword,
                limit: nameof(RateLimitOptions.ForgotPassword));
        AddUnlessPositive(
                failures: failures,
                entry: options.GoogleStart,
                limit: nameof(RateLimitOptions.GoogleStart));
        AddUnlessPositive(
                failures: failures,
                entry: options.GoogleCallback,
                limit: nameof(RateLimitOptions.GoogleCallback));
        AddUnlessPositive(
                failures: failures,
                entry: options.GoogleSignUp,
                limit: nameof(RateLimitOptions.GoogleSignUp));
        AddUnlessPositive(
                failures: failures,
                entry: options.LibraryChange,
                limit: nameof(RateLimitOptions.LibraryChange));
        if (options.SignIn.Window > TimeSpan.Zero && !SignInLimitOutlastsTheLockout(options: options))
        {
            failures.Add(item: SignInWindowTooShort);
        }

        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private const string SignInWindowKey =
            $"{RateLimitOptions.SectionName}:{nameof(RateLimitOptions.SignIn)}:{nameof(RateLimitEntryOptions.Window)}";

    private const string SignInWindowTooShort =
            $"The setting {SignInWindowKey}, less one of the equal segments of its sliding window, must be longer "
                    + $"than the setting {RateLimitOptions.LockoutDurationKey}: the sign-in limit has to hold a "
                    + "client address longer than an account stays locked.";

    private static void AddUnlessPositive(List<string> failures, RateLimitEntryOptions entry, string limit)
    {
        if (entry.PermitLimit <= 0)
        {
            failures.Add(item: MustBePositive(limit: limit, setting: nameof(RateLimitEntryOptions.PermitLimit)));
        }

        if (entry.Window <= TimeSpan.Zero)
        {
            failures.Add(item: MustBePositive(limit: limit, setting: nameof(RateLimitEntryOptions.Window)));
        }
    }

    private static string MustBePositive(string limit, string setting)
    {
        return $"The setting {RateLimitOptions.SectionName}:{limit}:{setting} must be greater than zero.";
    }

    private static bool SignInLimitOutlastsTheLockout(RateLimitOptions options)
    {
        return SignInLimitPolicy.EarliestReturnOfAPermit(window: options.SignIn.Window) > options.LockoutDuration;
    }
}
