using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.Integration.Abstractions.Mail;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// Turns a row of the e-mail queue into the e-mail it stands for: the texts of the row's kind in the row's
/// language, to the address of the account, from the sender of the settings, with the links filled in. The token
/// of a link is made here, when the e-mail is composed, so the queue row never holds one and an e-mail that is
/// sent again carries a fresh token.
/// </summary>
internal sealed class MailComposer
{
    /// <summary>Initializes a new instance of the <see cref="MailComposer"/> class.</summary>
    /// <param name="accountStore">The port that makes the tokens of the links.</param>
    /// <param name="texts">The texts of the e-mails.</param>
    /// <param name="links">The builder of the links of the e-mails.</param>
    /// <param name="options">The settings that hold the sender of the e-mails.</param>
    public MailComposer(
            IAccountStore accountStore,
            MailTexts texts,
            MailLinkBuilder links,
            IOptions<MailOptions> options)
    {
        _accountStore = accountStore;
        _texts = texts;
        _links = links;
        _options = options.Value;
    }

    /// <summary>
    /// Composes the e-mail of a queue row for its account. An e-mail in a language without texts is written in
    /// English.
    /// </summary>
    /// <param name="message">The queue row: the kind of the e-mail and its language.</param>
    /// <param name="account">The account the e-mail is for.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>
    /// A task whose result is the e-mail, or nothing when the account is gone and no token can be made for it.
    /// </returns>
    /// <exception cref="InvalidOperationException">The kind of the row has no e-mail.</exception>
    internal async Task<MailMessageDto?> ComposeAsync(
            OutboxMessageDto message,
            AccountDto account,
            CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<string, string>? links = await BuildLinksAsync(
                kind: message.Kind,
                accountId: account.Id,
                cancellationToken: cancellationToken);
        if (links is null)
        {
            return null;
        }

        string body = _texts.Body(kind: message.Kind, language: message.Language);
        foreach (KeyValuePair<string, string> link in links)
        {
            body = body.Replace(oldValue: link.Key, newValue: link.Value, comparisonType: StringComparison.Ordinal);
        }

        return new MailMessageDto(
                recipient: account.Email,
                senderName: _options.SenderName,
                senderAddress: _options.SenderAddress,
                subject: _texts.Subject(kind: message.Kind, language: message.Language),
                language: _texts.LanguageFor(language: message.Language),
                body: body);
    }

    private const string LinkPlaceholder = "{link}";
    private const string SignInLinkPlaceholder = "{signInLink}";
    private const string ForgotPasswordLinkPlaceholder = "{forgotPasswordLink}";

    private readonly IAccountStore _accountStore;
    private readonly MailTexts _texts;
    private readonly MailLinkBuilder _links;
    private readonly MailOptions _options;

    private static Dictionary<string, string>? OneLink(string? link)
    {
        return link is null
                ? null
                : new Dictionary<string, string>(comparer: StringComparer.Ordinal) { [LinkPlaceholder] = link };
    }

    private async Task<IReadOnlyDictionary<string, string>?> BuildLinksAsync(
            MailKind kind,
            Guid accountId,
            CancellationToken cancellationToken)
    {
        switch (kind)
        {
            case MailKind.VerifyEmail:
                string? verificationToken = await _accountStore.CreateEmailVerificationTokenAsync(
                        accountId: accountId,
                        cancellationToken: cancellationToken);
                return OneLink(link: verificationToken is null
                        ? null
                        : _links.VerifyEmail(accountId: accountId, token: verificationToken));
            case MailKind.ResetPassword:
                string? resetToken = await _accountStore.CreatePasswordResetTokenAsync(
                        accountId: accountId,
                        cancellationToken: cancellationToken);
                return OneLink(link: resetToken is null
                        ? null
                        : _links.ResetPassword(accountId: accountId, token: resetToken));
            case MailKind.AccountExists:
                return new Dictionary<string, string>(comparer: StringComparer.Ordinal)
                {
                    [SignInLinkPlaceholder] = _links.SignIn(),
                    [ForgotPasswordLinkPlaceholder] = _links.ForgotPassword(),
                };
            default:
                throw new InvalidOperationException(message: $"The kind {kind} of a queued e-mail has no e-mail.");
        }
    }
}
