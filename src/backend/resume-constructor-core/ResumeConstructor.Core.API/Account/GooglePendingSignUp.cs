using System;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// What the service keeps of a sign-up with Google between the callback and the acceptance of the documents:
/// who Google said the person is. It is the payload of the cookie of a pending sign-up:
/// <see cref="GoogleCookies"/> writes it as protected JSON into the browser that finished the sign-in at Google
/// and reads it back when that browser accepts the documents. No part of it is stored on the server, and none
/// is written to a log.
/// </summary>
internal sealed class GooglePendingSignUp
{
    /// <summary>Initializes a new instance of the <see cref="GooglePendingSignUp"/> class.</summary>
    /// <param name="subject">The subject of the Google account: the identifier Google gives it.</param>
    /// <param name="email">The e-mail address Google reports for its account and calls verified.</param>
    /// <param name="issuedAt">When the callback started the sign-up.</param>
    public GooglePendingSignUp(string subject, string email, DateTimeOffset issuedAt)
    {
        Subject = subject;
        Email = email;
        IssuedAt = issuedAt;
    }

    /// <summary>
    /// Gets the subject of the Google account: the identifier Google gives it. The account that the sign-up
    /// makes is linked to it.
    /// </summary>
    public string Subject { get; private set; }

    /// <summary>
    /// Gets the e-mail address Google reports for its account and calls verified. It becomes the address of
    /// the account that the sign-up makes.
    /// </summary>
    public string Email { get; private set; }

    /// <summary>
    /// Gets when the callback started the sign-up, by the clock of the service. The cookie is too old when
    /// this time lies further back than the lifetime of a pending sign-up.
    /// </summary>
    public DateTimeOffset IssuedAt { get; private set; }
}
