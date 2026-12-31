using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// Checks the address and the password of a caller who signs in. It makes no session: what follows a sign-in
/// that is <see cref="SignInOutcome.SignedIn"/> is for the caller to do.
/// </summary>
public interface ISignInService
{
    /// <summary>
    /// Checks a sign-in and answers exactly one outcome. The blanks around the address are ignored, and its
    /// letter case does not matter. An empty address or an empty password ends as
    /// <see cref="SignInOutcome.Invalid"/> with one error per empty field, and no account is looked at. An
    /// address that has no account and a wrong password end alike, as
    /// <see cref="SignInOutcome.InvalidCredentials"/>. A locked account ends as
    /// <see cref="SignInOutcome.LockedOut"/> with the time it stays locked, whatever the password is. The right
    /// password of an account whose address is not verified ends as
    /// <see cref="SignInOutcome.EmailNotVerified"/>, and the right password of a verified account as
    /// <see cref="SignInOutcome.SignedIn"/> with the id and the security stamp of the account. A wrong password
    /// counts against the account, and enough of them in a row lock it.
    /// </summary>
    /// <param name="email">The e-mail address the caller gave.</param>
    /// <param name="password">The password the caller gave.</param>
    /// <param name="cancellationToken">A token that cancels the sign-in before the password is checked.</param>
    /// <returns>A task whose result says how the sign-in ended, with what belongs to that outcome.</returns>
    Task<SignInResultDto> SignInAsync(string email, string password, CancellationToken cancellationToken);
}
