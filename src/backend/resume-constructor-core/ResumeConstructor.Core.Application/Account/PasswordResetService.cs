using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The use cases of a password reset. To take the request for the reset e-mail it trims the address and checks
/// it with the address rule of <see cref="AccountRules"/>, then finds the account. Every account gets the
/// e-mail, whether its address is verified or not, because the link proves control of the mailbox: the use case
/// hands the request to <see cref="AccountMailRequest"/>, which queues the reset e-mail at most once in the mail
/// interval and tells the mail worker of a queued row. An address without an account gets nothing, and every
/// address shaped like one ends alike, so the outcome tells nothing about the address.
/// <para>
/// To set the new password it first checks the password with the password rule of <see cref="AccountRules"/>
/// and the lengths of <see cref="AccountOptions"/>, the rule of a sign-up. A password that breaks the rule is
/// refused without asking the link port, so the link is not spent. Then it reads the account id of the link,
/// which is the form with hyphens that the product writes into a link, and asks the link port of the data
/// access layer to use the token. A text that is no id and an empty token are refused without asking the port,
/// with the answer of every other wrong link, so the answer never tells what was wrong.
/// </para>
/// <para>
/// The use cases sign nobody in and write no log line, so no id, no token, no password and no address reach a
/// log.
/// </para>
/// </summary>
internal sealed class PasswordResetService : IPasswordResetService
{
    /// <summary>Initializes a new instance of the <see cref="PasswordResetService"/> class.</summary>
    /// <param name="accountStore">The port that finds accounts.</param>
    /// <param name="linkStore">The port that uses the token of a link.</param>
    /// <param name="accountOptions">The numbers of the account rules, with the lengths of a password.</param>
    /// <param name="mailRequest">What queues an e-mail for an account and tells the mail worker.</param>
    public PasswordResetService(
            IAccountStore accountStore,
            IAccountLinkStore linkStore,
            IOptions<AccountOptions> accountOptions,
            AccountMailRequest mailRequest)
    {
        _accountStore = accountStore;
        _linkStore = linkStore;
        _accountOptions = accountOptions.Value;
        _mailRequest = mailRequest;
    }

    /// <inheritdoc />
    public async Task<PasswordResetResultDto> RequestAsync(string email, CancellationToken cancellationToken)
    {
        string address = email.Trim();
        FieldErrorKind? broken = AccountRules.CheckEmail(email: address);
        if (broken is not null)
        {
            return new PasswordResetResultDto(
                    outcome: PasswordResetOutcome.Invalid,
                    errors: [new FieldErrorDto(field: AccountField.Email, kind: broken.Value, limit: null)]);
        }

        AccountDto? account = await _accountStore.FindByEmailAsync(
                email: address,
                cancellationToken: cancellationToken);
        if (account is not null)
        {
            await _mailRequest.QueueAsync(
                    accountId: account.Id,
                    kind: MailKind.ResetPassword,
                    cancellationToken: cancellationToken);
        }

        return Ended(outcome: PasswordResetOutcome.Done);
    }

    /// <inheritdoc />
    public async Task<PasswordResetResultDto> ResetAsync(
            string accountId,
            string token,
            string newPassword,
            CancellationToken cancellationToken)
    {
        FieldErrorKind? broken = AccountRules.CheckPassword(
                password: newPassword,
                minLength: _accountOptions.PasswordMinLength,
                maxLength: _accountOptions.PasswordMaxLength);
        if (broken is not null)
        {
            var error = new FieldErrorDto(
                    field: AccountField.NewPassword,
                    kind: broken.Value,
                    limit: PasswordLimitOf(kind: broken.Value));
            return new PasswordResetResultDto(outcome: PasswordResetOutcome.Invalid, errors: [error]);
        }

        if (token.Length == 0 || !Guid.TryParseExact(input: accountId, format: IdFormat, result: out Guid id))
        {
            return Ended(outcome: PasswordResetOutcome.LinkInvalid);
        }

        LinkOutcome outcome = await _linkStore.ResetPasswordAsync(
                accountId: id,
                token: token,
                newPassword: newPassword,
                cancellationToken: cancellationToken);
        return Ended(
                outcome: outcome == LinkOutcome.Done
                        ? PasswordResetOutcome.Done
                        : PasswordResetOutcome.LinkInvalid);
    }

    private const string IdFormat = "D";

    private readonly IAccountStore _accountStore;
    private readonly IAccountLinkStore _linkStore;
    private readonly AccountOptions _accountOptions;
    private readonly AccountMailRequest _mailRequest;

    private static PasswordResetResultDto Ended(PasswordResetOutcome outcome)
    {
        return new PasswordResetResultDto(outcome: outcome, errors: []);
    }

    private int? PasswordLimitOf(FieldErrorKind kind)
    {
        return kind switch
        {
            FieldErrorKind.TooShort => _accountOptions.PasswordMinLength,
            FieldErrorKind.TooLong => _accountOptions.PasswordMaxLength,
            _ => null,
        };
    }
}
