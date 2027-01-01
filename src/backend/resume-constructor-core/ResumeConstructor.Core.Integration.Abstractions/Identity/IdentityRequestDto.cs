namespace ResumeConstructor.Core.Integration.Abstractions.Identity;

/// <summary>
/// The start of one sign-in at the identity provider: the address the browser goes to, and the three values
/// the caller keeps until the browser returns.
/// </summary>
public sealed class IdentityRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="IdentityRequestDto"/> class.</summary>
    /// <param name="address">The absolute address of the provider the browser goes to.</param>
    /// <param name="state">The state value the provider sends back with the browser.</param>
    /// <param name="nonce">The nonce the provider puts into its answer about the person.</param>
    /// <param name="codeVerifier">The PKCE verifier that is sent when the code is redeemed.</param>
    public IdentityRequestDto(string address, string state, string nonce, string codeVerifier)
    {
        Address = address;
        State = state;
        Nonce = nonce;
        CodeVerifier = codeVerifier;
    }

    /// <summary>Gets the absolute address of the provider the browser goes to.</summary>
    public string Address { get; private set; }

    /// <summary>Gets the state value the provider sends back with the browser.</summary>
    public string State { get; private set; }

    /// <summary>Gets the nonce the provider puts into its answer about the person.</summary>
    public string Nonce { get; private set; }

    /// <summary>Gets the PKCE verifier that is sent when the code is redeemed.</summary>
    public string CodeVerifier { get; private set; }
}
