using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Application.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.Application.Account;

/// <summary>
/// Checks a sign-in. It trims the address, refuses an empty address or password without asking anything, and
/// otherwise asks the sign-in port of the data access layer to check the password, which also counts the wrong
/// ones and locks an account. It maps the three answers of the port to the outcomes of a sign-in and adds
/// nothing of its own: an address without an account, a wrong password and a locked account stay one outcome.
/// An address longer than <see cref="AccountRules.MaxEmailLength"/> and a password longer than the greatest
/// length of <see cref="AccountOptions"/> get that same outcome without the port being asked, so no password
/// is hashed for them: sign-up and the reset of a password refuse such values, so no account has them, and the
/// hash of a long text is work a client could ask for again and again. That answer comes sooner than a checked
/// one, which tells the length of the value the client sent and nothing about an account.
/// The password goes to the port and nowhere else, and the use case writes no log line, so no address and no
/// password reach a log.
/// </summary>
internal sealed class SignInService : ISignInService
{
    /// <summary>Initializes a new instance of the <see cref="SignInService"/> class.</summary>
    /// <param name="signInStore">The port that checks the password of an account.</param>
    /// <param name="accountOptions">The numbers of the account rules.</param>
    public SignInService(IAccountSignInStore signInStore, IOptions<AccountOptions> accountOptions)
    {
        _signInStore = signInStore;
        _accountOptions = accountOptions.Value;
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

        if (address.Length > AccountRules.MaxEmailLength || password.Length > _accountOptions.PasswordMaxLength)
        {
            return Refused(outcome: SignInOutcome.InvalidCredentials, errors: []);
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
                    securityStamp: check.SecurityStamp),
            PasswordCheckOutcome.NotVerified => Refused(outcome: SignInOutcome.EmailNotVerified, errors: []),
            _ => Refused(outcome: SignInOutcome.InvalidCredentials, errors: []),
        };
    }

    private readonly IAccountSignInStore _signInStore;
    private readonly AccountOptions _accountOptions;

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
        return new SignInResultDto(outcome: outcome, errors: errors, accountId: null, securityStamp: null);
    }
}
