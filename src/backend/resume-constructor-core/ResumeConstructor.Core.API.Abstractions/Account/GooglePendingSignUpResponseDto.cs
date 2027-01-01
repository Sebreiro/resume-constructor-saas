namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>GET /api/account/google/pending-sign-up</c>: whether a sign-up with Google is pending in the
/// browser that asks and, when one is, the e-mail address Google reported for its account. An answer without a
/// pending sign-up holds the state alone. The body never holds the identifier Google gives its account.
/// </summary>
public sealed class GooglePendingSignUpResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="GooglePendingSignUpResponseDto"/> class.</summary>
    /// <param name="state">Whether a sign-up with Google is pending.</param>
    /// <param name="email">
    /// The e-mail address Google reported when a sign-up is pending; otherwise <see langword="null"/>.
    /// </param>
    public GooglePendingSignUpResponseDto(GooglePendingSignUpState state, string? email)
    {
        State = state;
        Email = email;
    }

    /// <summary>Gets whether a sign-up with Google is pending.</summary>
    public GooglePendingSignUpState State { get; private set; }

    /// <summary>
    /// Gets the e-mail address Google reported for its account when a sign-up is pending, which becomes the
    /// address of the account that the sign-up makes; otherwise <see langword="null"/>, and the member is left
    /// out of the answer.
    /// </summary>
    public string? Email { get; private set; }
}
