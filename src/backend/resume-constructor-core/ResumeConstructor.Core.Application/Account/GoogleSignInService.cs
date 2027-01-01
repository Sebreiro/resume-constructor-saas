using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.Integration.Abstractions.Identity;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The use cases of a sign-in with Google. It reaches the identity provider through the identity port and
/// names no provider, no protocol library and no type of the HTTP layer. It writes no log line, so no value of
/// a sign-in reaches a log.
/// </summary>
internal sealed class GoogleSignInService : IGoogleSignInService
{
    /// <summary>Initializes a new instance of the <see cref="GoogleSignInService"/> class.</summary>
    /// <param name="identityProvider">The port that reaches the identity provider.</param>
    public GoogleSignInService(IIdentityProvider identityProvider)
    {
        _identityProvider = identityProvider;
    }

    /// <inheritdoc />
    public async Task<GoogleStartResultDto> StartAsync(string redirectAddress, CancellationToken cancellationToken)
    {
        IdentityRequestDto? request = await _identityProvider.StartAsync(
                redirectAddress: redirectAddress,
                cancellationToken: cancellationToken);
        if (request is null)
        {
            return new GoogleStartResultDto(
                    outcome: GoogleStartOutcome.ProviderUnavailable,
                    address: null,
                    state: null,
                    nonce: null,
                    codeVerifier: null);
        }

        return new GoogleStartResultDto(
                outcome: GoogleStartOutcome.Started,
                address: request.Address,
                state: request.State,
                nonce: request.Nonce,
                codeVerifier: request.CodeVerifier);
    }

    private readonly IIdentityProvider _identityProvider;
}
