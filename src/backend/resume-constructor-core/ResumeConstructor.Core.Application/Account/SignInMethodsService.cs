using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// The use cases of the ways to sign in to an account, which hold the rules of them. A way in is a password or
/// a link to a Google account. The use case reads the ways in through the login port of the data access layer
/// and decides first, so a caller gets a clear outcome; then it asks the port to make the change, and the
/// outcome of the port wins, because the port checks the stored row again at the moment of the change.
/// <para>
/// To add a password it checks the password with the password rule of <see cref="AccountRules"/> and the
/// lengths of <see cref="AccountOptions"/>, the rule of a sign-up, before it reads anything, and it adds one
/// only to an account that has none.
/// </para>
/// <para>
/// To remove a password it leaves an account without a password as it is, and it refuses to remove the
/// password of an account that has no Google link, because no change may leave an account without a way in.
/// The rule is checked twice: here, on the ways in that were read, and in the port, on the stored row at the
/// moment of the change, so two changes at the same moment cannot remove both ways in.
/// </para>
/// <para>
/// To disconnect Google it does the same from the other side: it leaves an account without a Google link as it
/// is, and it refuses to remove the link of an account that has no password. The rule is checked twice here
/// too, so the removal of the password and the disconnect at the same moment leave one way in.
/// </para>
/// <para>
/// The port also compares the security stamp of the session with the one of the account, right before it
/// writes, so a session that a password reset ended changes nothing.
/// </para>
/// <para>
/// The use cases sign nobody in, send no e-mail and write no log line, so no id and no password reach a log.
/// </para>
/// </summary>
internal sealed class SignInMethodsService : ISignInMethodsService
{
    /// <summary>Initializes a new instance of the <see cref="SignInMethodsService"/> class.</summary>
    /// <param name="loginStore">The port that reads and changes the ways into an account.</param>
    /// <param name="accountOptions">The numbers of the account rules, with the lengths of a password.</param>
    public SignInMethodsService(IAccountLoginStore loginStore, IOptions<AccountOptions> accountOptions)
    {
        _loginStore = loginStore;
        _accountOptions = accountOptions.Value;
    }

    /// <inheritdoc />
    public async Task<SignInMethodsResultDto?> GetAsync(Guid accountId, CancellationToken cancellationToken)
    {
        SignInMethodsDto? methods = await ReadAsync(accountId: accountId, cancellationToken: cancellationToken);
        return methods is null
                ? null
                : new SignInMethodsResultDto(hasPassword: methods.HasPassword, hasGoogle: methods.HasLogin);
    }

    /// <inheritdoc />
    public async Task<WayInChangeResultDto> SetPasswordAsync(
            Guid accountId,
            string securityStamp,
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
            return new WayInChangeResultDto(outcome: WayInChangeOutcome.Invalid, errors: [error], securityStamp: null);
        }

        SignInMethodsDto? methods = await ReadAsync(accountId: accountId, cancellationToken: cancellationToken);
        if (methods is null)
        {
            return Ended(outcome: WayInChangeOutcome.AccountMissing);
        }

        if (methods.HasPassword)
        {
            return Ended(outcome: WayInChangeOutcome.PasswordAlreadySet);
        }

        LoginChangeResultDto change = await _loginStore.AddPasswordAsync(
                accountId: accountId,
                password: newPassword,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken);
        return ResultOf(change: change);
    }

    /// <inheritdoc />
    public async Task<WayInChangeResultDto> RemovePasswordAsync(
            Guid accountId,
            string securityStamp,
            CancellationToken cancellationToken)
    {
        SignInMethodsDto? methods = await ReadAsync(accountId: accountId, cancellationToken: cancellationToken);
        if (methods is null)
        {
            return Ended(outcome: WayInChangeOutcome.AccountMissing);
        }

        if (!methods.HasPassword)
        {
            return Ended(outcome: WayInChangeOutcome.NothingToRemove);
        }

        if (!methods.HasLogin)
        {
            return Ended(outcome: WayInChangeOutcome.LastWayIn);
        }

        LoginChangeResultDto change = await _loginStore.RemovePasswordAsync(
                accountId: accountId,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken);
        return ResultOf(change: change);
    }

    /// <inheritdoc />
    public async Task<WayInChangeResultDto> DisconnectGoogleAsync(
            Guid accountId,
            string securityStamp,
            CancellationToken cancellationToken)
    {
        SignInMethodsDto? methods = await ReadAsync(accountId: accountId, cancellationToken: cancellationToken);
        if (methods is null)
        {
            return Ended(outcome: WayInChangeOutcome.AccountMissing);
        }

        if (!methods.HasLogin)
        {
            return Ended(outcome: WayInChangeOutcome.NothingToRemove);
        }

        if (!methods.HasPassword)
        {
            return Ended(outcome: WayInChangeOutcome.LastWayIn);
        }

        LoginChangeResultDto change = await _loginStore.RemoveLoginAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                securityStamp: securityStamp,
                cancellationToken: cancellationToken);
        return ResultOf(change: change);
    }

    private readonly IAccountLoginStore _loginStore;
    private readonly AccountOptions _accountOptions;

    private static WayInChangeResultDto Ended(WayInChangeOutcome outcome)
    {
        return new WayInChangeResultDto(outcome: outcome, errors: [], securityStamp: null);
    }

    private static WayInChangeResultDto ResultOf(LoginChangeResultDto change)
    {
        if (change is { Outcome: LoginChangeOutcome.Done, SecurityStamp: string stamp })
        {
            return new WayInChangeResultDto(outcome: WayInChangeOutcome.Done, errors: [], securityStamp: stamp);
        }

        return Ended(outcome: OutcomeOf(outcome: change.Outcome));
    }

    private static WayInChangeOutcome OutcomeOf(LoginChangeOutcome outcome)
    {
        return outcome switch
        {
            LoginChangeOutcome.PasswordAlreadySet => WayInChangeOutcome.PasswordAlreadySet,
            LoginChangeOutcome.PasswordNotSet => WayInChangeOutcome.NothingToRemove,
            LoginChangeOutcome.NotLinked => WayInChangeOutcome.NothingToRemove,
            LoginChangeOutcome.WouldLeaveNoWayIn => WayInChangeOutcome.LastWayIn,
            LoginChangeOutcome.SessionOutdated => WayInChangeOutcome.SessionOutdated,
            _ => WayInChangeOutcome.AccountMissing,
        };
    }

    private Task<SignInMethodsDto?> ReadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return _loginStore.GetSignInMethodsAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                cancellationToken: cancellationToken);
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
