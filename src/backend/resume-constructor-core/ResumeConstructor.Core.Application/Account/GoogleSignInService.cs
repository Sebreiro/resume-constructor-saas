using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.Integration.Abstractions.Identity;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The use cases of a sign-in with Google. It reaches the identity provider through the identity port and the
/// stored accounts through the ports of the data access layer, and names no provider, no protocol library and
/// no type of the HTTP layer. It holds the linking rule: a sign-in with Google opens an account only when that
/// account stores a link to this Google account, and the Google account is known by its subject, never by its
/// e-mail address. It writes no log line, so no value of a sign-in reaches a log.
/// </summary>
internal sealed class GoogleSignInService : IGoogleSignInService
{
    /// <summary>Initializes a new instance of the <see cref="GoogleSignInService"/> class.</summary>
    /// <param name="identityProvider">The port that reaches the identity provider.</param>
    /// <param name="loginStore">The port that finds an account by its link to a Google account.</param>
    /// <param name="signInStore">The port that tells the security stamp of an account.</param>
    /// <param name="accountStore">The port that finds an account by its address.</param>
    public GoogleSignInService(
            IIdentityProvider identityProvider,
            IAccountLoginStore loginStore,
            IAccountSignInStore signInStore,
            IAccountStore accountStore)
    {
        _identityProvider = identityProvider;
        _loginStore = loginStore;
        _signInStore = signInStore;
        _accountStore = accountStore;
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

    /// <inheritdoc />
    public async Task<GoogleCallbackResultDto> CompleteAsync(
            GoogleCompletionDto completion,
            CancellationToken cancellationToken)
    {
        IdentityOutcomeDto redeemed = await _identityProvider.RedeemAsync(
                redemption: new IdentityRedemptionDto(
                        code: completion.Code,
                        redirectAddress: completion.RedirectAddress,
                        nonce: completion.Nonce,
                        codeVerifier: completion.CodeVerifier),
                cancellationToken: cancellationToken);
        if (redeemed is not { Succeeded: true, Identity: ExternalIdentityDto identity })
        {
            return Ended(outcome: GoogleCallbackOutcome.Failed);
        }

        AccountDto? linked = await _loginStore.FindByLoginAsync(
                provider: AccountLoginProviders.Google,
                providerKey: identity.Subject,
                cancellationToken: cancellationToken);
        if (linked is not null)
        {
            return await OpenAsync(account: linked, cancellationToken: cancellationToken);
        }

        if (!identity.EmailVerified)
        {
            return Ended(outcome: GoogleCallbackOutcome.Failed);
        }

        AccountDto? holder = await _accountStore.FindByEmailAsync(
                email: identity.Email,
                cancellationToken: cancellationToken);
        return holder is null
                ? new GoogleCallbackResultDto(
                        outcome: GoogleCallbackOutcome.SignUpPending,
                        accountId: null,
                        securityStamp: null,
                        subject: identity.Subject,
                        email: identity.Email)
                : Ended(outcome: GoogleCallbackOutcome.Failed);
    }

    private readonly IIdentityProvider _identityProvider;
    private readonly IAccountLoginStore _loginStore;
    private readonly IAccountSignInStore _signInStore;
    private readonly IAccountStore _accountStore;

    private static GoogleCallbackResultDto Ended(GoogleCallbackOutcome outcome)
    {
        return new GoogleCallbackResultDto(
                outcome: outcome,
                accountId: null,
                securityStamp: null,
                subject: null,
                email: null);
    }

    private async Task<GoogleCallbackResultDto> OpenAsync(AccountDto account, CancellationToken cancellationToken)
    {
        string? stamp = await _signInStore.GetSecurityStampAsync(
                accountId: account.Id,
                cancellationToken: cancellationToken);
        return stamp is null
                ? Ended(outcome: GoogleCallbackOutcome.Failed)
                : new GoogleCallbackResultDto(
                        outcome: GoogleCallbackOutcome.SignedIn,
                        accountId: account.Id,
                        securityStamp: stamp,
                        subject: null,
                        email: null);
    }
}
