using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The login port on Identity's user manager and the EF Core context of the request. A link is a row of the
/// table <c>account_login</c>, read and written through the login methods of the user manager. Every change of
/// the ways into an account is one try that is repeated: the account is read, the change is judged on what was
/// read, and the user manager stores it only on the version of the account row that was read. A try that
/// another request beat leaves nothing behind, and the next try reads and judges again, so two changes of one
/// account at the same moment never both pass on what they read before. The class writes no log entry, so no
/// subject and no password can reach a log through it.
/// </summary>
internal sealed class AccountLoginStore : IAccountLoginStore
{
    /// <summary>Initializes a new instance of the <see cref="AccountLoginStore"/> class.</summary>
    /// <param name="context">The EF Core context of the request, shared with the user manager's store.</param>
    /// <param name="userManager">Identity's user manager for an account.</param>
    public AccountLoginStore(ResumeDbContext context, UserManager<Account> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    /// <inheritdoc />
    public async Task<AccountDto?> FindByLoginAsync(
            string provider,
            string providerKey,
            CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Account? account = await _userManager.FindByLoginAsync(loginProvider: provider, providerKey: providerKey);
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

    /// <inheritdoc />
    public async Task<SignInMethodsDto?> GetSignInMethodsAsync(
            Guid accountId,
            string provider,
            CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Account? account = await FindAsync(accountId: accountId);
        if (account is null)
        {
            return null;
        }

        bool hasPassword = await _userManager.HasPasswordAsync(user: account);
        string? providerKey = await FindProviderKeyAsync(account: account, provider: provider);
        return new SignInMethodsDto(hasPassword: hasPassword, hasLogin: providerKey is not null);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The user manager's own add of a login does not renew the security stamp, so the link and the new stamp
    /// are stored in one transaction: both, or nothing.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Identity did not store the link for a reason other than a subject that another account holds, or five
    /// tries in a row were beaten by other requests. The message holds the error codes of Identity and nothing
    /// of the account or the subject.
    /// </exception>
    public async Task<LoginChangeResultDto> AddLoginAsync(
            Guid accountId,
            string provider,
            string providerKey,
            CancellationToken cancellationToken)
    {
        return await ChangeAsync(
                accountId: accountId,
                attempt: account => LinkAsync(
                        account: account,
                        provider: provider,
                        providerKey: providerKey,
                        cancellationToken: cancellationToken),
                action: LinkAction,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The user manager answers success for a link that is not there, so the row is looked for first. The user
    /// manager removes the row and renews the security stamp in one write.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Identity did not store the removal, or five tries in a row were beaten by other requests. The message
    /// holds the error codes of Identity and nothing of the account.
    /// </exception>
    public async Task<LoginChangeResultDto> RemoveLoginAsync(
            Guid accountId,
            string provider,
            CancellationToken cancellationToken)
    {
        return await ChangeAsync(
                accountId: accountId,
                attempt: account => UnlinkAsync(account: account, provider: provider),
                action: UnlinkAction,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task<LoginChangeResultDto> AddPasswordAsync(
            Guid accountId,
            string password,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: Answer(outcome: LoginChangeOutcome.Unknown));
    }

    /// <inheritdoc />
    public Task<LoginChangeResultDto> RemovePasswordAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return Task.FromResult(result: Answer(outcome: LoginChangeOutcome.Unknown));
    }

    /// <summary>
    /// How often a change of an account is tried when another request changed the same account in between.
    /// </summary>
    private const int StoreAttempts = 5;

    private const string LinkAction = "store the link of the account";
    private const string UnlinkAction = "remove the link of the account";

    private readonly ResumeDbContext _context;
    private readonly UserManager<Account> _userManager;

    private static LoginChangeResultDto Answer(LoginChangeOutcome outcome)
    {
        return new LoginChangeResultDto(outcome: outcome, securityStamp: null);
    }

    private static bool IsConcurrencyFailure(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.ConcurrencyFailure);
    }

    private static bool IsLoginOfAnotherAccount(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.LoginAlreadyAssociated);
    }

    private static InvalidOperationException Refused(string action, IdentityResult result)
    {
        string codes = string.Join(separator: ", ", values: result.Errors.Select(selector: error => error.Code));
        return new InvalidOperationException(message: $"Identity did not {action}: {codes}.");
    }

    /// <summary>
    /// Reads what one try of a change gave from the answer of the user manager: done, an outcome that the port
    /// names, or nothing when another request changed the account in between, so the try is made again. Any
    /// other refusal of Identity is an error.
    /// </summary>
    private static LoginChangeOutcome? ToOutcome(IdentityResult result, string action)
    {
        if (result.Succeeded)
        {
            return LoginChangeOutcome.Done;
        }

        if (result.Errors.All(predicate: IsConcurrencyFailure))
        {
            return null;
        }

        if (result.Errors.Any(predicate: IsLoginOfAnotherAccount))
        {
            return LoginChangeOutcome.KeyInUse;
        }

        throw Refused(action: action, result: result);
    }

    private async Task<Account?> FindAsync(Guid accountId)
    {
        return await _userManager.FindByIdAsync(userId: accountId.ToString());
    }

    private async Task<string?> FindProviderKeyAsync(Account account, string provider)
    {
        IList<UserLoginInfo> logins = await _userManager.GetLoginsAsync(user: account);
        UserLoginInfo? login = logins.FirstOrDefault(predicate: candidate => string.Equals(
                a: candidate.LoginProvider,
                b: provider,
                comparisonType: StringComparison.Ordinal));
        return login?.ProviderKey;
    }

    /// <summary>
    /// One try to link an account: refused when the account, as it was read, has a link of the provider;
    /// otherwise the link and a new security stamp are stored in one transaction. A try that does not commit
    /// rolls the transaction back.
    /// </summary>
    private async Task<LoginChangeOutcome?> LinkAsync(
            Account account,
            string provider,
            string providerKey,
            CancellationToken cancellationToken)
    {
        if (await FindProviderKeyAsync(account: account, provider: provider) is not null)
        {
            return LoginChangeOutcome.AlreadyLinked;
        }

        await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(
                cancellationToken: cancellationToken);
        var login = new UserLoginInfo(loginProvider: provider, providerKey: providerKey, providerDisplayName: null);
        IdentityResult result = await _userManager.AddLoginAsync(user: account, login: login);
        if (result.Succeeded)
        {
            result = await _userManager.UpdateSecurityStampAsync(user: account);
        }

        if (result.Succeeded)
        {
            await transaction.CommitAsync(cancellationToken: cancellationToken);
        }

        return ToOutcome(result: result, action: LinkAction);
    }

    /// <summary>
    /// One try to remove the link of an account: refused when the account, as it was read, has no link of the
    /// provider or no password; otherwise the user manager removes the row and renews the security stamp.
    /// </summary>
    private async Task<LoginChangeOutcome?> UnlinkAsync(Account account, string provider)
    {
        string? providerKey = await FindProviderKeyAsync(account: account, provider: provider);
        if (providerKey is null)
        {
            return LoginChangeOutcome.NotLinked;
        }

        if (!await _userManager.HasPasswordAsync(user: account))
        {
            return LoginChangeOutcome.WouldLeaveNoWayIn;
        }

        IdentityResult result = await _userManager.RemoveLoginAsync(
                user: account,
                loginProvider: provider,
                providerKey: providerKey);
        return ToOutcome(result: result, action: UnlinkAction);
    }

    /// <summary>
    /// Makes a change of the ways into an account, at most <see cref="StoreAttempts"/> times. Each try reads the
    /// account first, so what the try judges is the version of the account row that its write is stored on. A
    /// try that another request beat is made again: the user manager found the account row changed, or the
    /// database refused a row because of what another request stored in between. A try that stores nothing
    /// leaves nothing in the context of the request. The answer of a change that was made holds the security
    /// stamp the account has after it.
    /// </summary>
    private async Task<LoginChangeResultDto> ChangeAsync(
            Guid accountId,
            Func<Account, Task<LoginChangeOutcome?>> attempt,
            string action,
            CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        for (int tries = 1; tries <= StoreAttempts; tries++)
        {
            Account? account = await FindAsync(accountId: accountId);
            if (account is null)
            {
                return Answer(outcome: LoginChangeOutcome.AccountMissing);
            }

            LoginChangeOutcome? outcome = null;
            try
            {
                outcome = await attempt(account);
            }
            catch (DbUpdateException) when (tries < StoreAttempts)
            {
                outcome = null;
            }
            finally
            {
                if (outcome is not LoginChangeOutcome.Done)
                {
                    _context.ChangeTracker.Clear();
                }
            }

            if (outcome is LoginChangeOutcome.Done)
            {
                return new LoginChangeResultDto(outcome: LoginChangeOutcome.Done, securityStamp: account.SecurityStamp);
            }

            if (outcome is not null)
            {
                return Answer(outcome: outcome.Value);
            }
        }

        var beaten = IdentityResult.Failed(errors: _userManager.ErrorDescriber.ConcurrencyFailure());
        throw Refused(action: action, result: beaten);
    }
}
