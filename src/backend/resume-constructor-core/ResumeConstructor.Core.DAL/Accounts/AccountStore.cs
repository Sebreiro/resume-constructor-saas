using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The account port on Identity's user manager and the EF Core context of the request, which is the context the
/// user manager's store writes through. A sign-up hashes the password first and then writes the account, its
/// consents, the queue row of the verification e-mail and the mail stamp in one transaction, so all of them exist
/// or none; the transaction holds the one writer of the database for the inserts only, never for the hash. No
/// claim, role or user-token method of the user manager is called: the model has no table for them. The login
/// table <c>account_login</c> is in the model, and the login methods of the user manager are called by
/// <see cref="AccountLoginStore"/> only.
/// </summary>
internal sealed class AccountStore : IAccountStore
{
    /// <summary>Initializes a new instance of the <see cref="AccountStore"/> class.</summary>
    /// <param name="context">The EF Core context of the request, shared with the user manager's store.</param>
    /// <param name="userManager">Identity's user manager for an account.</param>
    /// <param name="timeProvider">The clock that gives the current time.</param>
    public AccountStore(ResumeDbContext context, UserManager<Account> userManager, TimeProvider timeProvider)
    {
        _context = context;
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    /// <remarks>
    /// The order is fixed. With no transaction open: the password validators of the user manager, then the hash.
    /// Then the transaction: the user manager's create without a password, which checks the address and adds the
    /// account with the hash already set, then the consents, the queue row and the stamp, one save, the commit.
    /// An address that already has an account is found inside the transaction, after the hash, so a known address
    /// costs what a new one costs. A call that does not commit leaves nothing in the database and nothing in the
    /// context of the request.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Identity refused the password or the account for a reason other than an address that already has one. The
    /// message holds the error codes of Identity and never the address or the password.
    /// </exception>
    public async Task<bool> CreateAsync(NewAccountDto account, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var entity = new Account(
                id: account.Id,
                email: account.Email,
                language: account.Language,
                createdAt: account.CreatedAt);
        await ValidatePasswordAsync(entity: entity, password: account.Password);
        entity.PasswordHash = _userManager.PasswordHasher.HashPassword(user: entity, password: account.Password);

        await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(
                cancellationToken: cancellationToken);
        bool committed = false;
        try
        {
            if (!await AddAccountAsync(entity: entity))
            {
                await transaction.RollbackAsync(cancellationToken: cancellationToken);
                return false;
            }

            AddConsents(account: account);
            AccountMailQueue.AddFirst(context: _context, message: VerificationMessage(account: account));
            await _context.SaveChangesAsync(cancellationToken: cancellationToken);
            await transaction.CommitAsync(cancellationToken: cancellationToken);
            committed = true;
            return true;
        }
        finally
        {
            if (!committed)
            {
                _context.ChangeTracker.Clear();
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>The address is trimmed and looked up through the normalized form of the user manager.</remarks>
    public async Task<AccountDto?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ToDto(account: await _userManager.FindByEmailAsync(email: email.Trim()));
    }

    /// <inheritdoc />
    public async Task<AccountDto?> FindByIdAsync(Guid accountId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ToDto(account: await FindAsync(accountId: accountId));
    }

    /// <inheritdoc />
    /// <remarks>
    /// The language is written by the user manager's update, which honours the concurrency stamp of the account
    /// and gives it a new one. When another request changed the account between the read and the write, such as
    /// a wrong sign-in that counts a failed try, the account is read again and the change is made again, at most
    /// <see cref="StoreAttempts"/> times, so the other change is kept and the language is stored.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Identity did not store the change: it refused it, or another request changed the account before every
    /// try. The message holds the error codes of Identity and nothing of the account.
    /// </exception>
    public async Task<bool> SetLanguageAsync(Guid accountId, string language, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Account? account = await FindAsync(accountId: accountId);
        if (account is null)
        {
            return false;
        }

        IdentityResult result = await StoreLanguageAsync(account: account, language: language);
        for (int attempt = 1; attempt < StoreAttempts && WasBeaten(result: result); attempt++)
        {
            await _context.Entry(entity: account).ReloadAsync(cancellationToken: cancellationToken);
            result = await StoreLanguageAsync(account: account, language: language);
        }

        if (!result.Succeeded)
        {
            _context.ChangeTracker.Clear();
            throw Refused(action: "store the language of the account", result: result);
        }

        return true;
    }

    /// <inheritdoc />
    /// <remarks>
    /// The row is queued at the time of the injected clock, in the language the account has at that moment. The
    /// mail stamp of the account and the kind decides, inside one transaction; see
    /// <see cref="AccountMailQueue.AddUnlessRecentAsync"/>.
    /// </remarks>
    public async Task<bool> QueueMailAsync(
            Guid accountId,
            MailKind kind,
            TimeSpan minimumInterval,
            CancellationToken cancellationToken)
    {
        string? language = await _context.Set<Account>()
                .Where(predicate: account => account.Id == accountId)
                .Select(selector: account => account.Language)
                .SingleOrDefaultAsync(cancellationToken: cancellationToken);
        if (language is null)
        {
            return false;
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        var message = new OutboxMessage(
                id: Guid.CreateVersion7(timestamp: now),
                accountId: accountId,
                kind: kind,
                language: language,
                createdAt: now,
                dueAt: now);
        return await AccountMailQueue.AddUnlessRecentAsync(
                context: _context,
                message: message,
                minimumInterval: minimumInterval,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The token comes from Identity's default token provider. Nothing stores it or logs it.</remarks>
    public async Task<string?> CreateEmailVerificationTokenAsync(Guid accountId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Account? account = await FindAsync(accountId: accountId);
        if (account is null)
        {
            return null;
        }

        return LinkToken.Encode(token: await _userManager.GenerateEmailConfirmationTokenAsync(user: account));
    }

    /// <inheritdoc />
    /// <remarks>
    /// The token comes from the token provider of the reset link, which Identity's options name for a reset.
    /// Nothing stores it or logs it.
    /// </remarks>
    public async Task<string?> CreatePasswordResetTokenAsync(Guid accountId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Account? account = await FindAsync(accountId: accountId);
        if (account is null)
        {
            return null;
        }

        return LinkToken.Encode(token: await _userManager.GeneratePasswordResetTokenAsync(user: account));
    }

    private const int StoreAttempts = 5;

    private readonly ResumeDbContext _context;
    private readonly UserManager<Account> _userManager;
    private readonly TimeProvider _timeProvider;

    private static bool IsDuplicateAddress(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName);
    }

    private static bool IsConcurrencyFailure(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.ConcurrencyFailure);
    }

    private static bool WasBeaten(IdentityResult result)
    {
        return !result.Succeeded && result.Errors.All(predicate: IsConcurrencyFailure);
    }

    private static InvalidOperationException Refused(string action, IdentityResult result)
    {
        string codes = string.Join(separator: ", ", values: result.Errors.Select(selector: error => error.Code));
        return new InvalidOperationException(message: $"Identity did not {action}: {codes}.");
    }

    private static AccountDto? ToDto(Account? account)
    {
        if (account is null)
        {
            return null;
        }

        return new AccountDto(
                id: account.Id,
                email: account.Email ?? string.Empty,
                emailVerified: account.EmailConfirmed,
                language: account.Language);
    }

    private Task<IdentityResult> StoreLanguageAsync(Account account, string language)
    {
        _context.Entry(entity: account).Property(propertyExpression: stored => stored.Language).CurrentValue = language;
        return _userManager.UpdateAsync(user: account);
    }

    private async Task<Account?> FindAsync(Guid accountId)
    {
        return await _userManager.FindByIdAsync(userId: accountId.ToString());
    }

    private async Task ValidatePasswordAsync(Account entity, string password)
    {
        foreach (IPasswordValidator<Account> validator in _userManager.PasswordValidators)
        {
            IdentityResult result = await validator.ValidateAsync(
                    manager: _userManager,
                    user: entity,
                    password: password);
            if (!result.Succeeded)
            {
                throw Refused(action: "make the account", result: result);
            }
        }
    }

    private async Task<bool> AddAccountAsync(Account entity)
    {
        IdentityResult result = await _userManager.CreateAsync(user: entity);
        if (result.Succeeded)
        {
            return true;
        }

        if (result.Errors.Any(predicate: IsDuplicateAddress))
        {
            return false;
        }

        throw Refused(action: "make the account", result: result);
    }

    private void AddConsents(NewAccountDto account)
    {
        foreach (AccountConsentDto consent in account.Consents)
        {
            _context.Add(
                    entity: new AccountConsent(
                            accountId: account.Id,
                            kind: consent.Kind,
                            version: consent.Version,
                            acceptedAt: account.CreatedAt));
        }
    }

    private OutboxMessage VerificationMessage(NewAccountDto account)
    {
        return new OutboxMessage(
                id: Guid.CreateVersion7(timestamp: _timeProvider.GetUtcNow()),
                accountId: account.Id,
                kind: MailKind.VerifyEmail,
                language: account.Language,
                createdAt: account.CreatedAt,
                dueAt: account.CreatedAt);
    }
}
