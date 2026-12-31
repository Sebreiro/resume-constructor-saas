using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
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
/// claim, login, role or user-token method of the user manager is called: the model has no table for them.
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
    public Task<AccountDto?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return Task.FromResult<AccountDto?>(result: null);
    }

    /// <inheritdoc />
    public Task<AccountDto?> FindByIdAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return Task.FromResult<AccountDto?>(result: null);
    }

    /// <inheritdoc />
    public Task<bool> SetLanguageAsync(Guid accountId, string language, CancellationToken cancellationToken)
    {
        return Task.FromResult(result: false);
    }

    /// <inheritdoc />
    public Task<bool> QueueMailAsync(
            Guid accountId,
            MailKind kind,
            TimeSpan minimumInterval,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: false);
    }

    /// <inheritdoc />
    public Task<string?> CreateEmailVerificationTokenAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return Task.FromResult<string?>(result: null);
    }

    /// <inheritdoc />
    public Task<string?> CreatePasswordResetTokenAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return Task.FromResult<string?>(result: null);
    }

    private readonly ResumeDbContext _context;
    private readonly UserManager<Account> _userManager;
    private readonly TimeProvider _timeProvider;

    private static bool IsDuplicateAddress(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName);
    }

    private static InvalidOperationException Refused(IdentityResult result)
    {
        string codes = string.Join(separator: ", ", values: result.Errors.Select(selector: error => error.Code));
        return new InvalidOperationException(message: $"Identity did not make the account: {codes}.");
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
                throw Refused(result: result);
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

        throw Refused(result: result);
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
