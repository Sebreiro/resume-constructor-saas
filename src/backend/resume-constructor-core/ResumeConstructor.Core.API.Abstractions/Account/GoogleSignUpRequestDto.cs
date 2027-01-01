namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>POST /api/account/google/sign-up</c>: the acceptance of the terms of service and the privacy
/// policy with the version names of the two documents the visitor saw, and the language of the app. It names
/// nobody: who signs up is what Google said at the sign-in that started the sign-up, which the service keeps for
/// the browser, so the body has no member for an e-mail address or for an account at Google.
/// </summary>
public sealed class GoogleSignUpRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="GoogleSignUpRequestDto"/> class.</summary>
    /// <param name="acceptsDocuments">
    /// Whether the visitor accepts the terms of service and the privacy policy.
    /// </param>
    /// <param name="termsVersion">The version name of the terms of service the visitor saw.</param>
    /// <param name="privacyVersion">The version name of the privacy policy the visitor saw.</param>
    /// <param name="language">The code of the language the visitor uses the app in.</param>
    public GoogleSignUpRequestDto(
            bool acceptsDocuments,
            string termsVersion,
            string privacyVersion,
            string language)
    {
        AcceptsDocuments = acceptsDocuments;
        TermsVersion = termsVersion;
        PrivacyVersion = privacyVersion;
        Language = language;
    }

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
