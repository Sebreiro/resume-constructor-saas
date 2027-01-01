using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// Finishes a sign-up with Google: it makes the account of a visitor who signed in at Google with a Google
/// account no account is linked to, once the visitor accepts the terms of service and the privacy policy.
/// </summary>
public interface IGoogleSignUpService
{
    /// <summary>
    /// Checks the sign-up and, when it keeps every rule, makes the account. First comes who signs up: a
    /// command whose subject is empty or longer than 255 characters, or whose address without the blanks
    /// around it is not an e-mail address the product accepts, cannot be kept; it stores nothing and ends as
    /// <see cref="GoogleSignUpOutcome.Expired"/>, whatever else it holds. The rules of the fields are checked
    /// next, in the order of the form: the acceptance of the two documents and the language code; a sign-up
    /// that breaks one stores nothing and ends as <see cref="GoogleSignUpOutcome.Invalid"/> with every broken
    /// rule. Then the version names of the two documents are compared with the current ones; a sign-up that
    /// names another version stores nothing and ends as <see cref="GoogleSignUpOutcome.DocumentsChanged"/>.
    /// Otherwise the account is made, with an id that is a version 7 Guid of the current time: its address is
    /// the address of the command without the blanks around it, in the letter case it was given, and is
    /// verified from the start; it has no password; it has one consent per document; and it is linked to the
    /// Google account of the command. An account that holds the address without a verified address is deleted
    /// whole in the same step. No e-mail is sent. The sign-up ends as
    /// <see cref="GoogleSignUpOutcome.Created"/> with the id and the security stamp of the account. When the
    /// account cannot be made, because an account with a verified address holds the address by now or another
    /// account is linked to the Google account by now, nothing is made or changed and the sign-up ends as
    /// <see cref="GoogleSignUpOutcome.Expired"/>.
    /// </summary>
    /// <param name="command">Who signs up, as Google said it, and what the visitor gave.</param>
    /// <param name="cancellationToken">A token that cancels the sign-up before anything is stored.</param>
    /// <returns>A task whose result says how the sign-up ended, with what belongs to that outcome.</returns>
    Task<GoogleSignUpResultDto> SignUpAsync(GoogleSignUpCommandDto command, CancellationToken cancellationToken);
}
