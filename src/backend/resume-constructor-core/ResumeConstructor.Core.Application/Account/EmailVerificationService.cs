using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The use cases of the verification of an e-mail address. To verify an address it reads the account id of the
/// link, which is the form with hyphens that the product writes into a link, and asks the link port of the data
/// access layer to use the token. A text that is no id and an empty token are refused without asking the port,
/// with the answer of every other wrong link, so the answer never tells what was wrong. After a verification it
/// asks the login port for the ways into the account. An account that has no password and no link of Google,
/// which is what a second sign-up before the verification leaves, gets the reset-password e-mail through
/// <see cref="AccountMailRequest"/>, so the person who reads the mailbox sets the password. The answer of the
/// verification is the same either way.
/// <para>
/// To send the verification e-mail again it trims the address and checks it with the address rule of
/// <see cref="AccountRules"/>, then finds the account. Only an account whose address is not verified gets an
/// e-mail: the use case hands the request to <see cref="AccountMailRequest"/>, which queues the verification
/// e-mail at most once in the mail interval and tells the mail worker of a queued row, so the worker sends the
/// e-mail at once. An address without an account and a verified account get nothing, and every address shaped
/// like one ends alike, so the outcome tells nothing about the address.
/// </para>
/// <para>
/// The use cases sign nobody in and write no log line, so no id, no token and no address reach a log.
/// </para>
/// </summary>
internal sealed class EmailVerificationService : IEmailVerificationService
{
    /// <summary>Initializes a new instance of the <see cref="EmailVerificationService"/> class.</summary>
    /// <param name="accountStore">The port that finds accounts.</param>
    /// <param name="linkStore">The port that uses the token of a link.</param>
    /// <param name="loginStore">The port that tells the ways into an account.</param>
    /// <param name="mailRequest">What queues an e-mail for an account and tells the mail worker.</param>
    public EmailVerificationService(
            IAccountStore accountStore,
            IAccountLinkStore linkStore,
            IAccountLoginStore loginStore,
            AccountMailRequest mailRequest)
    {
        _accountStore = accountStore;
        _linkStore = linkStore;
        _loginStore = loginStore;
        _mailRequest = mailRequest;
    }

    /// <inheritdoc />
    public async Task<EmailVerificationResultDto> VerifyAsync(
            string accountId,
            string token,
            CancellationToken cancellationToken)
    {
        if (token.Length == 0 || !Guid.TryParseExact(input: accountId, format: IdFormat, result: out Guid id))
        {
            return Ended(outcome: EmailVerificationOutcome.LinkInvalid);
        }

        LinkOutcome outcome = await _linkStore.ConfirmEmailAsync(
                accountId: id,
                token: token,
                cancellationToken: cancellationToken);
        if (outcome != LinkOutcome.Done)
        {
            return Ended(outcome: EmailVerificationOutcome.LinkInvalid);
        }

        await SendTheResetLinkIfNoWayInAsync(accountId: id, cancellationToken: cancellationToken);
        return Ended(outcome: EmailVerificationOutcome.Done);
    }

    /// <inheritdoc />
    public async Task<EmailVerificationResultDto> ResendAsync(string email, CancellationToken cancellationToken)
    {
        string address = email.Trim();
        FieldErrorKind? broken = AccountRules.CheckEmail(email: address);
        if (broken is not null)
        {
            return new EmailVerificationResultDto(
                    outcome: EmailVerificationOutcome.Invalid,
                    errors: [new FieldErrorDto(field: AccountField.Email, kind: broken.Value, limit: null)]);
        }

        AccountDto? account = await _accountStore.FindByEmailAsync(
                email: address,
                cancellationToken: cancellationToken);
        if (account is { EmailVerified: false })
        {
            await _mailRequest.QueueAsync(
                    accountId: account.Id,
                    kind: MailKind.VerifyEmail,
                    cancellationToken: cancellationToken);
        }

        return Ended(outcome: EmailVerificationOutcome.Done);
    }

    private const string IdFormat = "D";

    private readonly IAccountStore _accountStore;
    private readonly IAccountLinkStore _linkStore;
    private readonly IAccountLoginStore _loginStore;
    private readonly AccountMailRequest _mailRequest;

    private static EmailVerificationResultDto Ended(EmailVerificationOutcome outcome)
    {
        return new EmailVerificationResultDto(outcome: outcome, errors: []);
    }

    /// <summary>
    /// Queues the reset-password e-mail for a verified account that has no password and no link of Google, at
    /// most once in the mail interval. An account that has a way in, and an id that has no account any more,
    /// get nothing.
    /// </summary>
    private async Task SendTheResetLinkIfNoWayInAsync(Guid accountId, CancellationToken cancellationToken)
    {
        SignInMethodsDto? methods = await _loginStore.GetSignInMethodsAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                cancellationToken: cancellationToken);
        if (methods is { HasPassword: false, HasLogin: false })
        {
            await _mailRequest.QueueAsync(
                    accountId: accountId,
                    kind: MailKind.ResetPassword,
                    cancellationToken: cancellationToken);
        }
    }
}
