namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// What the caller gives to finish a sign-in with Google: the code the identity provider sent back with the
/// browser, and the values the caller kept for that browser since the start. No value of it is written to a
/// log.
/// </summary>
public sealed class GoogleCompletionDto
{
    /// <summary>Initializes a new instance of the <see cref="GoogleCompletionDto"/> class.</summary>
    /// <param name="code">The code the identity provider sent back with the browser.</param>
    /// <param name="redirectAddress">
    /// The absolute redirect address the start gave the provider; the provider refuses a code that is redeemed
    /// with another one.
    /// </param>
    /// <param name="nonce">The nonce of the start, which the answer of the provider must hold.</param>
    /// <param name="codeVerifier">The PKCE verifier of the start.</param>
    public GoogleCompletionDto(string code, string redirectAddress, string nonce, string codeVerifier)
    {
        Code = code;
        RedirectAddress = redirectAddress;
        Nonce = nonce;
        CodeVerifier = codeVerifier;
    }

    /// <summary>Gets the code the identity provider sent back with the browser. It is redeemed once.</summary>
    public string Code { get; private set; }

    /// <summary>Gets the absolute redirect address the start gave the provider.</summary>
    public string RedirectAddress { get; private set; }

    /// <summary>Gets the nonce of the start, which the answer of the provider must hold.</summary>
    public string Nonce { get; private set; }

    /// <summary>Gets the PKCE verifier of the start.</summary>
    public string CodeVerifier { get; private set; }
}
