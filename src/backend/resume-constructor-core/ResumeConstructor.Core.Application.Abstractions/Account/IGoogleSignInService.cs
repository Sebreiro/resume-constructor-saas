using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// The use cases of a sign-in with Google. The port keeps nothing between two calls: the caller holds the
/// values of a sign-in for the browser that started it.
/// </summary>
public interface IGoogleSignInService
{
    /// <summary>
    /// Starts a sign-in at the identity provider: it asks for the address the browser goes to. The caller
    /// passes the absolute redirect address the provider sends the browser back to, and keeps the state value,
    /// the nonce and the PKCE verifier of the result until the browser returns. A provider that cannot be
    /// reached ends as <see cref="GoogleStartOutcome.ProviderUnavailable"/> with no address. The start stores
    /// nothing and writes no log line.
    /// </summary>
    /// <param name="redirectAddress">The absolute address the provider sends the browser back to.</param>
    /// <param name="cancellationToken">A token that cancels the call before the address is built.</param>
    /// <returns>A task whose result says how the start ended, with the address and the values of a start.</returns>
    Task<GoogleStartResultDto> StartAsync(string redirectAddress, CancellationToken cancellationToken);
}
