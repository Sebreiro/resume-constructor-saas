namespace ResumeConstructor.Core.API.Abstractions.Account;

/// <summary>
/// The body of <c>POST /api/account/google/start</c>: what the sign-in at Google is started for and, for a
/// sign-in, the path of the app the visitor wanted to open.
/// </summary>
public sealed class GoogleStartRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="GoogleStartRequestDto"/> class.</summary>
    /// <param name="purpose">What the sign-in at Google is started for.</param>
    /// <param name="returnTo">
    /// The path of the app the visitor wanted to open, which the app gets back after the sign-in; otherwise
    /// <see langword="null"/>. A body may leave the member out.
    /// </param>
    public GoogleStartRequestDto(GooglePurpose purpose, string? returnTo = null)
    {
        Purpose = purpose;
        ReturnTo = returnTo;
    }

    /// <summary>Gets what the sign-in at Google is started for.</summary>
    public GooglePurpose Purpose { get; private set; }

    /// <summary>
    /// Gets the path of the app the visitor wanted to open; otherwise <see langword="null"/>. The service keeps
    /// it for the time of the sign-in and gives it back to the app as it came: it never reads it and never
    /// sends the browser to it. A value of more than 512 characters, or of more than 2000 bytes as escaped JSON
    /// text, is not kept.
    /// </summary>
    public string? ReturnTo { get; private set; }
}
