using System;
using Microsoft.AspNetCore.Http;

namespace ResumeConstructor.Core.API.Session;

/// <summary>
/// The settings of the session, bound from the section <c>Session</c>. The setters are private; the binder
/// writes them. <see cref="SessionOptionsValidator"/> refuses a host whose two times are not positive, and a host
/// outside the Development environment whose session cookie is not always Secure.
/// </summary>
internal sealed class SessionOptions
{
    /// <summary>
    /// Gets when the session cookie carries the <c>Secure</c> attribute: <c>Always</c>, or
    /// <c>SameAsRequest</c>, which sets it only on an answer to a request over HTTPS. A host without the
    /// setting sets the attribute always.
    /// </summary>
    public CookieSecurePolicy CookieSecure { get; private set; } = CookieSecurePolicy.Always;

    /// <summary>
    /// Gets how long a session lasts after its last renewal. The cookie expires after this time, and a request
    /// in the second half of it renews the cookie.
    /// </summary>
    public TimeSpan Lifetime { get; private set; }

    /// <summary>
    /// Gets how often the security stamp of a session is compared with the stored stamp of its account.
    /// </summary>
    public TimeSpan StampCheckInterval { get; private set; }

    /// <summary>The name of the section of the settings that holds the session.</summary>
    internal const string SectionName = "Session";
}
