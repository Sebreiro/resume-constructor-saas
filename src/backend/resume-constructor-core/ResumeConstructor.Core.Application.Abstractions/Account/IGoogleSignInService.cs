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

    /// <summary>
    /// Finishes a sign-in when the browser came back from the identity provider: it redeems the code for the
    /// identity of a person and applies the linking rule. A code the provider does not redeem for a person ends
    /// as <see cref="GoogleCallbackOutcome.Failed"/>. An account that stores a link to the Google account ends
    /// as <see cref="GoogleCallbackOutcome.SignedIn"/> with its id and its security stamp; the account is found
    /// by the subject of the Google account and never by an e-mail address, and it is opened whatever Google
    /// says about the address, but never while its own address is not verified, which ends as failed. Without
    /// such an account, the sign-in ends as <see cref="GoogleCallbackOutcome.EmailNotVerified"/> when Google
    /// does not call the address verified, as <see cref="GoogleCallbackOutcome.AccountExists"/> when an account
    /// whose address is verified holds the address, and otherwise as
    /// <see cref="GoogleCallbackOutcome.SignUpPending"/> with the subject and the address. The call makes no
    /// account, links nothing, signs nobody in, neither asks nor changes the count of wrong passwords of an
    /// account, and writes no log line.
    /// </summary>
    /// <param name="completion">The code of the provider and the values the caller kept since the start.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result says how the sign-in ended, with what belongs to that outcome.</returns>
    Task<GoogleCallbackResultDto> CompleteAsync(GoogleCompletionDto completion, CancellationToken cancellationToken);
}
