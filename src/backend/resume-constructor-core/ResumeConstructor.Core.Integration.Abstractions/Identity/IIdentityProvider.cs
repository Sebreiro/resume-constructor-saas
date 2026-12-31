using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Integration.Abstractions.Identity;

/// <summary>
/// Reaches an identity provider outside the product, which says who a person is. The port says what is asked
/// and nothing about the way: it names no provider, no protocol library and no token, and it keeps nothing
/// between its two calls.
/// </summary>
public interface IIdentityProvider
{
    /// <summary>
    /// Builds the address the browser goes to, so that the person signs in at the provider. The caller passes
    /// the absolute redirect address the provider sends the browser back to. The adapter makes the state value,
    /// the nonce and the PKCE verifier with the system's random generator and returns them with the address; the
    /// caller keeps them until the browser returns. The answer is <see langword="null"/> when the provider could
    /// not be reached, so there is no address to go to.
    /// </summary>
    /// <param name="redirectAddress">The absolute address the provider sends the browser back to.</param>
    /// <param name="cancellationToken">A token that cancels the call before the address is built.</param>
    /// <returns>The address to go to with the values of this sign-in, or <see langword="null"/>.</returns>
    Task<IdentityRequestDto?> StartAsync(string redirectAddress, CancellationToken cancellationToken);

    /// <summary>
    /// Redeems the code the provider gave the browser for the identity of the person. Every failure is one
    /// outcome with no detail: a refused code, an answer that does not pass its checks and a provider that
    /// cannot be reached all read the same. The adapter logs no part of a code or a token.
    /// </summary>
    /// <param name="redemption">The code with the values the sign-in was started with.</param>
    /// <param name="cancellationToken">A token that cancels the call before the code is redeemed.</param>
    /// <returns>The outcome: the identity of the person, or a failure with no detail.</returns>
    Task<IdentityOutcomeDto> RedeemAsync(IdentityRedemptionDto redemption, CancellationToken cancellationToken);
}
