namespace ResumeConstructor.Core.Integration.Abstractions.Identity;

/// <summary>
/// What is needed to redeem a code of the identity provider: the code, and the values the sign-in was started
/// with.
/// </summary>
public sealed class IdentityRedemptionDto
{
    /// <summary>Initializes a new instance of the <see cref="IdentityRedemptionDto"/> class.</summary>
    /// <param name="code">The code the provider gave the browser.</param>
    /// <param name="redirectAddress">The absolute redirect address the sign-in was started with.</param>
    /// <param name="nonce">The nonce the sign-in was started with.</param>
    /// <param name="codeVerifier">The PKCE verifier the sign-in was started with.</param>
    public IdentityRedemptionDto(string code, string redirectAddress, string nonce, string codeVerifier)
    {
        Code = code;
        RedirectAddress = redirectAddress;
        Nonce = nonce;
        CodeVerifier = codeVerifier;
    }

    /// <summary>Gets the code the provider gave the browser.</summary>
    public string Code { get; private set; }

    /// <summary>Gets the absolute redirect address the sign-in was started with.</summary>
    public string RedirectAddress { get; private set; }

    /// <summary>Gets the nonce the sign-in was started with.</summary>
    public string Nonce { get; private set; }

    /// <summary>Gets the PKCE verifier the sign-in was started with.</summary>
    public string CodeVerifier { get; private set; }
}
