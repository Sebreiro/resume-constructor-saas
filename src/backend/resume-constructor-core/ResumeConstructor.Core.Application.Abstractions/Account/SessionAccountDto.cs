namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// What a session shows of its account: the e-mail address and the language. It holds no id, no password hash
/// and no security stamp.
/// </summary>
public sealed class SessionAccountDto
{
    /// <summary>Initializes a new instance of the <see cref="SessionAccountDto"/> class.</summary>
    /// <param name="email">The e-mail address of the account, which is its sign-in name.</param>
    /// <param name="language">The code of the language of the account.</param>
    public SessionAccountDto(string email, string language)
    {
        Email = email;
        Language = language;
    }

    /// <summary>Gets the e-mail address of the account, which is its sign-in name.</summary>
    public string Email { get; private set; }

    /// <summary>Gets the code of the language of the account.</summary>
    public string Language { get; private set; }
}
