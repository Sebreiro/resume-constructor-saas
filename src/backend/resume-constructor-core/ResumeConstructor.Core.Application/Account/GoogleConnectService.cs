using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.Integration.Abstractions.Identity;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The use cases of a connect, which hold its rules. A signed-in user links a Google account to the account of
/// the session; the caller passes the id of that account, and the link goes to that account and to no other.
/// The use case reaches the identity provider through the identity port and the stored links through the login
/// port of the data access layer. The Google account is known by its subject and by nothing else: of the
/// identity the provider vouches for, only the subject is read. The address of the Google account is never
/// read, so neither an equal nor a different address, nor what Google says about the address, changes an
/// outcome; the user proves the account by the session and the Google account by the sign-in at Google. The
/// login port refuses a second link of an account and a Google account that another account holds, on the
/// stored rows at the moment of the change, and its outcome is the outcome of the connect. The use case signs
/// nobody in, sends no e-mail and writes no log line, so no subject and no value of a connect reach a log.
/// </summary>
internal sealed class GoogleConnectService : IGoogleConnectService
{
    /// <summary>Initializes a new instance of the <see cref="GoogleConnectService"/> class.</summary>
    /// <param name="identityProvider">The port that reaches the identity provider.</param>
    /// <param name="loginStore">The port that reads and stores the link of an account to a Google account.</param>
    public GoogleConnectService(IIdentityProvider identityProvider, IAccountLoginStore loginStore)
    {
        _identityProvider = identityProvider;
        _loginStore = loginStore;
    }

    /// <inheritdoc />
    public async Task<GoogleConnectOutcome> CheckAsync(Guid accountId, CancellationToken cancellationToken)
    {
        SignInMethodsDto? methods = await _loginStore.GetSignInMethodsAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                cancellationToken: cancellationToken);
        if (methods is null)
        {
            return GoogleConnectOutcome.AccountMissing;
        }

        return methods.HasLogin ? GoogleConnectOutcome.AlreadyConnected : GoogleConnectOutcome.Allowed;
    }

    /// <summary>
    /// Finishes a connect, in this order. The code is redeemed: a code the provider does not redeem for a
    /// person, and a subject the store cannot hold, end as failed, and nothing is stored. Then the login port
    /// is asked to link the account to the subject, and its outcome is mapped: a stored link is connected with
    /// the new stamp, a subject that another account holds is in use, and an account that has a link already is
    /// connected without a change when that link is to this subject and failed otherwise. The port compares the
    /// security stamp of the session right before it stores the link, so a password reset during the trip or
    /// during the redemption ends the connect as an outdated session.
    /// </summary>
    /// <param name="accountId">The id of the account of the session, which gets the link.</param>
    /// <param name="securityStamp">The security stamp the session of the caller was made with.</param>
    /// <param name="completion">The code of the provider and the values the caller kept since the start.</param>
    /// <param name="cancellationToken">A token that cancels the call before the link is stored.</param>
    /// <returns>A task whose result says how the connect ended, with what belongs to that outcome.</returns>
    public async Task<GoogleConnectResultDto> ConnectAsync(
            Guid accountId,
            string securityStamp,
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
        if (redeemed is not { Succeeded: true, Identity.Subject: { Length: > 0 and <= MaxSubjectLength } subject })
        {
            return Ended(outcome: GoogleConnectOutcome.Failed);
        }

        LoginChangeResultDto change = await _loginStore.AddLoginAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                providerKey: subject,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken);
        if (change is { Outcome: LoginChangeOutcome.Done, SecurityStamp: string stamp })
        {
            return new GoogleConnectResultDto(outcome: GoogleConnectOutcome.Connected, securityStamp: stamp);
        }

        return change.Outcome switch
        {
            LoginChangeOutcome.KeyInUse => Ended(outcome: GoogleConnectOutcome.GoogleInUse),
            LoginChangeOutcome.AccountMissing => Ended(outcome: GoogleConnectOutcome.AccountMissing),
            LoginChangeOutcome.SessionOutdated => Ended(outcome: GoogleConnectOutcome.SessionOutdated),
            LoginChangeOutcome.AlreadyLinked => await EndedWithALinkAsync(
                    accountId: accountId,
                    subject: subject,
                    cancellationToken: cancellationToken),
            _ => Ended(outcome: GoogleConnectOutcome.Failed),
        };
    }

    /// <summary>The greatest length of a subject the store of links can hold.</summary>
    private const int MaxSubjectLength = 255;

    private readonly IIdentityProvider _identityProvider;
    private readonly IAccountLoginStore _loginStore;

    private static GoogleConnectResultDto Ended(GoogleConnectOutcome outcome)
    {
        return new GoogleConnectResultDto(outcome: outcome, securityStamp: null);
    }

    /// <summary>
    /// Tells how a connect ends for an account that already has a Google link: connected, without a change,
    /// when the account that holds the link to this subject is this account, and failed otherwise, because the
    /// account is linked to another Google account.
    /// </summary>
    private async Task<GoogleConnectResultDto> EndedWithALinkAsync(
            Guid accountId,
            string subject,
            CancellationToken cancellationToken)
    {
        AccountDto? holder = await _loginStore.FindByLoginAsync(
                provider: AccountLoginProviders.Google,
                providerKey: subject,
                cancellationToken: cancellationToken);
        return Ended(outcome: holder is not null && holder.Id == accountId
                ? GoogleConnectOutcome.Connected
                : GoogleConnectOutcome.Failed);
    }
}
