namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>How a sign-up with Google ended.</summary>
public enum GoogleSignUpOutcome
{
    /// <summary>Not an outcome. No sign-up ends with it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>
    /// The account is made, with its consents and its link to the Google account; the result holds its id and
    /// its security stamp.
    /// </summary>
    Created = 1,

    /// <summary>A value of the sign-up breaks a rule; the result names each field and its rule.</summary>
    Invalid = 2,

    /// <summary>
    /// The sign-up names a version of the terms of service or of the privacy policy that is not the current one.
    /// </summary>
    DocumentsChanged = 3,

    /// <summary>
    /// The sign-up that was pending can no longer be finished, and nothing was made or changed. The visitor
    /// starts again with a sign-in at Google, which tells what holds now.
    /// </summary>
    Expired = 4,
}
