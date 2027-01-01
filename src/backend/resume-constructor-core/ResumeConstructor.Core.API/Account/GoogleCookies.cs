using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Session;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// Writes, reads and deletes the cookies of a sign-in with Google, which hold what the service keeps between
/// two requests of one browser. A cookie holds its payload as JSON that Data Protection encrypts and signs
/// with a purpose of the cookie's own, so a browser can neither read it nor change it nor pass it off as
/// another cookie. It is <c>HttpOnly</c>, so no script reads it, <c>SameSite=Lax</c>, so the browser sends it
/// when the identity provider sends it back to the callback, limited to the path <see cref="CookiePath"/>, and
/// <c>Secure</c> as the setting <c>Session:CookieSecure</c> says, like the session cookie. The time a cookie
/// was issued is inside its payload and is compared with the clock of the service: the max age of a cookie is
/// only a request to the browser. A cookie that is missing, cannot be read or is too old reads as none, and no
/// read throws. An answer names a cookie at most once: a cookie that is set replaces what the same answer said
/// of it before. No value of a cookie is written to a log.
/// </summary>
internal sealed class GoogleCookies
{
    /// <summary>Initializes a new instance of the <see cref="GoogleCookies"/> class.</summary>
    /// <param name="dataProtectionProvider">The provider of the protector of each cookie.</param>
    /// <param name="timeProvider">The clock of the service.</param>
    /// <param name="flowOptions">The lifetimes of the cookies.</param>
    /// <param name="sessionOptions">The settings of the session, which say when a cookie is Secure.</param>
    public GoogleCookies(
            IDataProtectionProvider dataProtectionProvider,
            TimeProvider timeProvider,
            IOptions<GoogleFlowOptions> flowOptions,
            IOptions<SessionOptions> sessionOptions)
    {
        _flowProtector = dataProtectionProvider.CreateProtector(purpose: FlowPurpose);
        _pendingSignUpProtector = dataProtectionProvider.CreateProtector(purpose: PendingSignUpPurpose);
        _timeProvider = timeProvider;
        _flowOptions = flowOptions;
        _sessionOptions = sessionOptions;
    }

    /// <summary>The name of the flow cookie, which lives from the start of a sign-in to its callback.</summary>
    internal const string FlowCookieName = "rc_google_flow";

    /// <summary>
    /// The name of the cookie of a pending sign-up, which lives from the callback of a sign-in with a new
    /// Google account to the acceptance of the documents.
    /// </summary>
    internal const string PendingSignUpCookieName = "rc_google_sign_up";

    /// <summary>
    /// The path of every cookie of a sign-in with Google: the browser sends them to the routes under it only.
    /// </summary>
    internal const string CookiePath = "/api/account/google";

    /// <summary>
    /// The purpose Data Protection protects the flow cookie with. No other cookie and no token has it, so
    /// nothing else that the service protects reads as a flow cookie.
    /// </summary>
    internal const string FlowPurpose = "ResumeConstructor.Core.API.Account.GoogleCookies.Flow";

    /// <summary>
    /// The purpose Data Protection protects the cookie of a pending sign-up with. It differs from
    /// <see cref="FlowPurpose"/>, so a flow cookie never reads as a pending sign-up, nor the other way round.
    /// </summary>
    internal const string PendingSignUpPurpose = "ResumeConstructor.Core.API.Account.GoogleCookies.PendingSignUp";

    /// <summary>
    /// Sets the flow cookie on the answer of a request, with the values of a sign-in that was just started and
    /// the current time as its issue time. Its max age is the setting <c>Google:FlowLifetime</c>. A flow
    /// cookie the browser already has is replaced, so the earlier sign-in of that browser has ended.
    /// </summary>
    /// <param name="httpContext">The request whose answer gets the cookie.</param>
    /// <param name="state">The state value the identity provider sends back with the browser.</param>
    /// <param name="nonce">The nonce the identity provider puts into its answer about the person.</param>
    /// <param name="codeVerifier">The PKCE verifier that is sent when the code is redeemed.</param>
    /// <param name="purpose">What the sign-in was started for.</param>
    /// <param name="accountId">The id of the account that connects the Google account; nothing for a sign-in.</param>
    /// <param name="returnTo">The path of the app the visitor wanted to open, or nothing.</param>
    internal void WriteFlow(
            HttpContext httpContext,
            string state,
            string nonce,
            string codeVerifier,
            GooglePurpose purpose,
            Guid? accountId,
            string? returnTo)
    {
        var flow = new GoogleFlowState(
                state: state,
                nonce: nonce,
                codeVerifier: codeVerifier,
                purpose: purpose,
                accountId: accountId,
                returnTo: returnTo,
                issuedAt: _timeProvider.GetUtcNow());
        CookieOptions options = OptionsOf(httpContext: httpContext);
        options.MaxAge = _flowOptions.Value.FlowLifetime;
        Set(
                httpContext: httpContext,
                name: FlowCookieName,
                value: _flowProtector.Protect(plaintext: JsonSerializer.Serialize(value: flow, options: _payloadJson)),
                options: options);
    }

    /// <summary>
    /// Reads the flow cookie of a request and deletes it, so a flow cookie is used once. The answer deletes
    /// the cookie first, with the path it was set with, whatever the request carries. Then the cookie is read:
    /// a request without the cookie, a value that Data Protection does not accept, a payload of another shape
    /// and a cookie that was issued <c>Google:FlowLifetime</c> ago or earlier all read as none.
    /// </summary>
    /// <param name="httpContext">The request that carries the cookie, whose answer deletes it.</param>
    /// <returns>What the flow cookie holds, or nothing.</returns>
    internal GoogleFlowState? TakeFlow(HttpContext httpContext)
    {
        string? value = httpContext.Request.Cookies[key: FlowCookieName];
        DeleteFlow(httpContext: httpContext);
        GoogleFlowState? flow = Read<GoogleFlowState>(value: value, protector: _flowProtector);
        return flow is not null && IsYoungerThan(issuedAt: flow.IssuedAt, lifetime: _flowOptions.Value.FlowLifetime)
                ? flow
                : null;
    }

    /// <summary>
    /// Deletes the flow cookie on the answer of a request, with the path it was set with, whatever the request
    /// carries, and reads nothing. A request that is refused before its flow cookie is taken ends its sign-in
    /// with it.
    /// </summary>
    /// <param name="httpContext">The request whose answer deletes the cookie.</param>
    internal void DeleteFlow(HttpContext httpContext)
    {
        httpContext.Response.Cookies.Delete(key: FlowCookieName, options: OptionsOf(httpContext: httpContext));
    }

    /// <summary>
    /// Sets the cookie of a pending sign-up on the answer of a request, with who Google said the person is and
    /// the current time as its issue time. Its max age is the setting <c>Google:SignUpLifetime</c>. A cookie of
    /// a pending sign-up the browser already has is replaced, and an answer that deleted the cookie before now
    /// sets it and no longer deletes it.
    /// </summary>
    /// <param name="httpContext">The request whose answer gets the cookie.</param>
    /// <param name="subject">The subject of the Google account.</param>
    /// <param name="email">The e-mail address Google reports for its account and calls verified.</param>
    internal void WritePendingSignUp(HttpContext httpContext, string subject, string email)
    {
        var pending = new GooglePendingSignUp(subject: subject, email: email, issuedAt: _timeProvider.GetUtcNow());
        CookieOptions options = OptionsOf(httpContext: httpContext);
        options.MaxAge = _flowOptions.Value.SignUpLifetime;
        Set(
                httpContext: httpContext,
                name: PendingSignUpCookieName,
                value: _pendingSignUpProtector.Protect(
                        plaintext: JsonSerializer.Serialize(value: pending, options: _payloadJson)),
                options: options);
    }

    /// <summary>
    /// Reads the cookie of a pending sign-up of a request and leaves it in place. A request without the
    /// cookie, a value that Data Protection does not accept, a payload of another shape and a cookie that was
    /// issued <c>Google:SignUpLifetime</c> ago or earlier all read as none.
    /// </summary>
    /// <param name="httpContext">The request that carries the cookie.</param>
    /// <returns>What the cookie of a pending sign-up holds, or nothing.</returns>
    internal GooglePendingSignUp? ReadPendingSignUp(HttpContext httpContext)
    {
        GooglePendingSignUp? pending = Read<GooglePendingSignUp>(
                value: httpContext.Request.Cookies[key: PendingSignUpCookieName],
                protector: _pendingSignUpProtector);
        return pending is not null
                && IsYoungerThan(issuedAt: pending.IssuedAt, lifetime: _flowOptions.Value.SignUpLifetime)
                ? pending
                : null;
    }

    /// <summary>
    /// Deletes the cookie of a pending sign-up on the answer of a request, with the path it was set with,
    /// whatever the request carries.
    /// </summary>
    /// <param name="httpContext">The request whose answer deletes the cookie.</param>
    internal void DeletePendingSignUp(HttpContext httpContext)
    {
        httpContext.Response.Cookies.Delete(
                key: PendingSignUpCookieName,
                options: OptionsOf(httpContext: httpContext));
    }

    private static readonly JsonSerializerOptions _payloadJson = new()
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    private readonly IDataProtector _flowProtector;
    private readonly IDataProtector _pendingSignUpProtector;
    private readonly TimeProvider _timeProvider;
    private readonly IOptions<GoogleFlowOptions> _flowOptions;
    private readonly IOptions<SessionOptions> _sessionOptions;

    private static TPayload? Read<TPayload>(string? value, IDataProtector protector)
            where TPayload : class
    {
        if (string.IsNullOrEmpty(value: value))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<TPayload>(
                    json: protector.Unprotect(protectedData: value),
                    options: _payloadJson);
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException)
        {
            return null;
        }
    }

    private static void Set(HttpContext httpContext, string name, string value, CookieOptions options)
    {
        string prefix = name + "=";
        string?[] others =
        [
            .. httpContext.Response.Headers.SetCookie.Where(predicate: header => header is null
                    || !header.StartsWith(value: prefix, comparisonType: StringComparison.Ordinal)),
        ];
        httpContext.Response.Headers.SetCookie = others;
        httpContext.Response.Cookies.Append(key: name, value: value, options: options);
    }

    private bool IsYoungerThan(DateTimeOffset issuedAt, TimeSpan lifetime)
    {
        return _timeProvider.GetUtcNow() - issuedAt < lifetime;
    }

    private CookieOptions OptionsOf(HttpContext httpContext)
    {
        CookieSecurePolicy secure = _sessionOptions.Value.CookieSecure;
        return new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Path = CookiePath,
            Secure = secure == CookieSecurePolicy.Always
                    || (secure == CookieSecurePolicy.SameAsRequest && httpContext.Request.IsHttps),
        };
    }
}
