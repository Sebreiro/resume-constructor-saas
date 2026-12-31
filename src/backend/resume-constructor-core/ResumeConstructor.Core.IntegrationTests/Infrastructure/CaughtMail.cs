using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// Reads the e-mails that the local mail catcher of a test host wrote into a folder: one UTF-8 file per e-mail,
/// with the header lines <c>To</c>, <c>From</c>, <c>Subject</c> and <c>Language</c>, an empty line and the body.
/// Only files with the extension <c>.txt</c> are read, so a file that the catcher is still writing is never
/// seen. The newest e-mail is the last one by file name: the names start with the time of the host's clock, so
/// under a test clock that does not move, two e-mails have no order between them.
/// </summary>
internal static class CaughtMail
{
    /// <summary>Reads every e-mail of a folder, in the order of the file names, which is the sending order.</summary>
    /// <param name="folder">The mail folder of a test host.</param>
    /// <returns>The e-mails of the folder; none when the folder does not exist.</returns>
    /// <exception cref="InvalidOperationException">A file of the folder is not an e-mail of the catcher.</exception>
    internal static IReadOnlyList<Message> ReadAll(string folder)
    {
        if (!Directory.Exists(path: folder))
        {
            return [];
        }

        return
        [
            .. Directory.EnumerateFiles(path: folder)
                    .Where(predicate: file => file.EndsWith(
                            value: FileExtension,
                            comparisonType: StringComparison.Ordinal))
                    .OrderBy(keySelector: file => Path.GetFileName(path: file), comparer: StringComparer.Ordinal)
                    .Select(selector: Read),
        ];
    }

    /// <summary>
    /// Waits until the folder holds an e-mail for a recipient and reads the newest one. It looks every 50 ms.
    /// The caller bounds the wait: it gives a token that ends after a time-out, and the wait then fails with an
    /// error that names the recipient and the folder, so a missing e-mail fails a test and never hangs it.
    /// </summary>
    /// <param name="folder">The mail folder of a test host.</param>
    /// <param name="recipient">The e-mail address the e-mail goes to, exactly as it was sent.</param>
    /// <param name="cancellationToken">The token that ends the wait; the caller gives it a time-out.</param>
    /// <returns>A task whose result is the newest e-mail for the recipient.</returns>
    /// <exception cref="TimeoutException">The token ended the wait before an e-mail for the recipient came.</exception>
    internal static async Task<Message> WaitForAsync(
            string folder,
            string recipient,
            CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                Message? newest = ReadAll(folder: folder).LastOrDefault(predicate: mail => string.Equals(
                        a: mail.Recipient,
                        b: recipient,
                        comparisonType: StringComparison.Ordinal));
                if (newest is not null)
                {
                    return newest;
                }

                await Task.Delay(delay: _pollInterval, cancellationToken: cancellationToken);
            }
        }
        catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                    message: $"No e-mail for {recipient} was caught in the folder {folder} before the wait ended.",
                    innerException: exception);
        }
    }

    private const string FileExtension = ".txt";
    private const string HeaderEnd = "\n\n";
    private const string RecipientHeader = "To: ";
    private const string SenderHeader = "From: ";
    private const string SubjectHeader = "Subject: ";
    private const string LanguageHeader = "Language: ";
    private const string AddressStart = " <";
    private const char AddressEnd = '>';
    private const int HeaderLineCount = 4;

    private static readonly TimeSpan _pollInterval = TimeSpan.FromMilliseconds(milliseconds: 50);

    private static readonly UTF8Encoding _encoding = new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    private static Message Read(string file)
    {
        string text = File.ReadAllText(path: file, encoding: _encoding);
        int headerEnd = text.IndexOf(value: HeaderEnd, comparisonType: StringComparison.Ordinal);
        string[] lines = headerEnd < 0 ? [] : text[..headerEnd].Split(separator: '\n');
        if (lines.Length != HeaderLineCount)
        {
            throw NotAnEmail(file: file);
        }

        string sender = Value(line: lines[1], header: SenderHeader, file: file);
        int addressStart = sender.LastIndexOf(value: AddressStart, comparisonType: StringComparison.Ordinal);
        if (addressStart < 0 || !sender.EndsWith(value: AddressEnd))
        {
            throw NotAnEmail(file: file);
        }

        return new Message(
                recipient: Value(line: lines[0], header: RecipientHeader, file: file),
                senderName: sender[..addressStart],
                senderAddress: sender[(addressStart + AddressStart.Length)..^1],
                subject: Value(line: lines[2], header: SubjectHeader, file: file),
                language: Value(line: lines[3], header: LanguageHeader, file: file),
                body: text[(headerEnd + HeaderEnd.Length)..]);
    }

    private static string Value(string line, string header, string file)
    {
        return line.StartsWith(value: header, comparisonType: StringComparison.Ordinal)
                ? line[header.Length..]
                : throw NotAnEmail(file: file);
    }

    private static InvalidOperationException NotAnEmail(string file)
    {
        return new InvalidOperationException(
                message: $"The file {file} is not an e-mail of the local mail catcher: it must start with the lines "
                        + "To, From, Subject and Language and one empty line.");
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
