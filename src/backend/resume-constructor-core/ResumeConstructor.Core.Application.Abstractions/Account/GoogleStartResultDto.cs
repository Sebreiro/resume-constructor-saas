namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How the start of a sign-in with Google ended, and what belongs to a start that is
/// <see cref="GoogleStartOutcome.Started"/> alone: the address the browser goes to, and the three values the
/// caller keeps until the browser returns. Every other result holds the outcome and nothing else.
/// </summary>
public sealed class GoogleStartResultDto
{
    /// <summary>Initializes a new instance of the <see cref="GoogleStartResultDto"/> class.</summary>
    /// <param name="outcome">How the start ended.</param>
    /// <param name="address">
    /// The absolute address of the identity provider the browser goes to, when the sign-in was started;
    /// otherwise nothing.
    /// </param>
    /// <param name="state">
    /// The state value the identity provider sends back with the browser, when the sign-in was started;
    /// otherwise nothing.
    /// </param>
    /// <param name="nonce">
    /// The nonce the identity provider puts into its answer about the person, when the sign-in was started;
    /// otherwise nothing.
    /// </param>
    /// <param name="codeVerifier">
    /// The PKCE verifier that is sent when the code is redeemed, when the sign-in was started; otherwise
    /// nothing.
    /// </param>
    public GoogleStartResultDto(
            GoogleStartOutcome outcome,
            string? address,
            string? state,
            string? nonce,
            string? codeVerifier)
    {
        Outcome = outcome;
        Address = address;
        State = state;
        Nonce = nonce;
        CodeVerifier = codeVerifier;
    }

    /// <summary>Gets how the start ended.</summary>
    public GoogleStartOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the absolute address of the identity provider the browser goes to, when the sign-in was started;
    /// otherwise nothing.
    /// </summary>
    public string? Address { get; private set; }

    /// <summary>
    /// Gets the state value the identity provider sends back with the browser, when the sign-in was started;
    /// otherwise nothing. The caller keeps it for the browser that started the sign-in and writes it to no log.
    /// </summary>
    public string? State { get; private set; }

    /// <summary>
    /// Gets the nonce the identity provider puts into its answer about the person, when the sign-in was
    /// started; otherwise nothing. The caller keeps it until the code is redeemed and writes it to no log.
    /// </summary>
    public string? Nonce { get; private set; }

    /// <summary>
    /// Gets the PKCE verifier that is sent when the code is redeemed, when the sign-in was started; otherwise
    /// nothing. The caller keeps it until the code is redeemed and writes it to no log.
    /// </summary>
    public string? CodeVerifier { get; private set; }
}
