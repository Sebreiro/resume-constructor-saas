namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>How a sign-in with Google ended when the browser came back from the identity provider.</summary>
public enum GoogleCallbackOutcome
{
    /// <summary>Not an outcome. No sign-in ends with it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>
    /// An account stores a link to the Google account: the result holds the id and the security stamp of that
    /// account, and the caller signs it in.
    /// </summary>
    SignedIn = 1,

    /// <summary>
    /// No account stores a link to the Google account, Google says the address is verified, and no account
    /// whose address is verified holds the address: a sign-up with Google starts. The result holds the subject
    /// and the address of the Google account. No account is made or opened.
    /// </summary>
    SignUpPending = 2,

    /// <summary>
    /// No account stores a link to the Google account, and Google does not say that the address is verified.
    /// Nothing is made and nothing is opened.
    /// </summary>
    EmailNotVerified = 3,

    /// <summary>
    /// No account stores a link to the Google account, and an account whose address is verified holds the
    /// address Google reports. That account is not opened and not linked.
    /// </summary>
    AccountExists = 4,

    /// <summary>
    /// The sign-in failed: the identity provider did not vouch for a person, or the linked account cannot be
    /// opened. Nothing is made and nothing is opened.
    /// </summary>
    Failed = 5,
}
