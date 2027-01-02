using System;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The numbers of the limits, bound from the section <c>RateLimits</c> of the settings: eight entries, seven of
/// limits per client address and one, <see cref="ContentChange"/>, of a limit per account. It also holds the time
/// an account stays locked, bound from the setting <c>Account:LockoutDuration</c>: the sign-in window is checked
/// against it when the host starts. The setters are private; the binder writes them.
/// <see cref="RateLimitOptionsValidator"/> refuses a host whose numbers are not positive, or whose sign-in window
/// does not outlast the lockout.
/// </summary>
internal sealed class RateLimitOptions
{
    /// <summary>Gets the limit of the sign-up route.</summary>
    public RateLimitEntryOptions SignUp { get; private set; } = new();

    /// <summary>Gets the limit of the sign-in route.</summary>
    public RateLimitEntryOptions SignIn { get; private set; } = new();

    /// <summary>
    /// Gets the limit of the route that sends the verification e-mail again. The route that uses a verification
    /// link takes the same numbers and counts on its own.
    /// </summary>
    public RateLimitEntryOptions ResendVerification { get; private set; } = new();

    /// <summary>
    /// Gets the limit of the forgot-password route. The route that uses a reset link takes the same numbers and
    /// counts on its own.
    /// </summary>
    public RateLimitEntryOptions ForgotPassword { get; private set; } = new();

    /// <summary>Gets the limit of the route that starts a Google sign-in.</summary>
    public RateLimitEntryOptions GoogleStart { get; private set; } = new();

    /// <summary>
    /// Gets the limit of the callback of a Google sign-in, the route the identity provider sends the browser
    /// back to.
    /// </summary>
    public RateLimitEntryOptions GoogleCallback { get; private set; } = new();

    /// <summary>Gets the limit of the sign-up with Google.</summary>
    public RateLimitEntryOptions GoogleSignUp { get; private set; } = new();

    /// <summary>
    /// Gets the limit of content changes, which counts the changes of one account over every route that changes
    /// what the user wrote or chose: the library or a resume.
    /// </summary>
    public RateLimitEntryOptions ContentChange { get; private set; } = new();

    /// <summary>
    /// Gets how long an account stays locked after too many wrong passwords, from the setting
    /// <c>Account:LockoutDuration</c>. The data access layer owns the lockout; this layer reads the time only to
    /// check the sign-in window against it.
    /// </summary>
    public TimeSpan LockoutDuration { get; private set; }

    /// <summary>The name of the section of the settings that holds the eight entries of the limits.</summary>
    internal const string SectionName = "RateLimits";

    /// <summary>The name of the section of the settings that holds the lockout time.</summary>
    internal const string AccountSectionName = "Account";

    /// <summary>The full key of the setting that holds the lockout time.</summary>
    internal const string LockoutDurationKey = AccountSectionName + ":" + nameof(LockoutDuration);
}
