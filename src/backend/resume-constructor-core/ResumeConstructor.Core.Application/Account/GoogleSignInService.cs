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

    /// <summary>
    /// Finishes a sign-in and applies the linking rule, which reads from top to bottom. A code the provider
    /// does not redeem for a person: failed. An account that stores a link to the subject of the Google
    /// account: it is opened when its own address is verified, whatever Google says about the address, and the
    /// sign-in fails when it is not, since an account whose address is not verified is never opened. No link,
    /// and Google does not say that the address is verified: nothing is made. No link, and an account whose
    /// address is verified holds the address: it is neither opened nor linked, since an equal address opens
    /// nothing. Otherwise, with no account of the address or one that never verified it, a sign-up starts. The
    /// lockout after wrong passwords is neither asked nor changed: it belongs to the password. The link is
    /// looked up once more after the security stamp was read, and a sign-in whose link is gone by then fails,
    /// so a disconnect that commits meanwhile leaves no session behind.
    /// </summary>
    /// <param name="completion">The code of the provider and the values the caller kept since the start.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result says how the sign-in ended, with what belongs to that outcome.</returns>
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

        AccountDto? linked = await FindLinkedAsync(subject: identity.Subject, cancellationToken: cancellationToken);
        if (linked is not null)
        {
            return linked.EmailVerified
                    ? await OpenAsync(account: linked, subject: identity.Subject, cancellationToken: cancellationToken)
                    : Ended(outcome: GoogleCallbackOutcome.Failed);
        }

        if (!identity.EmailVerified)
        {
            return Ended(outcome: GoogleCallbackOutcome.EmailNotVerified);
        }

        AccountDto? holder = await _accountStore.FindByEmailAsync(
                email: identity.Email,
                cancellationToken: cancellationToken);
        return holder is { EmailVerified: true }
                ? Ended(outcome: GoogleCallbackOutcome.AccountExists)
                : new GoogleCallbackResultDto(
                        outcome: GoogleCallbackOutcome.SignUpPending,
                        accountId: null,
                        securityStamp: null,
                        subject: identity.Subject,
                        email: identity.Email);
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

    private async Task<AccountDto?> FindLinkedAsync(string subject, CancellationToken cancellationToken)
    {
        return await _loginStore.FindByLoginAsync(
                provider: AccountLoginProviders.Google,
                providerKey: subject,
                cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Opens the linked account with its security stamp. The link is looked up again after the stamp was read,
    /// because the first look-up and a disconnect can overlap. A disconnect that commits after this look-up
    /// renews the stamp, so it ends the session like every other one of the account.
    /// </summary>
    private async Task<GoogleCallbackResultDto> OpenAsync(
            AccountDto account,
            string subject,
            CancellationToken cancellationToken)
    {
        string? stamp = await _signInStore.GetSecurityStampAsync(
                accountId: account.Id,
                cancellationToken: cancellationToken);
        AccountDto? stillLinked = await FindLinkedAsync(subject: subject, cancellationToken: cancellationToken);
        return stamp is null || stillLinked?.Id != account.Id
                ? Ended(outcome: GoogleCallbackOutcome.Failed)
                : new GoogleCallbackResultDto(
                        outcome: GoogleCallbackOutcome.SignedIn,
                        accountId: account.Id,
                        securityStamp: stamp,
                        subject: null,
                        email: null);
    }
}
