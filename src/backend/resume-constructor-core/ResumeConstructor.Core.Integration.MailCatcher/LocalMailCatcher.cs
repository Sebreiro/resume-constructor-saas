using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Integration.Abstractions.Mail;

namespace ResumeConstructor.Core.Integration.MailCatcher;

/// <summary>
/// The mail adapter of local runs and tests: it sends nothing over a network and writes each e-mail as one text
/// file into the folder of the setting <c>MailCatcher:Folder</c>. The file is UTF-8 without a byte order mark:
/// the header lines <c>To</c>, <c>From</c>, <c>Subject</c> and <c>Language</c>, each ended by a line feed, one
/// empty line, and the body as it was given. A file is written under a name that ends in <c>.part</c> and then
/// renamed, so a file with its final name is always a whole e-mail.
/// </summary>
internal sealed class LocalMailCatcher : IMailSender
{
    /// <summary>Initializes a new instance of the <see cref="LocalMailCatcher"/> class.</summary>
    /// <param name="options">The settings of the catcher, which hold its folder.</param>
    /// <param name="environment">The host environment; its content root is the base of a relative folder.</param>
    /// <param name="timeProvider">The clock whose time starts the name of each file.</param>
    /// <param name="logger">The logger that gets the line of a written e-mail.</param>
    public LocalMailCatcher(
            IOptions<MailCatcherOptions> options,
            IHostEnvironment environment,
            TimeProvider timeProvider,
            ILogger<LocalMailCatcher> logger)
    {
        _options = options;
        _environment = environment;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// Writes the e-mail as one file and logs the name of the file. The folder is made when it is missing. A
    /// failure of the file system is passed on.
    /// </summary>
    /// <param name="message">The e-mail to write.</param>
    /// <param name="cancellationToken">A token that cancels the call before the file is written.</param>
    /// <returns>A task that completes when the file has its final name.</returns>
    public async Task SendAsync(MailMessageDto message, CancellationToken cancellationToken)
    {
        string folder = Path.GetFullPath(path: _options.Value.Folder, basePath: _environment.ContentRootPath);
        Directory.CreateDirectory(path: folder);
        string fileName = NewFileName();
        string finalPath = Path.Combine(path1: folder, path2: fileName);
        string partPath = finalPath + PartSuffix;

        await File.WriteAllTextAsync(
                path: partPath,
                contents: FileText(message: message),
                encoding: _encoding,
                cancellationToken: cancellationToken);
        File.Move(sourceFileName: partPath, destFileName: finalPath);

        MailCatcherLog.MailWritten(logger: _logger, fileName: fileName);
    }

    private const string FileTimeFormat = "yyyyMMdd'T'HHmmssfffffff";
    private const string FileExtension = ".txt";
    private const string PartSuffix = ".part";
    private const char LineEnd = '\n';
    private const char Space = ' ';

    private static readonly UTF8Encoding _encoding = new(encoderShouldEmitUTF8Identifier: false);

    private readonly IOptions<MailCatcherOptions> _options;
    private readonly IHostEnvironment _environment;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<LocalMailCatcher> _logger;

    private static string FileText(MailMessageDto message)
    {
        var text = new StringBuilder();
        text.Append(value: "To: ").Append(value: OneLine(value: message.Recipient)).Append(value: LineEnd);
        text.Append(value: "From: ").Append(value: OneLine(value: message.SenderName));
        text.Append(value: " <").Append(value: OneLine(value: message.SenderAddress)).Append(value: '>');
        text.Append(value: LineEnd);
        text.Append(value: "Subject: ").Append(value: OneLine(value: message.Subject)).Append(value: LineEnd);
        text.Append(value: "Language: ").Append(value: OneLine(value: message.Language)).Append(value: LineEnd);
        text.Append(value: LineEnd);
        text.Append(value: message.Body);
        return text.ToString();
    }

    private static string OneLine(string value)
    {
        return value.Replace(oldChar: '\r', newChar: Space).Replace(oldChar: '\n', newChar: Space);
    }

    private string NewFileName()
    {
        string time = _timeProvider.GetUtcNow().ToUniversalTime().ToString(
                format: FileTimeFormat,
                formatProvider: CultureInfo.InvariantCulture);
        string id = Guid.NewGuid().ToString(format: "N", provider: CultureInfo.InvariantCulture);
        return $"{time}-{id}{FileExtension}";
    }
}
