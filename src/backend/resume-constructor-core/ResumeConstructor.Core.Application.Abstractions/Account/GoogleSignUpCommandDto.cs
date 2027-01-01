namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// What a sign-up with Google needs. Two values say who signs up, and they are what Google said at the sign-in
/// that started the sign-up: the subject of the Google account and the e-mail address Google reported and
/// called verified. The caller kept them for the browser since then and never takes them from a request body.
/// The other four are what the visitor gave: the acceptance of the terms of service and the privacy policy with
/// the version names of the two documents the visitor saw, and the language of the app.
/// </summary>
public sealed class GoogleSignUpCommandDto
{
    /// <summary>Initializes a new instance of the <see cref="GoogleSignUpCommandDto"/> class.</summary>
    /// <param name="subject">The subject of the Google account: the identifier Google gives it.</param>
    /// <param name="email">The e-mail address Google reported for its account and called verified.</param>
    /// <param name="acceptsDocuments">
    /// Whether the visitor accepts the terms of service and the privacy policy.
    /// </param>
    /// <param name="termsVersion">The version name of the terms of service the visitor saw.</param>
    /// <param name="privacyVersion">The version name of the privacy policy the visitor saw.</param>
    /// <param name="language">The code of the language the visitor uses the app in.</param>
    public GoogleSignUpCommandDto(
            string subject,
            string email,
            bool acceptsDocuments,
            string termsVersion,
            string privacyVersion,
            string language)
    {
        Subject = subject;
        Email = email;
        AcceptsDocuments = acceptsDocuments;
        TermsVersion = termsVersion;
        PrivacyVersion = privacyVersion;
        Language = language;
    }

    /// <summary>
    /// Gets the subject of the Google account: the identifier Google gives it. The new account is linked to it.
    /// It is written to no log.
    /// </summary>
    public string Subject { get; private set; }

    /// <summary>
    /// Gets the e-mail address Google reported for its account and called verified. It becomes the address of
    /// the new account.
    /// </summary>
    public string Email { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the visitor accepts the terms of service and the privacy policy.
    /// </summary>
    public bool AcceptsDocuments { get; private set; }

    /// <summary>Gets the version name of the terms of service the visitor saw.</summary>
    public string TermsVersion { get; private set; }

    /// <summary>Gets the version name of the privacy policy the visitor saw.</summary>
    public string PrivacyVersion { get; private set; }

    /// <summary>Gets the code of the language the visitor uses the app in.</summary>
    public string Language { get; private set; }
}
