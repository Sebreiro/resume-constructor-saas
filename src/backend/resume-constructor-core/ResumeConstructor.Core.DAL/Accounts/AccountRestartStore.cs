using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The restart port on Identity's user manager and the EF Core context of the request, which is the context the
/// user manager's store writes through. Each of the two changes is one try inside one transaction: the account
/// is read, judged on what was read and written through the user manager, which stores a change only on the
/// version of the account row that was read. A try that does not end with what it was asked for commits
/// nothing and leaves nothing in the context of the request. A try that another request beat is made again, so
/// the answer is always judged on the stored state. The class hashes nothing. It writes one log line for a try that
/// was not stored, with the number of the try and the kind of the error, so no address, no subject and no password
/// can reach a log through it.
/// </summary>
internal sealed class AccountRestartStore : IAccountRestartStore
{
    /// <summary>Initializes a new instance of the <see cref="AccountRestartStore"/> class.</summary>
    /// <param name="context">The EF Core context of the request, shared with the user manager's store.</param>
    /// <param name="userManager">Identity's user manager for an account.</param>
    /// <param name="logger">Takes the line of a try that was not stored.</param>
    public AccountRestartStore(
            ResumeDbContext context,
            UserManager<Account> userManager,
            ILogger<AccountRestartStore> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    /// <inheritdoc />
    /// <remarks>
    /// The user manager's removal of a password sets no hash and renews the security stamp in one write, also
    /// for an account that has no hash, and the language is stored with that write. The consents, the queue row
    /// and the mail stamp follow in the same transaction. The queue row is due at the time of the restart, and
    /// its id is a version 7 Guid of that time.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Identity did not store the restart, or five tries in a row were beaten by other requests. The message
    /// holds the error codes of Identity and nothing of the account.
    /// </exception>
    public async Task<bool> RestartSignUpAsync(RestartSignUpDto restart, CancellationToken cancellationToken)
    {
        return await StoreAsync(
                attempt: () => TryRestartAsync(restart: restart, cancellationToken: cancellationToken),
                stored: true,
                action: RestartAction,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The address is looked up as it is given, in any letter case. An unverified account that holds it is
    /// deleted through the user manager, and the foreign keys of the database remove every row stored for it.
    /// The user manager refuses a subject that another account holds before it stores the link. A row the
    /// database refuses because of what another request stored in between is a beaten try.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Identity refused the account or the link for a reason the port does not name, or five tries in a row
    /// were beaten by other requests. The message holds the error codes of Identity and nothing of the account
    /// or the subject.
    /// </exception>
    public async Task<LinkedAccountOutcome> CreateLinkedAsync(
            NewLinkedAccountDto account,
            CancellationToken cancellationToken)
    {
        return await StoreAsync(
                attempt: () => TryCreateLinkedAsync(account: account, cancellationToken: cancellationToken),
                stored: LinkedAccountOutcome.Created,
                action: CreateAction,
                cancellationToken: cancellationToken);
    }

    /// <summary>
    /// How often a change is tried when another request changed the same account in between.
    /// </summary>
    private const int StoreAttempts = 5;

    private const string RestartAction = "start the sign-up of the account again";
    private const string ReplaceAction = "delete the unverified account of the address";
    private const string CreateAction = "make the linked account";
    private const string LinkAction = "store the link of the new account";

    private readonly ResumeDbContext _context;
    private readonly UserManager<Account> _userManager;
    private readonly ILogger<AccountRestartStore> _logger;

    private static bool IsConcurrencyFailure(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.ConcurrencyFailure);
    }

    private static bool IsDuplicateAddress(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName);
    }

    private static bool IsSubjectInUse(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.LoginAlreadyAssociated);
    }

    private static InvalidOperationException Refused(
            string action,
            IdentityResult result,
            DbUpdateException? cause = null)
    {
        string codes = string.Join(separator: ", ", values: result.Errors.Select(selector: error => error.Code));
        return new InvalidOperationException(message: $"Identity did not {action}: {codes}.", innerException: cause);
    }

    /// <summary>
    /// Reads whether a write of the user manager was stored: true when it was, false when another request
    /// changed the account in between, so the try is made again. Any other refusal of Identity is an error.
    /// </summary>
    private static bool WasStored(IdentityResult result, string action)
    {
        if (result.Succeeded)
        {
            return true;
        }

        if (result.Errors.All(predicate: IsConcurrencyFailure))
        {
            return false;
        }

        throw Refused(action: action, result: result);
    }

    /// <summary>
    /// Makes a change at most <see cref="StoreAttempts"/> times, each try in a transaction of its own. A try
    /// answers nothing when another request beat it: the user manager found the account row changed, or the
    /// database refused a row because of what another request stored in between. The transaction is committed
    /// only when the try answers the given value; every other try is rolled back when its transaction is
    /// disposed, and leaves nothing in the context of the request. Each try that was beaten writes one log line with
    /// its cause. The error of a last try that the database refused is thrown on; when another request beat the last
    /// try, the exception holds the last error of the database, if there was one.
    /// </summary>
    private async Task<TAnswer> StoreAsync<TAnswer>(
            Func<Task<TAnswer?>> attempt,
            TAnswer stored,
            string action,
            CancellationToken cancellationToken)
            where TAnswer : struct
    {
        cancellationToken.ThrowIfCancellationRequested();
        DbUpdateException? refusal = null;
        for (int tries = 1; tries <= StoreAttempts; tries++)
        {
            await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(
                    cancellationToken: cancellationToken);
            TAnswer? answer = null;
            string cause = nameof(IdentityErrorDescriber.ConcurrencyFailure);
            bool committed = false;
            try
            {
                answer = await attempt();
                if (answer is not null && EqualityComparer<TAnswer>.Default.Equals(x: answer.Value, y: stored))
                {
                    await transaction.CommitAsync(cancellationToken: cancellationToken);
                    committed = true;
                }
            }
            catch (DbUpdateException error) when (tries < StoreAttempts)
            {
                answer = null;
                refusal = error;
                cause = DatabaseProvider.CauseOf(error: error);
            }
            finally
            {
                if (!committed)
                {
                    _context.ChangeTracker.Clear();
                }
            }

            if (answer is not null)
            {
                return answer.Value;
            }

            DalLog.AccountWriteBeaten(logger: _logger, attempt: tries, cause: cause);
        }

        var beaten = IdentityResult.Failed(errors: _userManager.ErrorDescriber.ConcurrencyFailure());
        throw Refused(action: action, result: beaten, cause: refusal);
    }

    /// <summary>
    /// One try to start a sign-up again: false for an id that has no account and for a verified address, as
    /// the account was read; otherwise the account loses its hash and gets a new security stamp and the new
    /// language in one write of the user manager, and the consents and the e-mail follow.
    /// </summary>
    private async Task<bool?> TryRestartAsync(RestartSignUpDto restart, CancellationToken cancellationToken)
    {
        Account? account = await _userManager.FindByIdAsync(userId: restart.AccountId.ToString());
        if (account is null || account.EmailConfirmed)
        {
            return false;
        }

        _context.Entry(entity: account).Property(propertyExpression: stored => stored.Language).CurrentValue =
                restart.Language;
        IdentityResult result = await _userManager.RemovePasswordAsync(user: account);
        if (!WasStored(result: result, action: RestartAction))
        {
            return null;
        }

        await ReplaceConsentsAsync(restart: restart, cancellationToken: cancellationToken);
        if (await TakeMailStampAsync(restart: restart, cancellationToken: cancellationToken))
        {
            _context.Add(
                    entity: new OutboxMessage(
                            id: Guid.CreateVersion7(timestamp: restart.CreatedAt),
                            accountId: restart.AccountId,
                            kind: MailKind.VerifyEmail,
                            language: restart.Language,
                            createdAt: restart.CreatedAt,
                            dueAt: restart.CreatedAt));
        }

        await _context.SaveChangesAsync(cancellationToken: cancellationToken);
        return true;
    }

    [SuppressMessage(
            category: "ApiDesign",
            checkId: "RS0030:Do not use banned APIs",
            Justification = "It writes only account_consent, which holds no data of a library (record 0008).")]
    private async Task ReplaceConsentsAsync(RestartSignUpDto restart, CancellationToken cancellationToken)
    {
        Guid accountId = restart.AccountId;
        _ = await _context.Set<AccountConsent>()
                .Where(predicate: consent => consent.AccountId == accountId)
                .ExecuteDeleteAsync(cancellationToken: cancellationToken);
        AddConsents(accountId: accountId, consents: restart.Consents, acceptedAt: restart.CreatedAt);
    }

    /// <summary>
    /// Decides inside the transaction of the restart whether the verification e-mail is queued, by the rule of
    /// <see cref="AccountMailQueue"/>: the mail stamp of the account and the kind moves to the time of the
    /// restart when it is at least the interval old, or is added when the account has none; a younger stamp
    /// holds the e-mail back. An interval of zero or less always queues.
    /// </summary>
    [SuppressMessage(
            category: "ApiDesign",
            checkId: "RS0030:Do not use banned APIs",
            Justification = "It writes only account_mail_stamp, which holds no data of a library (record 0008).")]
    private async Task<bool> TakeMailStampAsync(RestartSignUpDto restart, CancellationToken cancellationToken)
    {
        Guid accountId = restart.AccountId;
        DateTimeOffset now = restart.CreatedAt;
        bool always = restart.MailInterval <= TimeSpan.Zero;
        DateTimeOffset latest = always ? now : now - restart.MailInterval;

        int moved = await _context.Set<AccountMailStamp>()
                .Where(predicate: stamp => stamp.AccountId == accountId
                        && stamp.Kind == MailKind.VerifyEmail
                        && (always || stamp.LastQueuedAt <= latest))
                .ExecuteUpdateAsync(
                        setPropertyCalls: setters => setters.SetProperty(
                                propertyExpression: stamp => stamp.LastQueuedAt,
                                valueExpression: now),
                        cancellationToken: cancellationToken);
        if (moved > 0)
        {
            return true;
        }

        bool held = await _context.Set<AccountMailStamp>().AnyAsync(
                predicate: stamp => stamp.AccountId == accountId && stamp.Kind == MailKind.VerifyEmail,
                cancellationToken: cancellationToken);
        if (held)
        {
            return false;
        }

        _context.Add(entity: new AccountMailStamp(accountId: accountId, kind: MailKind.VerifyEmail, lastQueuedAt: now));
        return true;
    }

    /// <summary>
    /// One try to make a linked account: "address taken" when a verified account holds the address, as it was
    /// read, or when Identity finds the address in use; otherwise an unverified holder is deleted, the account
    /// is made with a verified address and no hash, its consents are added, and the link is stored, unless
    /// another account holds the subject.
    /// </summary>
    private async Task<LinkedAccountOutcome?> TryCreateLinkedAsync(
            NewLinkedAccountDto account,
            CancellationToken cancellationToken)
    {
        Account? holder = await _userManager.FindByEmailAsync(email: account.Email);
        if (holder is { EmailConfirmed: true })
        {
            return LinkedAccountOutcome.AddressTaken;
        }

        if (holder is not null
                && !WasStored(result: await _userManager.DeleteAsync(user: holder), action: ReplaceAction))
        {
            return null;
        }

        var entity = new Account(
                id: account.Id,
                email: account.Email,
                language: account.Language,
                createdAt: account.CreatedAt)
        {
            EmailConfirmed = true,
        };
        IdentityResult made = await _userManager.CreateAsync(user: entity);
        if (made.Errors.Any(predicate: IsDuplicateAddress))
        {
            return LinkedAccountOutcome.AddressTaken;
        }

        if (!WasStored(result: made, action: CreateAction))
        {
            return null;
        }

        AddConsents(accountId: account.Id, consents: account.Consents, acceptedAt: account.CreatedAt);
        return await LinkAsync(entity: entity, account: account, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Stores the link of a new account with what the context holds for it, which is its consents: "key in
    /// use" when another account holds the subject, and nothing when another request beat the write.
    /// </summary>
    private async Task<LinkedAccountOutcome?> LinkAsync(
            Account entity,
            NewLinkedAccountDto account,
            CancellationToken cancellationToken)
    {
        var login = new UserLoginInfo(
                loginProvider: account.LoginProvider,
                providerKey: account.ProviderKey,
                providerDisplayName: null);
        IdentityResult linked = await _userManager.AddLoginAsync(user: entity, login: login);
        if (linked.Errors.Any(predicate: IsSubjectInUse))
        {
            return LinkedAccountOutcome.KeyInUse;
        }

        if (!WasStored(result: linked, action: LinkAction))
        {
            return null;
        }

        await _context.SaveChangesAsync(cancellationToken: cancellationToken);
        return LinkedAccountOutcome.Created;
    }

    private void AddConsents(Guid accountId, IReadOnlyList<AccountConsentDto> consents, DateTimeOffset acceptedAt)
    {
        foreach (AccountConsentDto consent in consents)
        {
            _context.Add(
                    entity: new AccountConsent(
                            accountId: accountId,
                            kind: consent.Kind,
                            version: consent.Version,
                            acceptedAt: acceptedAt));
        }
    }
}
