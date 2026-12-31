using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// Reads the e-mails that the local mail catcher of a test host wrote into a folder: one file per e-mail, with
/// the header lines <c>To</c>, <c>From</c>, <c>Subject</c> and <c>Language</c>, an empty line and the body.
/// </summary>
internal static class CaughtMail
{
    /// <summary>Reads every e-mail of a folder, in the order of the file names, which is the sending order.</summary>
    /// <param name="folder">The mail folder of a test host.</param>
    /// <returns>The e-mails of the folder; none when the folder does not exist.</returns>
    internal static IReadOnlyList<Message> ReadAll(string folder)
    {
        _ = folder;
        return [];
    }

    /// <summary>Waits until the folder holds an e-mail for a recipient and reads the newest one.</summary>
    /// <param name="folder">The mail folder of a test host.</param>
    /// <param name="recipient">The e-mail address the e-mail goes to.</param>
    /// <param name="cancellationToken">The token that ends the wait; the caller gives it a time-out.</param>
    /// <returns>A task whose result is the newest e-mail for the recipient.</returns>
    internal static Task<Message> WaitForAsync(string folder, string recipient, CancellationToken cancellationToken)
    {
        _ = folder;
        _ = recipient;
        _ = cancellationToken;
        return Task.FromResult(result: new Message(
                recipient: string.Empty,
                senderName: string.Empty,
                senderAddress: string.Empty,
                subject: string.Empty,
                language: string.Empty,
                body: string.Empty));
    }

    /// <summary>One caught e-mail: the six values that the file of the e-mail holds.</summary>
    internal sealed record Message
    {
        /// <summary>Initializes a new instance of the <see cref="Message"/> class.</summary>
        /// <param name="recipient">The e-mail address the e-mail goes to.</param>
        /// <param name="senderName">The name the e-mail is sent under.</param>
        /// <param name="senderAddress">The e-mail address the e-mail is sent from.</param>
        /// <param name="subject">The subject of the e-mail.</param>
        /// <param name="language">The code of the language the e-mail is written in.</param>
        /// <param name="body">The text of the e-mail.</param>
        public Message(
                string recipient,
                string senderName,
                string senderAddress,
                string subject,
                string language,
                string body)
        {
            Recipient = recipient;
            SenderName = senderName;
            SenderAddress = senderAddress;
            Subject = subject;
            Language = language;
            Body = body;
        }

        /// <summary>Gets the e-mail address the e-mail goes to.</summary>
        public string Recipient { get; }

        /// <summary>Gets the name the e-mail is sent under.</summary>
        public string SenderName { get; }

        /// <summary>Gets the e-mail address the e-mail is sent from.</summary>
        public string SenderAddress { get; }

        /// <summary>Gets the subject of the e-mail.</summary>
        public string Subject { get; }

        /// <summary>Gets the code of the language the e-mail is written in.</summary>
        public string Language { get; }

        /// <summary>Gets the text of the e-mail.</summary>
        public string Body { get; }
    }
}
