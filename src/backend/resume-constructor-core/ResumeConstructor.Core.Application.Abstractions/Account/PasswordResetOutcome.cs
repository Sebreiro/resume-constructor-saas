namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a request about a password reset ended: the request for the e-mail with the reset link, or the use of
/// the link with a new password. No value tells whether an address has an account, and no value tells what was
/// wrong with a link.
/// </summary>
public enum PasswordResetOutcome
{
    /// <summary>Not an outcome. No request ends with it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>
    /// The request was taken. For a link it means the new password is set. For a request for the e-mail it
    /// means only that the request was taken: it is the outcome for every address shaped like one, whether an
    /// e-mail is sent or not.
    /// </summary>
    Done = 1,

    /// <summary>A value of the request breaks a rule; the result names each field and its rule.</summary>
    Invalid = 2,

    /// <summary>
    /// The link cannot be used, and nothing was changed. Every cause is this one outcome on purpose: an id that
    /// is no id, an id of no account, an empty or broken token, the token of another account or of another kind
    /// of link, a token that was used before and a token older than its lifetime.
    /// </summary>
    LinkInvalid = 3,
}
