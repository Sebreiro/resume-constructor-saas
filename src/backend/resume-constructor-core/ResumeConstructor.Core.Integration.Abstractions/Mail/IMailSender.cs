using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Integration.Abstractions.Mail;

/// <summary>
/// Sends the e-mails of the product. The port says what is sent and to whom, and nothing about the way: an
/// adapter decides how the e-mail leaves the process.
/// </summary>
public interface IMailSender
{
    /// <summary>
    /// Sends one e-mail. The call returns when the adapter has taken the whole e-mail; a failure of the adapter
    /// is passed on, and the caller decides what a failed send means.
    /// </summary>
    /// <param name="message">The e-mail to send.</param>
    /// <param name="cancellationToken">A token that cancels the call before the e-mail is sent.</param>
    /// <returns>A task that completes when the e-mail is sent.</returns>
    Task SendAsync(MailMessageDto message, CancellationToken cancellationToken);
}
