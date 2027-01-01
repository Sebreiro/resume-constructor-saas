using System;
using ResumeConstructor.Core.API.Abstractions.Account;

namespace ResumeConstructor.Core.API.Account;

/// <summary>
/// What the service keeps of one sign-in at Google between the start and the callback. It is the payload of
/// the flow cookie: <see cref="GoogleCookies"/> writes it as protected JSON into the browser that started the
/// sign-in and reads it back when the identity provider sends that browser to the callback. No part of it is
/// stored on the server, and none is written to a log.
/// </summary>
internal sealed class GoogleFlowState
{
    /// <summary>Initializes a new instance of the <see cref="GoogleFlowState"/> class.</summary>
    /// <param name="state">The state value the identity provider sends back with the browser.</param>
    /// <param name="nonce">The nonce the identity provider puts into its answer about the person.</param>
    /// <param name="codeVerifier">The PKCE verifier that is sent when the code is redeemed.</param>
    /// <param name="purpose">What the sign-in was started for.</param>
    /// <param name="accountId">
    /// The id of the account that connects the Google account; nothing for a sign-in.
    /// </param>
    /// <param name="returnTo">
    /// The path of the app the visitor wanted to open, as the app gave it; nothing when it gave none or one
    /// that is too long.
    /// </param>
    /// <param name="issuedAt">When the sign-in was started.</param>
    public GoogleFlowState(
            string state,
            string nonce,
            string codeVerifier,
            GooglePurpose purpose,
            Guid? accountId,
            string? returnTo,
            DateTimeOffset issuedAt)
    {
        State = state;
        Nonce = nonce;
        CodeVerifier = codeVerifier;
        Purpose = purpose;
        AccountId = accountId;
        ReturnTo = returnTo;
        IssuedAt = issuedAt;
    }

    /// <summary>
    /// Gets the state value the identity provider sends back with the browser. The callback compares it with
    /// the value of its query, so only the browser that started the sign-in can finish it.
    /// </summary>
    public string State { get; private set; }

    /// <summary>Gets the nonce the identity provider puts into its answer about the person.</summary>
    public string Nonce { get; private set; }

    /// <summary>Gets the PKCE verifier that is sent when the code is redeemed.</summary>
    public string CodeVerifier { get; private set; }

    /// <summary>Gets what the sign-in was started for.</summary>
    public GooglePurpose Purpose { get; private set; }

    /// <summary>Gets the id of the account that connects the Google account; nothing for a sign-in.</summary>
    public Guid? AccountId { get; private set; }

    /// <summary>
    /// Gets the path of the app the visitor wanted to open, as the app gave it; nothing when it gave none or
    /// one that is too long. The service never reads it and never sends the browser to it: it gives it back to
    /// the app, which decides by its own list of paths.
    /// </summary>
    public string? ReturnTo { get; private set; }

    /// <summary>
    /// Gets when the sign-in was started, by the clock of the service. The cookie is too old when this time
    /// lies further back than the lifetime of the flow.
    /// </summary>
    public DateTimeOffset IssuedAt { get; private set; }
}
