using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// Finishes a sign-up with Google. It first checks that the product can keep who signs up: a subject that is
/// not empty and not longer than a stored link holds, and an address that keeps the rule of
/// <see cref="AccountRules"/>. It then checks the rules of the fields with <see cref="AccountRules"/>, then the
/// version names of the two documents against <see cref="DocumentOptions"/>, and only then makes the id and the
/// creation time of the account from the injected clock and asks the restart port of the data access layer,
/// with one call, to make the account with its two consents and its link to the Google account. That call also
/// deletes an account that holds the address without a verified address, so such an account never survives a
/// sign-up with Google. A refused sign-up never reaches the port, so no account is made before the visitor
/// accepts both documents. The use case sends no e-mail and tells no mail worker: Google vouches for the
/// address, so there is nothing to verify. It writes no log line, so the subject of a Google account reaches no
/// log.
/// </summary>
internal sealed class GoogleSignUpService : IGoogleSignUpService
{
    /// <summary>Initializes a new instance of the <see cref="GoogleSignUpService"/> class.</summary>
    /// <param name="restartStore">The port that makes an account that is linked to a Google account.</param>
    /// <param name="signInStore">The port that tells the security stamp of an account.</param>
    /// <param name="timeProvider">The clock that gives the current time.</param>
    /// <param name="documentOptions">The current version names of the two legal documents.</param>
    public GoogleSignUpService(
            IAccountRestartStore restartStore,
            IAccountSignInStore signInStore,
            TimeProvider timeProvider,
            IOptions<DocumentOptions> documentOptions)
    {
        _restartStore = restartStore;
        _signInStore = signInStore;
        _timeProvider = timeProvider;
        _documentOptions = documentOptions.Value;
    }

    /// <inheritdoc />
    public async Task<GoogleSignUpResultDto> SignUpAsync(
            GoogleSignUpCommandDto command,
            CancellationToken cancellationToken)
    {
        string email = command.Email.Trim();
        if (!CanBeKept(subject: command.Subject, email: email))
        {
            return Ended(outcome: GoogleSignUpOutcome.Expired, errors: []);
        }

        List<FieldErrorDto> errors = FindFieldErrors(command: command);
        if (errors.Count > 0)
        {
            return Ended(outcome: GoogleSignUpOutcome.Invalid, errors: errors);
        }

        if (!NamesTheCurrentVersions(command: command))
        {
            return Ended(outcome: GoogleSignUpOutcome.DocumentsChanged, errors: []);
        }

        return await CreateAsync(command: command, email: email, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// The greatest length of the subject of a Google account the product keeps, in characters. It is the
    /// greatest length the OpenID Connect rules allow for a subject, and the length a stored link holds.
    /// </summary>
    private const int MaxSubjectLength = 255;

    private readonly IAccountRestartStore _restartStore;
    private readonly IAccountSignInStore _signInStore;
    private readonly TimeProvider _timeProvider;
    private readonly DocumentOptions _documentOptions;

    private static GoogleSignUpResultDto Ended(GoogleSignUpOutcome outcome, IReadOnlyList<FieldErrorDto> errors)
    {
        return new GoogleSignUpResultDto(outcome: outcome, errors: errors, accountId: null, securityStamp: null);
    }

    private static bool CanBeKept(string subject, string email)
    {
        return !string.IsNullOrWhiteSpace(value: subject)
                && subject.Length <= MaxSubjectLength
                && AccountRules.CheckEmail(email: email) is null;
    }

    private static List<FieldErrorDto> FindFieldErrors(GoogleSignUpCommandDto command)
    {
        List<FieldErrorDto> errors = [];
        if (!command.AcceptsDocuments)
        {
            errors.Add(item: new FieldErrorDto(
                    field: AccountField.AcceptsDocuments,
                    kind: FieldErrorKind.Required,
                    limit: null));
        }

        if (AccountRules.CheckLanguage(language: command.Language) is FieldErrorKind languageKind)
        {
            errors.Add(item: new FieldErrorDto(field: AccountField.Language, kind: languageKind, limit: null));
        }

        return errors;
    }

    private static bool IsSame(string name, string current)
    {
        return string.Equals(a: name, b: current, comparisonType: StringComparison.Ordinal);
    }

    private bool NamesTheCurrentVersions(GoogleSignUpCommandDto command)
    {
        return IsSame(name: command.TermsVersion, current: _documentOptions.TermsVersion)
                && IsSame(name: command.PrivacyVersion, current: _documentOptions.PrivacyVersion);
    }

    private async Task<GoogleSignUpResultDto> CreateAsync(
            GoogleSignUpCommandDto command,
            string email,
            CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        var account = new NewLinkedAccountDto(
                id: Guid.CreateVersion7(timestamp: now),
                email: email,
                language: command.Language,
                consents:
                [
                    new AccountConsentDto(kind: DocumentKind.Terms, version: command.TermsVersion),
                    new AccountConsentDto(kind: DocumentKind.Privacy, version: command.PrivacyVersion),
                ],
                createdAt: now,
                loginProvider: AccountLoginProviders.Google,
                providerKey: command.Subject);
        LinkedAccountOutcome stored = await _restartStore.CreateLinkedAsync(
                account: account,
                cancellationToken: cancellationToken);
        string? stamp = stored == LinkedAccountOutcome.Created
                ? await _signInStore.GetSecurityStampAsync(accountId: account.Id, cancellationToken: cancellationToken)
                : null;
        return stamp is null
                ? Ended(outcome: GoogleSignUpOutcome.Expired, errors: [])
                : new GoogleSignUpResultDto(
                        outcome: GoogleSignUpOutcome.Created,
                        errors: [],
                        accountId: account.Id,
                        securityStamp: stamp);
    }
}
