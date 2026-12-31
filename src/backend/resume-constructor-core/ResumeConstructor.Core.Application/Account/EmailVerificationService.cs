using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The use cases of the verification of an e-mail address. To verify an address it reads the account id of the
/// link, which is the form with hyphens that the product writes into a link, and asks the link port of the data
/// access layer to use the token. A text that is no id and an empty token are refused without asking the port,
/// with the answer of every other wrong link, so the answer never tells what was wrong. The use case signs
/// nobody in and writes no log line, so no id, no token and no address reach a log.
/// </summary>
internal sealed class EmailVerificationService : IEmailVerificationService
{
    /// <summary>Initializes a new instance of the <see cref="EmailVerificationService"/> class.</summary>
    /// <param name="linkStore">The port that uses the token of a link.</param>
    public EmailVerificationService(IAccountLinkStore linkStore)
    {
        _linkStore = linkStore;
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

    private const string IdFormat = "D";

    private readonly IAccountLinkStore _linkStore;

    private static EmailVerificationResultDto Ended(EmailVerificationOutcome outcome)
    {
        return new EmailVerificationResultDto(outcome: outcome, errors: []);
    }
}
