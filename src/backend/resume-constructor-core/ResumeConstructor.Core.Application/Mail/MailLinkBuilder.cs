using System;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// Builds the links of the e-mails. Every link starts with the public address of the app, from the setting
/// <c>App:PublicAddress</c>, and nothing of a request shapes it, so a request cannot point a link at another
/// host. A link that carries an account id and a token carries them in the fragment of the address, after
/// <c>#</c>: a browser sends no fragment to a server, so no server log, no proxy log and no referrer holds a
/// token.
/// </summary>
internal sealed class MailLinkBuilder
{
    /// <summary>Initializes a new instance of the <see cref="MailLinkBuilder"/> class.</summary>
    /// <param name="options">The settings that hold the public address of the app.</param>
    public MailLinkBuilder(IOptions<PublicAddressOptions> options)
    {
        var address = new Uri(uriString: options.Value.PublicAddress, uriKind: UriKind.Absolute);
        _baseAddress = address.GetLeftPart(part: UriPartial.Authority);
    }

    /// <summary>Builds the link to the page that verifies the e-mail address of an account.</summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="token">The token that proves the link was sent to the address of the account.</param>
    /// <returns>The link, with the id and the token in its fragment.</returns>
    internal string VerifyEmail(Guid accountId, string token)
    {
        return WithToken(path: VerifyEmailPath, accountId: accountId, token: token);
    }

    /// <summary>Builds the link to the page that sets a new password of an account.</summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="token">The token that proves the link was sent to the address of the account.</param>
    /// <returns>The link, with the id and the token in its fragment.</returns>
    internal string ResetPassword(Guid accountId, string token)
    {
        return WithToken(path: ResetPasswordPath, accountId: accountId, token: token);
    }

    /// <summary>Builds the link to the sign-in page. It carries no id and no token.</summary>
    /// <returns>The link.</returns>
    internal string SignIn()
    {
        return _baseAddress + SignInPath;
    }

    /// <summary>
    /// Builds the link to the page where a reader asks for a new password. It carries no id and no token.
    /// </summary>
    /// <returns>The link.</returns>
    internal string ForgotPassword()
    {
        return _baseAddress + ForgotPasswordPath;
    }

    private const string VerifyEmailPath = "/verify-email";
    private const string ResetPasswordPath = "/reset-password";
    private const string SignInPath = "/sign-in";
    private const string ForgotPasswordPath = "/forgot-password";
    private const string IdFormat = "D";

    private readonly string _baseAddress;

    private string WithToken(string path, Guid accountId, string token)
    {
        string id = accountId.ToString(format: IdFormat);
        return $"{_baseAddress}{path}#id={id}&token={Uri.EscapeDataString(stringToEscape: token)}";
    }
}
