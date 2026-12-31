using System.Threading;
using System.Threading.Tasks;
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
/// The use cases sign nobody in and write no log line, so no id, no token, no password and no address reach a
/// log.
/// </para>
/// </summary>
internal sealed class PasswordResetService : IPasswordResetService
{
    /// <summary>Initializes a new instance of the <see cref="PasswordResetService"/> class.</summary>
    /// <param name="accountStore">The port that finds accounts.</param>
    /// <param name="mailRequest">What queues an e-mail for an account and tells the mail worker.</param>
    public PasswordResetService(IAccountStore accountStore, AccountMailRequest mailRequest)
    {
        _accountStore = accountStore;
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

    private readonly IAccountStore _accountStore;
    private readonly AccountMailRequest _mailRequest;

    private static PasswordResetResultDto Ended(PasswordResetOutcome outcome)
    {
        return new PasswordResetResultDto(outcome: outcome, errors: []);
    }
}
