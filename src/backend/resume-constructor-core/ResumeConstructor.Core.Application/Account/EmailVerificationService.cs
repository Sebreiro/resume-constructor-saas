using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.Application.Mail;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The use cases of the verification of an e-mail address. To verify an address it reads the account id of the
/// link, which is the form with hyphens that the product writes into a link, and asks the link port of the data
/// access layer to use the token. A text that is no id and an empty token are refused without asking the port,
/// with the answer of every other wrong link, so the answer never tells what was wrong.
/// <para>
/// To send the verification e-mail again it trims the address and checks it with the address rule of
/// <see cref="AccountRules"/>, then finds the account. Only an account whose address is not verified gets an
/// e-mail: the use case asks the account port to queue the verification e-mail, at most once in the mail
/// interval of <see cref="AccountOptions"/>, and when the port stored a queue row it notifies
/// <see cref="OutboxSignal"/>, so the mail worker sends the e-mail at once. An address without an account and a
/// verified account get nothing, and every address shaped like one ends alike, so the outcome tells nothing
/// about the address.
/// </para>
/// <para>
/// The use cases sign nobody in and write no log line, so no id, no token and no address reach a log.
/// </para>
/// </summary>
internal sealed class EmailVerificationService : IEmailVerificationService
{
    /// <summary>Initializes a new instance of the <see cref="EmailVerificationService"/> class.</summary>
    /// <param name="accountStore">The port that finds accounts and queues their e-mails.</param>
    /// <param name="linkStore">The port that uses the token of a link.</param>
    /// <param name="accountOptions">The numbers of the account rules, with the mail interval.</param>
    /// <param name="outboxSignal">The signal that tells the mail worker of a queued e-mail.</param>
    public EmailVerificationService(
            IAccountStore accountStore,
            IAccountLinkStore linkStore,
            IOptions<AccountOptions> accountOptions,
            OutboxSignal outboxSignal)
    {
        _accountStore = accountStore;
        _linkStore = linkStore;
        _accountOptions = accountOptions.Value;
        _outboxSignal = outboxSignal;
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
        return Ended(
                outcome: outcome == LinkOutcome.Done
                        ? EmailVerificationOutcome.Done
                        : EmailVerificationOutcome.LinkInvalid);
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
            bool isQueued = await _accountStore.QueueMailAsync(
                    accountId: account.Id,
                    kind: MailKind.VerifyEmail,
                    minimumInterval: _accountOptions.MailInterval,
                    cancellationToken: cancellationToken);
            if (isQueued)
            {
                _outboxSignal.Notify();
            }
        }

        return Ended(outcome: EmailVerificationOutcome.Done);
    }

    private const string IdFormat = "D";

    private readonly IAccountStore _accountStore;
    private readonly IAccountLinkStore _linkStore;
    private readonly AccountOptions _accountOptions;
    private readonly OutboxSignal _outboxSignal;

    private static EmailVerificationResultDto Ended(EmailVerificationOutcome outcome)
    {
        return new EmailVerificationResultDto(outcome: outcome, errors: []);
    }
}
