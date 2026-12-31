namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>GET /api/account/session</c>: whether the caller is signed in and, when signed in, the e-mail
/// address and the language of the account. A signed-out answer holds the state alone. The body holds no id of
/// the account and no security stamp.
/// </summary>
public sealed class SessionResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="SessionResponseDto"/> class.</summary>
    /// <param name="state">Whether the caller is signed in.</param>
    /// <param name="email">
    /// The e-mail address of the account when the caller is signed in; otherwise <see langword="null"/>.
    /// </param>
    /// <param name="language">
    /// The code of the language of the account when the caller is signed in; otherwise <see langword="null"/>.
    /// </param>
    public SessionResponseDto(SessionState state, string? email, string? language)
    {
        State = state;
        Email = email;
        Language = language;
    }

    /// <summary>Gets whether the caller is signed in.</summary>
    public SessionState State { get; private set; }

    /// <summary>
    /// Gets the e-mail address of the account when the caller is signed in; otherwise <see langword="null"/>, and
    /// the member is left out of the answer.
    /// </summary>
    public string? Email { get; private set; }

    /// <summary>
    /// Gets the code of the language of the account when the caller is signed in; otherwise
    /// <see langword="null"/>, and the member is left out of the answer.
    /// </summary>
    public string? Language { get; private set; }
}
