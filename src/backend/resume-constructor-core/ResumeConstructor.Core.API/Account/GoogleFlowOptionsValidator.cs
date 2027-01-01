using System;
using System.Collections.Generic;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// Checks the two lifetimes of <see cref="GoogleFlowOptions"/> when the host starts, so a host with a lifetime
/// that is not positive does not start: such a cookie would be too old the moment it is set, and no sign-in
/// with Google could end. It does not check the public address, which the application layer checks.
/// </summary>
internal sealed class GoogleFlowOptionsValidator : IValidateOptions<GoogleFlowOptions>
{
    /// <summary>
    /// Checks that <see cref="GoogleFlowOptions.FlowLifetime"/> and
    /// <see cref="GoogleFlowOptions.SignUpLifetime"/> are greater than zero. Each failure names the full key
    /// of its setting.
    /// </summary>
    /// <param name="name">The name of the options instance; not used.</param>
    /// <param name="options">The settings to check.</param>
    /// <returns>Success, or a failure that names every wrong setting.</returns>
    public ValidateOptionsResult Validate(string? name, GoogleFlowOptions options)
    {
        List<string> failures = [];
        if (options.FlowLifetime <= TimeSpan.Zero)
        {
            failures.Add(item: FlowLifetimeMustBePositive);
        }

        if (options.SignUpLifetime <= TimeSpan.Zero)
        {
            failures.Add(item: SignUpLifetimeMustBePositive);
        }

        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private const string FlowLifetimeMustBePositive =
            $"The setting {GoogleFlowOptions.SectionName}:{nameof(GoogleFlowOptions.FlowLifetime)} must be "
                    + "greater than zero.";

    private const string SignUpLifetimeMustBePositive =
            $"The setting {GoogleFlowOptions.SectionName}:{nameof(GoogleFlowOptions.SignUpLifetime)} must be "
                    + "greater than zero.";
}
