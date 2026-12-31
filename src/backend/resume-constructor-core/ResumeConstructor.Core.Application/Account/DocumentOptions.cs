namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The current version names of the two legal documents, bound from the section <c>Documents</c> of the
/// settings. A sign-up has to name both. The setters are private; the binder writes them.
/// <see cref="DocumentOptionsValidator"/> refuses a host with a blank version name.
/// </summary>
internal sealed class DocumentOptions
{
    /// <summary>Gets the current version name of the terms of service.</summary>
    public string TermsVersion { get; private set; } = string.Empty;

    /// <summary>Gets the current version name of the privacy policy.</summary>
    public string PrivacyVersion { get; private set; } = string.Empty;

    /// <summary>The name of the section of the settings that holds the values.</summary>
    internal const string SectionName = "Documents";
}
