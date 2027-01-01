using System;
using System.Security.Claims;

namespace ResumeConstructor.Core.API.Session;

/// <summary>
/// The names of the session and the principal it holds. A session is one cookie of plain cookie authentication:
/// its principal holds the id of the account and the security stamp the account had when it signed in, and
/// nothing else: no address, no name and no role. A change of a name here ends every session.
/// </summary>
internal static class SessionAuthentication
{
    /// <summary>
    /// The name of the one authentication scheme, which is the default scheme and the scheme of challenges.
    /// </summary>
    internal const string Scheme = "Session";

    /// <summary>The name of the session cookie.</summary>
    internal const string CookieName = "rc_session";

    /// <summary>The type of the claim that holds the id of the account, in the format <c>D</c>.</summary>
    internal const string AccountIdClaim = "account_id";

    /// <summary>
    /// The type of the claim that holds the security stamp the account had when the session began.
    /// </summary>
    internal const string StampClaim = "security_stamp";

    /// <summary>
    /// Makes the principal of a session: one identity of the session scheme with the two claims.
    /// </summary>
    /// <param name="accountId">The id of the account that signed in.</param>
    /// <param name="securityStamp">The security stamp of the account when it signed in.</param>
    /// <returns>The principal to sign in with the session scheme.</returns>
    internal static ClaimsPrincipal CreatePrincipal(Guid accountId, string securityStamp)
    {
        var identity = new ClaimsIdentity(
                claims:
                [
                    new Claim(type: AccountIdClaim, value: accountId.ToString(format: AccountIdFormat)),
                    new Claim(type: StampClaim, value: securityStamp),
                ],
                authenticationType: Scheme);
        return new ClaimsPrincipal(identity: identity);
    }

    /// <summary>
    /// Reads the id of the account from the principal of a request. It is the one place that reads it: every
    /// handler that needs the account of a request asks here or through <see cref="TryGetSession"/>.
    /// </summary>
    /// <param name="principal">The principal of the request.</param>
    /// <param name="accountId">The id of the account when the method answers true.</param>
    /// <returns>
    /// True when the principal is authenticated and holds the claim <see cref="AccountIdClaim"/> with an id in
    /// the format <c>D</c>; false for a request without a session and for a claim of another shape.
    /// </returns>
    internal static bool TryGetAccountId(ClaimsPrincipal principal, out Guid accountId)
    {
        accountId = Guid.Empty;
        return principal.Identity is { IsAuthenticated: true }
                && Guid.TryParseExact(
                        input: principal.FindFirst(type: AccountIdClaim)?.Value,
                        format: AccountIdFormat,
                        result: out accountId);
    }

    /// <summary>
    /// Reads the id of the account and the security stamp from the principal of a request. Every handler that
    /// changes a way in asks here and passes the stamp on, so the change is stored only while the stamp is the
    /// one of the account.
    /// </summary>
    /// <param name="principal">The principal of the request.</param>
    /// <param name="accountId">The id of the account when the method answers true.</param>
    /// <param name="securityStamp">The security stamp of the session when the method answers true.</param>
    /// <returns>
    /// True when <see cref="TryGetAccountId"/> is true and the principal holds the claim
    /// <see cref="StampClaim"/>.
    /// </returns>
    internal static bool TryGetSession(ClaimsPrincipal principal, out Guid accountId, out string securityStamp)
    {
        string? stamp = principal.FindFirst(type: StampClaim)?.Value;
        securityStamp = stamp ?? string.Empty;
        return TryGetAccountId(principal: principal, accountId: out accountId) && stamp is not null;
    }

    private const string AccountIdFormat = "D";
}
