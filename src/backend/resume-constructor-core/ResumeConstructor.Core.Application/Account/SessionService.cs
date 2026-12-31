using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The use cases of a session. It reads the account of a session through the account port, changes the language
/// of an account through the same port after it checked the shape of the code with <see cref="AccountRules"/>,
/// and compares a security stamp with the stored one through the sign-in port. The account port throws for a
/// write that loses to another write of the same account and does not try again; the use case does not catch
/// that and does not try again either, so such a change fails as a whole and stores nothing. It writes no log
/// line, so no address reaches a log.
/// </summary>
internal sealed class SessionService : ISessionService
{
    /// <summary>Initializes a new instance of the <see cref="SessionService"/> class.</summary>
    /// <param name="accountStore">The port that reads an account and stores its language.</param>
    /// <param name="signInStore">The port that tells the security stamp of an account.</param>
    public SessionService(IAccountStore accountStore, IAccountSignInStore signInStore)
    {
        _accountStore = accountStore;
        _signInStore = signInStore;
    }

    /// <inheritdoc />
    public async Task<SessionAccountDto?> GetAsync(Guid accountId, CancellationToken cancellationToken)
    {
        AccountDto? account = await _accountStore.FindByIdAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        return account is null ? null : new SessionAccountDto(email: account.Email, language: account.Language);
    }

    /// <inheritdoc />
    public async Task<SetLanguageResultDto> SetLanguageAsync(
            Guid accountId,
            string language,
            CancellationToken cancellationToken)
    {
        if (AccountRules.CheckLanguage(language: language) is FieldErrorKind broken)
        {
            return new SetLanguageResultDto(
                    outcome: SetLanguageOutcome.Invalid,
                    errors: [new FieldErrorDto(field: AccountField.Language, kind: broken, limit: null)]);
        }

        bool isStored = await _accountStore.SetLanguageAsync(
                accountId: accountId,
                language: language,
                cancellationToken: cancellationToken);
        return new SetLanguageResultDto(
                outcome: isStored ? SetLanguageOutcome.Changed : SetLanguageOutcome.AccountMissing,
                errors: []);
    }

    /// <inheritdoc />
    public async Task<bool> IsStampCurrentAsync(
            Guid accountId,
            string securityStamp,
            CancellationToken cancellationToken)
    {
        string? stored = await _signInStore.GetSecurityStampAsync(
                accountId: accountId,
                cancellationToken: cancellationToken);
        return stored is not null
                && string.Equals(a: stored, b: securityStamp, comparisonType: StringComparison.Ordinal);
    }

    private readonly IAccountStore _accountStore;
    private readonly IAccountSignInStore _signInStore;
}
