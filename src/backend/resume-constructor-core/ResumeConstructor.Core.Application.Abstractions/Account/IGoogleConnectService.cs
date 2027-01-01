using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// The use cases of a connect: a signed-in user links a Google account to the account of the session, as a
/// second way to sign in. The caller reads the id of the account from the session and passes it in; the port
/// never takes an account from anywhere else. The Google account is known by its subject alone: no e-mail
/// address is compared, so the address of the Google account may be any address. One account has at most one
/// Google link, and one Google account is linked to at most one account. The port makes no session, ends none,
/// sends no e-mail and writes no log line.
/// </summary>
public interface IGoogleConnectService
{
    /// <summary>
    /// Tells whether an account may start a connect, before the browser is sent to the identity provider. An
    /// account that has no Google link ends as <see cref="GoogleConnectOutcome.Allowed"/>, one that has a link
    /// as <see cref="GoogleConnectOutcome.AlreadyConnected"/>, and an id without an account as
    /// <see cref="GoogleConnectOutcome.AccountMissing"/>. The check stores nothing and calls no provider.
    /// </summary>
    /// <param name="accountId">The id of the account of the session.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result says whether the account may start a connect.</returns>
    Task<GoogleConnectOutcome> CheckAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>
    /// Finishes a connect when the browser came back from the identity provider: it redeems the code for the
    /// identity of a person and links the Google account to the account, by its subject. A code the provider
    /// does not redeem for a person ends as <see cref="GoogleConnectOutcome.Failed"/>. A link that is stored
    /// ends as <see cref="GoogleConnectOutcome.Connected"/> with the new security stamp of the account. A
    /// Google account that another account is linked to ends as <see cref="GoogleConnectOutcome.GoogleInUse"/>.
    /// An account that got a Google link since the start ends as connected, without a stamp and without a
    /// change, when its link is to this same Google account, and as failed otherwise. An id without an account
    /// ends as <see cref="GoogleConnectOutcome.AccountMissing"/>. A session whose security stamp is outdated at
    /// the moment the link would be stored, as after a password reset since the start, links nothing and ends
    /// as <see cref="GoogleConnectOutcome.SessionOutdated"/>. Neither the address of the Google account nor
    /// what Google says about it changes an outcome.
    /// </summary>
    /// <param name="accountId">The id of the account of the session, which gets the link.</param>
    /// <param name="securityStamp">The security stamp the session of the caller was made with.</param>
    /// <param name="completion">The code of the provider and the values the caller kept since the start.</param>
    /// <param name="cancellationToken">A token that cancels the call before the link is stored.</param>
    /// <returns>A task whose result says how the connect ended, with what belongs to that outcome.</returns>
    Task<GoogleConnectResultDto> ConnectAsync(
            Guid accountId,
            string securityStamp,
            GoogleCompletionDto completion,
            CancellationToken cancellationToken);
}
