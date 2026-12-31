using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// Checks a sign-in. It trims the address, refuses an empty address or password without asking anything, and
/// otherwise asks the sign-in port of the data access layer to check the password, which also counts the wrong
/// ones and locks an account. It maps the four answers of the port to the outcomes of a sign-in and adds
/// nothing of its own: an address without an account and a wrong password stay one outcome. The password goes
/// to the port and nowhere else, and the use case writes no log line, so no address and no password reach a
/// log.
/// </summary>
internal sealed class SignInService : ISignInService
{
    /// <summary>Initializes a new instance of the <see cref="SignInService"/> class.</summary>
    /// <param name="signInStore">The port that checks the password of an account.</param>
    public SignInService(IAccountSignInStore signInStore)
    {
        _signInStore = signInStore;
    }

    /// <inheritdoc />
    public async Task<SignInResultDto> SignInAsync(string email, string password, CancellationToken cancellationToken)
    {
        string address = email.Trim();
        List<FieldErrorDto> errors = FindEmptyFields(address: address, password: password);
        if (errors.Count > 0)
        {
            return Refused(outcome: SignInOutcome.Invalid, errors: errors);
        }

        PasswordCheckResultDto check = await _signInStore.CheckPasswordAsync(
                email: address,
                password: password,
                cancellationToken: cancellationToken);
        return check.Outcome switch
        {
            PasswordCheckOutcome.Accepted => new SignInResultDto(
                    outcome: SignInOutcome.SignedIn,
                    errors: [],
                    accountId: check.AccountId,
                    securityStamp: check.SecurityStamp,
                    lockedFor: null),
            PasswordCheckOutcome.NotVerified => Refused(outcome: SignInOutcome.EmailNotVerified, errors: []),
            PasswordCheckOutcome.LockedOut => new SignInResultDto(
                    outcome: SignInOutcome.LockedOut,
                    errors: [],
                    accountId: null,
                    securityStamp: null,
                    lockedFor: check.LockedFor ?? TimeSpan.Zero),
            _ => Refused(outcome: SignInOutcome.InvalidCredentials, errors: []),
        };
    }

    private readonly IAccountSignInStore _signInStore;

    private static List<FieldErrorDto> FindEmptyFields(string address, string password)
    {
        List<FieldErrorDto> errors = [];
        if (address.Length == 0)
        {
            errors.Add(item: Required(field: AccountField.Email));
        }

        if (password.Length == 0)
        {
            errors.Add(item: Required(field: AccountField.Password));
        }

        return errors;
    }

    private static FieldErrorDto Required(AccountField field)
    {
        return new FieldErrorDto(field: field, kind: FieldErrorKind.Required, limit: null);
    }

    private static SignInResultDto Refused(SignInOutcome outcome, IReadOnlyList<FieldErrorDto> errors)
    {
        return new SignInResultDto(
                outcome: outcome,
                errors: errors,
                accountId: null,
                securityStamp: null,
                lockedFor: null);
    }
}
