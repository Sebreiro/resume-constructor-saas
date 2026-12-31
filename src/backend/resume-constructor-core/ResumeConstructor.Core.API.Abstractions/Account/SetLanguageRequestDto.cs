namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>PUT /api/account/language</c>: the code of the language the signed-in account changes to.
/// </summary>
public sealed class SetLanguageRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="SetLanguageRequestDto"/> class.</summary>
    /// <param name="language">The code of the new language of the account, such as <c>en</c> or <c>es</c>.</param>
    public SetLanguageRequestDto(string language)
    {
        Language = language;
    }

    /// <summary>Gets the code of the new language of the account, such as <c>en</c> or <c>es</c>.</summary>
    public string Language { get; private set; }
}
