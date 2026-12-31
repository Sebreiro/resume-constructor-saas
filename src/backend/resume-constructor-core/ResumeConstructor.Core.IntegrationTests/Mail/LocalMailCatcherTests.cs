using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.Integration.Abstractions.Mail;
using ResumeConstructor.Core.Integration.MailCatcher;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Mail;

/// <summary>
/// Proofs of the local mail catcher on the real host: an e-mail sent through the mail port is one whole UTF-8
/// file in the mail folder of the host, with four header lines, an empty line and the body; a line break in a
/// header value never starts a header line; the log names the file and nothing of the e-mail; and a host starts
/// with the catcher only when its settings name the catcher and its folder.
/// </summary>
public sealed class LocalMailCatcherTests
{
    /// <summary>
    /// One e-mail is one file with the extension <c>.txt</c> in the mail folder of the host: the four header
    /// lines, each ended by a line feed, an empty line and the body. The helper reads back the six values that
    /// were sent.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SendAsync_OneMessage_WritesOneFileWithTheHeadersAndTheBody()
    {
        await using var factory = new ResumeApiFactory();
        IMailSender sender = factory.Services.GetRequiredService<IMailSender>();
        MailMessageDto message = NewMessage();

        await sender.SendAsync(message: message, cancellationToken: TestContext.Current.CancellationToken);

        string file = Directory.GetFiles(path: factory.MailFolder).ShouldHaveSingleItem();
        Path.GetExtension(path: file).ShouldBe(expected: ".txt");
        string text = await ReadRawAsync(file: file);
        text.ShouldBe(expected: EnglishHeaders + Body);
        CaughtMail.Message caught = await WaitForMailAsync(folder: factory.MailFolder);
        caught.ShouldBe(expected: Caught(message: message));
    }

    /// <summary>
    /// A subject and a body with letters outside ASCII are written as UTF-8 without a byte order mark and are
    /// read back unchanged.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SendAsync_TextOutsideAscii_IsReadBackUnchanged()
    {
        await using var factory = new ResumeApiFactory();
        IMailSender sender = factory.Services.GetRequiredService<IMailSender>();
        MailMessageDto message = NewMessage(subject: SpanishSubject, language: Spanish, body: SpanishBody);

        await sender.SendAsync(message: message, cancellationToken: TestContext.Current.CancellationToken);

        string file = Directory.GetFiles(path: factory.MailFolder).ShouldHaveSingleItem();
        string text = await ReadRawAsync(file: file);
        text.ShouldBe(expected: SpanishHeaders + SpanishBody);
        CaughtMail.Message caught = CaughtMail.ReadAll(folder: factory.MailFolder).ShouldHaveSingleItem();
        caught.ShouldBe(expected: Caught(message: message));
    }

    /// <summary>
    /// The name of a file starts with the time of the host's clock, down to its smallest step, so two e-mails
    /// sent one step apart are read in the order they were sent.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SendAsync_TwoMessages_AreReadInSendingOrder()
    {
        var clock = new TestClock(now: _clockTime);
        await using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        IMailSender sender = factory.Services.GetRequiredService<IMailSender>();

        await sender.SendAsync(
                message: NewMessage(subject: "First"),
                cancellationToken: TestContext.Current.CancellationToken);
        clock.Advance(by: TimeSpan.FromTicks(value: 1));
        await sender.SendAsync(
                message: NewMessage(subject: "Second"),
                cancellationToken: TestContext.Current.CancellationToken);

        IReadOnlyList<CaughtMail.Message> caught = CaughtMail.ReadAll(folder: factory.MailFolder);
        caught.Select(selector: mail => mail.Subject).ShouldBe(expected: ["First", "Second"]);
        string[] names = FileNames(folder: factory.MailFolder);
        names.Length.ShouldBe(expected: 2);
        names[0].ShouldStartWith(expected: FirstFileTime, caseSensitivity: Case.Sensitive);
        names[1].ShouldStartWith(expected: SecondFileTime, caseSensitivity: Case.Sensitive);
    }

    /// <summary>The catcher makes its folder, and the folders above it, when they are missing.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SendAsync_MissingFolder_MakesTheFolder()
    {
        await using var sharedFactory = new ResumeApiFactory();
        string folder = Path.Combine(path1: sharedFactory.MailFolder, path2: "missing", path3: "deeper");
        await using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: FolderKey, value: folder));
        IMailSender sender = factory.Services.GetRequiredService<IMailSender>();
        Directory.Exists(path: folder).ShouldBeFalse();

        await sender.SendAsync(message: NewMessage(), cancellationToken: TestContext.Current.CancellationToken);

        Directory.Exists(path: folder).ShouldBeTrue();
        Directory.GetFiles(path: folder).ShouldHaveSingleItem();
    }

    /// <summary>
    /// After a send the folder holds the file of the e-mail and no file that ends in <c>.part</c>: the name the
    /// catcher writes under is gone when the file has its final name.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SendAsync_AnyMessage_LeavesNoPartFile()
    {
        await using var factory = new ResumeApiFactory();
        IMailSender sender = factory.Services.GetRequiredService<IMailSender>();

        await sender.SendAsync(message: NewMessage(), cancellationToken: TestContext.Current.CancellationToken);

        string[] names = FileNames(folder: factory.MailFolder);
        names.ShouldHaveSingleItem().ShouldEndWith(expected: ".txt", caseSensitivity: Case.Sensitive);
        names.ShouldAllBe(elementPredicate: name => !name.Contains(
                value: ".part",
                comparisonType: StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// A carriage return and a line feed inside a header value, followed by text that looks like a header line,
    /// never start a line of their own. The file itself, not what the helper makes of it, still has exactly four
    /// lines before the first empty line, they start with the four header names in their order, the line of the
    /// changed value holds a space in place of each of the two characters, and the body is unchanged.
    /// </summary>
    /// <param name="value">The name of the value of the e-mail that holds the line break.</param>
    /// <param name="expectedLine">The header line of that value as the file must hold it.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Recipient", "To: reader@example.test  To: other@example.test")]
    [InlineData("SenderName", "From: Resume Constructor  To: other@example.test <no-reply@app.test>")]
    [InlineData("SenderAddress", "From: Resume Constructor <no-reply@app.test  To: other@example.test>")]
    [InlineData("Subject", "Subject: Verify your address  To: other@example.test")]
    [InlineData("Language", "Language: en  To: other@example.test")]
    public async Task SendAsync_HeaderValueWithLineBreak_WritesOneHeaderLine(string value, string expectedLine)
    {
        await using var factory = new ResumeApiFactory();
        IMailSender sender = factory.Services.GetRequiredService<IMailSender>();

        await sender.SendAsync(
                message: MessageWithLineBreakIn(value: value),
                cancellationToken: TestContext.Current.CancellationToken);

        string file = Directory.GetFiles(path: factory.MailFolder).ShouldHaveSingleItem();
        string text = await ReadRawAsync(file: file);
        string[] lines = text.Split(separator: '\n');
        Array.IndexOf(array: lines, value: string.Empty).ShouldBe(expected: HeaderLineCount);
        lines[0].ShouldStartWith(expected: "To: ", caseSensitivity: Case.Sensitive);
        lines[1].ShouldStartWith(expected: "From: ", caseSensitivity: Case.Sensitive);
        lines[2].ShouldStartWith(expected: "Subject: ", caseSensitivity: Case.Sensitive);
        lines[3].ShouldStartWith(expected: "Language: ", caseSensitivity: Case.Sensitive);
        lines[..HeaderLineCount].ShouldContain(elementPredicate: line => string.Equals(
                a: line,
                b: expectedLine,
                comparisonType: StringComparison.Ordinal));
        lines[..HeaderLineCount].ShouldAllBe(elementPredicate: line => !line.Contains(value: '\r'));
        text.ShouldEndWith(expected: "\n\n" + BodyWithLineBreaks, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A send writes one log entry of the catcher, at information level, with the event id 5000 and the name of
    /// the file. No log entry of the host, of any logger, holds the recipient, the subject, the body or the link
    /// of the e-mail.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SendAsync_AnyMessage_LogsTheFileNameAndNoAddress()
    {
        using var logs = new CapturedLogs();
        using var texts = new LogTexts();
        await using var factory = new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            services.AddSingleton<ILoggerProvider>(implementationInstance: texts);
        });
        IMailSender sender = factory.Services.GetRequiredService<IMailSender>();
        MailMessageDto message = NewMessage();

        await sender.SendAsync(message: message, cancellationToken: TestContext.Current.CancellationToken);

        CapturedLogEntry entry = logs.InNamespace(rootNamespace: CatcherNamespace).ShouldHaveSingleItem();
        entry.Category.ShouldBe(expected: typeof(LocalMailCatcher).FullName);
        entry.Level.ShouldBe(expected: LogLevel.Information);
        entry.EventId.ShouldBe(expected: MailWrittenEventId);
        entry.Value(name: "FileName").ShouldBe(expected: FileNames(folder: factory.MailFolder).ShouldHaveSingleItem());
        ShouldHoldNothingOf(texts: texts, message: message);
    }

    /// <summary>
    /// A host whose mail folder lies under a file cannot make the folder: the send fails with the error of the
    /// file system, nothing is written, and no log entry of the host holds anything of the e-mail.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SendAsync_FolderCannotBeMade_ThrowsAndWritesNothing()
    {
        using var texts = new LogTexts();
        await using var sharedFactory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: texts));
        string blocker = Path.Combine(path1: TempFolderOf(factory: sharedFactory), path2: "not-a-folder");
        await File.WriteAllTextAsync(
                path: blocker,
                contents: "a file where the mail folder should be",
                cancellationToken: TestContext.Current.CancellationToken);
        string folder = Path.Combine(path1: blocker, path2: "mail");
        await using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: FolderKey, value: folder));
        IMailSender sender = factory.Services.GetRequiredService<IMailSender>();
        MailMessageDto message = NewMessage();

        await Should.ThrowAsync<IOException>(actual: () => sender.SendAsync(
                message: message,
                cancellationToken: TestContext.Current.CancellationToken));

        File.Exists(path: blocker).ShouldBeTrue();
        Directory.Exists(path: folder).ShouldBeFalse();
        CaughtMail.ReadAll(folder: folder).ShouldBeEmpty();
        ShouldHoldNothingOf(texts: texts, message: message);
    }

    /// <summary>
    /// A host in the Production environment whose setting <c>Mail:Adapter</c> does not name the local catcher
    /// does not start, and the error names that setting and not the folder, which is given.
    /// </summary>
    /// <param name="adapter">The value of the setting: blank, or the name of another adapter.</param>
    [Theory]
    [InlineData("")]
    [InlineData("Smtp")]
    public void CreateClient_AdapterNotNamed_FailsAndNamesTheSetting(string adapter)
    {
        using var sharedFactory = new ResumeApiFactory(environment: Environments.Production);
        using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: AdapterKey, value: adapter));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Message.ShouldContain(expected: AdapterKey, caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: FolderKey, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host whose setting <c>MailCatcher:Folder</c> is empty or only white space does not start, and the error
    /// names that setting and not the adapter, which is named.
    /// </summary>
    /// <param name="folder">The value of the setting.</param>
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void CreateClient_BlankFolder_FailsAndNamesTheSetting(string folder)
    {
        using var sharedFactory = new ResumeApiFactory();
        using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: FolderKey, value: folder));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Message.ShouldContain(expected: FolderKey, caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: AdapterKey, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host in the Production environment that names the local catcher starts, and its mail port is the
    /// catcher.
    /// </summary>
    [Fact]
    public void CreateClient_AdapterNamedInProduction_Starts()
    {
        using var factory = new ResumeApiFactory(environment: Environments.Production);

        using HttpClient client = factory.CreateClient();

        factory.Services.GetRequiredService<IMailSender>().ShouldBeOfType<LocalMailCatcher>();
    }

    private const string AdapterKey = "Mail:Adapter";
    private const string FolderKey = "MailCatcher:Folder";
    private const string CatcherNamespace = "ResumeConstructor.Core.Integration.MailCatcher";
    private const int MailWrittenEventId = 5000;
    private const int HeaderLineCount = 4;
    private const int WaitSeconds = 10;

    private const string Recipient = "reader@example.test";
    private const string SenderName = "Resume Constructor";
    private const string SenderAddress = "no-reply@app.test";
    private const string Subject = "Verify your address";
    private const string English = "en";
    private const string Link = "http://app.test/verify-email#id=0193a1b2&token=the-token-of-this-test";
    private const string Body = "Hello,\n\nopen this link to verify your address:\n" + Link + "\n";
    private const string EnglishHeaders =
            "To: reader@example.test\nFrom: Resume Constructor <no-reply@app.test>\n"
                    + "Subject: Verify your address\nLanguage: en\n\n";

    private const string Spanish = "es";
    private const string SpanishSubject = "Restablece tu contraseña";
    private const string SpanishBody =
            "Hola, José:\n\n¿Olvidaste tu contraseña? Abre este enlace, que vale una hora.\n"
                    + "¡Hasta pronto, señor Ñandú!";
    private const string SpanishHeaders =
            "To: reader@example.test\nFrom: Resume Constructor <no-reply@app.test>\n"
                    + "Subject: Restablece tu contraseña\nLanguage: es\n\n";

    private const string InjectedHeader = "\r\nTo: other@example.test";
    private const string BodyWithLineBreaks = "First line\r\nSecond line\n\nTo: body@example.test\n";

    private const string FirstFileTime = "20270203T0405067890000-";
    private const string SecondFileTime = "20270203T0405067890001-";

    private static readonly DateTimeOffset _clockTime = new(
            year: 2027,
            month: 2,
            day: 3,
            hour: 4,
            minute: 5,
            second: 6,
            millisecond: 789,
            offset: TimeSpan.Zero);

    private static readonly UTF8Encoding _strictUtf8 = new(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true);

    private static MailMessageDto NewMessage(
            string subject = Subject,
            string language = English,
            string body = Body)
    {
        return new MailMessageDto(
                recipient: Recipient,
                senderName: SenderName,
                senderAddress: SenderAddress,
                subject: subject,
                language: language,
                body: body);
    }

    private static MailMessageDto MessageWithLineBreakIn(string value)
    {
        return new MailMessageDto(
                recipient: Broken(text: Recipient, name: nameof(MailMessageDto.Recipient), value: value),
                senderName: Broken(text: SenderName, name: nameof(MailMessageDto.SenderName), value: value),
                senderAddress: Broken(text: SenderAddress, name: nameof(MailMessageDto.SenderAddress), value: value),
                subject: Broken(text: Subject, name: nameof(MailMessageDto.Subject), value: value),
                language: Broken(text: English, name: nameof(MailMessageDto.Language), value: value),
                body: BodyWithLineBreaks);
    }

    private static string Broken(string text, string name, string value)
    {
        return string.Equals(a: name, b: value, comparisonType: StringComparison.Ordinal)
                ? text + InjectedHeader
                : text;
    }

    private static CaughtMail.Message Caught(MailMessageDto message)
    {
        return new CaughtMail.Message(
                recipient: message.Recipient,
                senderName: message.SenderName,
                senderAddress: message.SenderAddress,
                subject: message.Subject,
                language: message.Language,
                body: message.Body);
    }

    private static async Task<CaughtMail.Message> WaitForMailAsync(string folder)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(
                token: TestContext.Current.CancellationToken);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: WaitSeconds));
        return await CaughtMail.WaitForAsync(folder: folder, recipient: Recipient, cancellationToken: bound.Token);
    }

    private static async Task<string> ReadRawAsync(string file)
    {
        byte[] bytes = await File.ReadAllBytesAsync(
                path: file,
                cancellationToken: TestContext.Current.CancellationToken);
        return _strictUtf8.GetString(bytes: bytes);
    }

    private static string[] FileNames(string folder)
    {
        return
        [
            .. Directory.GetFiles(path: folder)
                    .Select(selector: file => Path.GetFileName(path: file))
                    .Order(comparer: StringComparer.Ordinal),
        ];
    }

    private static string TempFolderOf(ResumeApiFactory factory)
    {
        return Path.GetDirectoryName(path: factory.MailFolder)
                ?? throw new InvalidOperationException(message: "The mail folder has no folder above it.");
    }

    private static void ShouldHoldNothingOf(LogTexts texts, MailMessageDto message)
    {
        IReadOnlyList<string> all = texts.All();
        all.ShouldNotBeEmpty();
        foreach (string text in all)
        {
            text.ShouldNotContain(expected: message.Recipient, caseSensitivity: Case.Insensitive);
            text.ShouldNotContain(expected: message.Subject, caseSensitivity: Case.Insensitive);
            text.ShouldNotContain(expected: message.Body, caseSensitivity: Case.Insensitive);
            text.ShouldNotContain(expected: Link, caseSensitivity: Case.Insensitive);
        }
    }

    private sealed class LogTexts : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName)
        {
            return this;
        }

        public void Dispose()
        {
            _texts.Clear();
        }

        public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
        {
            _texts.Enqueue(item: formatter(state, exception));
            if (exception is not null)
            {
                _texts.Enqueue(item: exception.ToString());
            }

            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                foreach (KeyValuePair<string, object?> pair in pairs)
                {
                    _texts.Enqueue(item: Convert.ToString(
                            value: pair.Value,
                            provider: CultureInfo.InvariantCulture) ?? string.Empty);
                }
            }
        }

        internal IReadOnlyList<string> All()
        {
            return [.. _texts];
        }

        private readonly ConcurrentQueue<string> _texts = new();
    }
}
