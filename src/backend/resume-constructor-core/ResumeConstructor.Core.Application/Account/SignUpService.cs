using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.Application.Mail;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// Signs a visitor up. It checks the rules of the fields with <see cref="AccountRules"/> and the lengths of
/// <see cref="AccountOptions"/>, then the version names of the two documents against <see cref="DocumentOptions"/>,
/// and only then makes the id and the creation time of the account from the injected clock and asks the account
/// port of the data access layer to store the account with the two documents the visitor accepted, the terms of
/// service and the privacy policy. A refused sign-up never reaches the port. The password goes to the port and
/// nowhere else: no result, no exception message and no log line holds it.
/// <para>
/// When the port answers that the address already has an account, the use case ends like a sign-up for a new
/// address, and what it does depends on the account it finds. An account whose address is verified is not
/// changed: its owner gets "you already have an account", at most once in the mail interval of
/// <see cref="AccountOptions"/>. An account whose address is not verified belongs to nobody yet, so the use case
/// asks the restart port to start its sign-up again with the documents, the language and the time of this
/// request: the stored password is removed and the password of this request is not stored, every earlier
/// verification link stops working, and the verification e-mail is queued again, at most once in the mail
/// interval. So no password of an account that two sign-ups touched survives, and whoever reads the mailbox sets
/// the password later. When the restart port answers that the account was verified in the meantime, the account
/// is treated as a verified one. The address is never looked up before the account port is asked to make the
/// account: that port hashes the password before it looks for the address, so a known address costs the hash a
/// new one costs, and the time of the answer does not tell the two apart.
/// </para>
/// <para>
/// After a port stored a queue row, for the new account or for the owner of a known address, the use case
/// notifies <see cref="OutboxSignal"/>, so the mail worker sends the e-mail at once and not at its next poll. It
/// notifies after every restart too, because the restart port does not tell whether the mail interval held the
/// e-mail back; the worker then finds nothing to send. A sign-up that stored nothing notifies nobody.
/// </para>
/// </summary>
internal sealed class SignUpService : ISignUpService
{
    /// <summary>Initializes a new instance of the <see cref="SignUpService"/> class.</summary>
    /// <param name="accountStore">The port that stores accounts.</param>
    /// <param name="restartStore">The port that starts the sign-up of an unverified account again.</param>
    /// <param name="timeProvider">The clock that gives the current time.</param>
    /// <param name="accountOptions">The numbers of the account rules.</param>
    /// <param name="documentOptions">The current version names of the two legal documents.</param>
    /// <param name="outboxSignal">The signal that tells the mail worker of a queued e-mail.</param>
    public SignUpService(
            IAccountStore accountStore,
            IAccountRestartStore restartStore,
            TimeProvider timeProvider,
            IOptions<AccountOptions> accountOptions,
            IOptions<DocumentOptions> documentOptions,
            OutboxSignal outboxSignal)
    {
        _accountStore = accountStore;
        _restartStore = restartStore;
        _timeProvider = timeProvider;
        _accountOptions = accountOptions.Value;
        _documentOptions = documentOptions.Value;
        _outboxSignal = outboxSignal;
    }

    /// <inheritdoc />
    public async Task<SignUpResultDto> SignUpAsync(SignUpCommandDto command, CancellationToken cancellationToken)
    {
        string email = command.Email.Trim();
        List<FieldErrorDto> errors = FindFieldErrors(command: command, email: email);
        if (errors.Count > 0)
        {
            return new SignUpResultDto(outcome: SignUpOutcome.Invalid, errors: errors);
        }

        if (!NamesTheCurrentVersions(command: command))
        {
            return new SignUpResultDto(outcome: SignUpOutcome.DocumentsChanged, errors: []);
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        var account = new NewAccountDto(
                id: Guid.CreateVersion7(timestamp: now),
                email: email,
                password: command.Password,
                language: command.Language,
                createdAt: now,
                consents:
                [
                    new AccountConsentDto(kind: DocumentKind.Terms, version: command.TermsVersion),
                    new AccountConsentDto(kind: DocumentKind.Privacy, version: command.PrivacyVersion),
                ]);

        bool isNew = await _accountStore.CreateAsync(account: account, cancellationToken: cancellationToken);
        bool isQueued = isNew || await TellTheOwnerAsync(account: account, cancellationToken: cancellationToken);
        if (isQueued)
        {
            _outboxSignal.Notify();
        }

        return new SignUpResultDto(outcome: SignUpOutcome.Accepted, errors: []);
    }

    private readonly IAccountStore _accountStore;
    private readonly IAccountRestartStore _restartStore;
    private readonly TimeProvider _timeProvider;
    private readonly AccountOptions _accountOptions;
    private readonly DocumentOptions _documentOptions;
    private readonly OutboxSignal _outboxSignal;

    private static void AddIfBroken(List<FieldErrorDto> errors, AccountField field, FieldErrorKind? kind, int? limit)
    {
        if (kind is not null)
        {
            errors.Add(item: new FieldErrorDto(field: field, kind: kind.Value, limit: limit));
        }
    }

    private static bool IsSame(string name, string current)
    {
        return string.Equals(a: name, b: current, comparisonType: StringComparison.Ordinal);
    }

    private List<FieldErrorDto> FindFieldErrors(SignUpCommandDto command, string email)
    {
        List<FieldErrorDto> errors = [];
        AddIfBroken(
                errors: errors,
                field: AccountField.Email,
                kind: AccountRules.CheckEmail(email: email),
                limit: null);
        FieldErrorKind? passwordKind = AccountRules.CheckPassword(
                password: command.Password,
                minLength: _accountOptions.PasswordMinLength,
                maxLength: _accountOptions.PasswordMaxLength);
        AddIfBroken(
                errors: errors,
                field: AccountField.Password,
                kind: passwordKind,
                limit: PasswordLimitOf(kind: passwordKind));
        AddIfBroken(
                errors: errors,
                field: AccountField.AcceptsDocuments,
                kind: command.AcceptsDocuments ? null : FieldErrorKind.Required,
                limit: null);
        AddIfBroken(
                errors: errors,
                field: AccountField.Language,
                kind: AccountRules.CheckLanguage(language: command.Language),
                limit: null);
        return errors;
    }

    private int? PasswordLimitOf(FieldErrorKind? kind)
    {
        return kind switch
        {
            FieldErrorKind.TooShort => _accountOptions.PasswordMinLength,
            FieldErrorKind.TooLong => _accountOptions.PasswordMaxLength,
            _ => null,
        };
    }

    /// <summary>
    /// Handles a sign-up for an address that already has an account: it starts the sign-up of an unverified
    /// account again, and queues "you already have an account" for a verified one, also for one that was
    /// verified while this request ran. It answers whether the mail worker has to be told.
    /// </summary>
    private async Task<bool> TellTheOwnerAsync(NewAccountDto account, CancellationToken cancellationToken)
    {
        AccountDto? known = await _accountStore.FindByEmailAsync(
                email: account.Email,
                cancellationToken: cancellationToken);
        if (known is null)
        {
            return false;
        }

        if (!known.EmailVerified
                && await RestartAsync(accountId: known.Id, account: account, cancellationToken: cancellationToken))
        {
            return true;
        }

        return await _accountStore.QueueMailAsync(
                accountId: known.Id,
                kind: MailKind.AccountExists,
                minimumInterval: _accountOptions.MailInterval,
                cancellationToken: cancellationToken);
    }

    private async Task<bool> RestartAsync(Guid accountId, NewAccountDto account, CancellationToken cancellationToken)
    {
        var restart = new RestartSignUpDto(
                accountId: accountId,
                language: account.Language,
                consents: account.Consents,
                createdAt: account.CreatedAt,
                mailInterval: _accountOptions.MailInterval);
        return await _restartStore.RestartSignUpAsync(restart: restart, cancellationToken: cancellationToken);
    }

    private bool NamesTheCurrentVersions(SignUpCommandDto command)
    {
        return IsSame(name: command.TermsVersion, current: _documentOptions.TermsVersion)
                && IsSame(name: command.PrivacyVersion, current: _documentOptions.PrivacyVersion);
    }
}
