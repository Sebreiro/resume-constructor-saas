namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The result codes of the Google callback. The callback always answers with a redirect to a page of the web
/// app, and when a sign-in was refused or failed, or a connect has ended, it adds one of these values to the
/// address it redirects to, as the query value named <see cref="QueryName"/>. The web app holds the same names
/// in one place of its own and shows its own text for each. Values are only ever added, never renamed.
/// </summary>
public static class GoogleResultCodes
{
    /// <summary>The name of the query value that carries a result code.</summary>
    public const string QueryName = "google";

    /// <summary>The person cancelled the sign-in at Google.</summary>
    public const string Cancelled = "cancelled";

    /// <summary>The sign-in failed: Google could not be reached, or its answer did not pass a check.</summary>
    public const string Failed = "failed";

    /// <summary>Google does not state that the e-mail address is verified, so nothing was made or opened.</summary>
    public const string EmailNotVerified = "email-not-verified";

    /// <summary>
    /// An account with the e-mail address exists and stores no link to this Google account, so it was not opened.
    /// </summary>
    public const string AccountExists = "account-exists";

    /// <summary>The Google account is already connected to another account, so it was not connected.</summary>
    public const string GoogleInUse = "google-in-use";

    /// <summary>The Google account is now connected to the account of the signed-in user.</summary>
    public const string Connected = "connected";
}
