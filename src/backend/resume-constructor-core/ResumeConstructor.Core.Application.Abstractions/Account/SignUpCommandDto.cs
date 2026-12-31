namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// What a visitor gives to sign up: the e-mail address and the password of the new account, the acceptance of
/// the terms of service and the privacy policy with the version names of the two documents the visitor saw, and
/// the language of the app.
/// </summary>
public sealed class SignUpCommandDto
{
    /// <summary>Initializes a new instance of the <see cref="SignUpCommandDto"/> class.</summary>
    /// <param name="email">The e-mail address of the new account, which is also its sign-in name.</param>
    /// <param name="password">The password of the new account, as the visitor typed it.</param>
    /// <param name="acceptsDocuments">
    /// Whether the visitor accepts the terms of service and the privacy policy.
    /// </param>
    /// <param name="termsVersion">The version name of the terms of service the visitor saw.</param>
    /// <param name="privacyVersion">The version name of the privacy policy the visitor saw.</param>
    /// <param name="language">The code of the language the visitor uses the app in.</param>
    public SignUpCommandDto(
            string email,
            string password,
            bool acceptsDocuments,
            string termsVersion,
            string privacyVersion,
            string language)
    {
        Email = email;
        Password = password;
        AcceptsDocuments = acceptsDocuments;
        TermsVersion = termsVersion;
        PrivacyVersion = privacyVersion;
        Language = language;
    }

    /// <summary>Gets the e-mail address of the new account, which is also its sign-in name.</summary>
    public string Email { get; private set; }

    /// <summary>Gets the password of the new account, as the visitor typed it.</summary>
    public string Password { get; private set; }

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
