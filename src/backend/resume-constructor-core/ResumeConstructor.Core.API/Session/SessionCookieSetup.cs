using System;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Session;

/// <summary>
/// Sets the cookie options of the session scheme from <see cref="SessionOptions"/>. The cookie is named
/// <see cref="SessionAuthentication.CookieName"/>, is <c>HttpOnly</c>, so no script reads it, is
/// <c>SameSite=Lax</c>, so no cross-site form post carries it, and has the path <c>/</c>. It carries
/// <c>Secure</c> as the setting <c>Session:CookieSecure</c> says. It expires after <c>Session:Lifetime</c>, and a
/// request in the second half of that time renews it. The events of the scheme are
/// <see cref="SessionCookieEvents"/>. The options of any other scheme are left as they are.
/// </summary>
internal sealed class SessionCookieSetup : IConfigureNamedOptions<CookieAuthenticationOptions>
{
    /// <summary>Initializes a new instance of the <see cref="SessionCookieSetup"/> class.</summary>
    /// <param name="sessionOptions">The settings of the session.</param>
    public SessionCookieSetup(IOptions<SessionOptions> sessionOptions)
    {
        _sessionOptions = sessionOptions;
    }

    /// <inheritdoc />
    public void Configure(string? name, CookieAuthenticationOptions options)
    {
        if (!string.Equals(a: name, b: SessionAuthentication.Scheme, comparisonType: StringComparison.Ordinal))
        {
            return;
        }

        SessionOptions session = _sessionOptions.Value;
        options.Cookie.Name = SessionAuthentication.CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Path = CookiePath;
        options.Cookie.SecurePolicy = session.CookieSecure;
        options.ExpireTimeSpan = session.Lifetime;
        options.SlidingExpiration = true;
        options.EventsType = typeof(SessionCookieEvents);
    }

    /// <inheritdoc />
    public void Configure(CookieAuthenticationOptions options)
    {
        Configure(name: Options.DefaultName, options: options);
    }

    private const string CookiePath = "/";

    private readonly IOptions<SessionOptions> _sessionOptions;
}
