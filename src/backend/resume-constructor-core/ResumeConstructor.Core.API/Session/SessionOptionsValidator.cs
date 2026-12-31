using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Session;

/// <summary>
/// Checks <see cref="SessionOptions"/> when the host starts. The lifetime of a session and the interval of the
/// stamp check have to be greater than zero, so a missing setting stops the start too. Outside the Development
/// environment the session cookie has to carry <c>Secure</c> on every answer: a host whose setting
/// <c>Session:CookieSecure</c> is not <c>Always</c> does not start, so no such host issues a cookie that a
/// browser would send over plain HTTP. A failure names the full setting, such as <c>Session:Lifetime</c>, and
/// never the value it was given.
/// </summary>
internal sealed class SessionOptionsValidator : IValidateOptions<SessionOptions>
{
    /// <summary>Initializes a new instance of the <see cref="SessionOptionsValidator"/> class.</summary>
    /// <param name="environment">The environment of the host; the rule of the cookie depends on it.</param>
    public SessionOptionsValidator(IHostEnvironment environment)
    {
        _environment = environment;
    }

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, SessionOptions options)
    {
        List<string> failures = [];
        if (!_environment.IsDevelopment() && options.CookieSecure != CookieSecurePolicy.Always)
        {
            failures.Add(item: MustAlwaysBeSecure);
        }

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

    private const string MustAlwaysBeSecure =
            $"The setting {SessionOptions.SectionName}:{nameof(SessionOptions.CookieSecure)} must be "
                    + $"{nameof(CookieSecurePolicy.Always)} outside the Development environment.";

    private readonly IHostEnvironment _environment;

    private static string MustBePositive(string setting)
    {
        return $"The setting {SessionOptions.SectionName}:{setting} must be greater than zero.";
    }
}
