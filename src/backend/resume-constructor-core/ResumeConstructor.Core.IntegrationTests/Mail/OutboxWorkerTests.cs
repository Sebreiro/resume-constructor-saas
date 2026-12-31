using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Integration.Abstractions.Mail;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Mail;

/// <summary>
/// Proofs of the mail worker on the real host: a queued e-mail leaves through the mail port as one caught file,
/// in the language of its queue row, with links that start with the public address of the settings and carry the
/// account id and the token in the fragment; a sent row is deleted; nothing secret is logged; and a pass or a
/// send that fails is a warning that does not stop the worker. Every host of the class sets the poll time of
/// the worker to 100 ms, because an e-mail leaves by time only; the one test of the default keeps the hour of
/// every other test host. No test asserts on a queue row while the worker may still hold it.
/// </summary>
public sealed class OutboxWorkerTests
{
    /// <summary>
    /// After a sign-up the worker sends the verification e-mail: to the address of the account, from the sender
    /// of the settings, with the English subject and the language <c>en</c>, and with exactly one link, which
    /// starts with the public address and the verification page, holds the id of the account and ends with a
    /// token of letters, digits, hyphens and underscores.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignUp_NewAccount_SendsTheVerificationMail()
    {
        await using var sharedFactory = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();

        await TestAccounts.SignUpAsync(client: client, email: Email);
        CaughtMail.Message mail = await WaitForNewestMailAsync(folder: sharedFactory.MailFolder);

        Guid accountId = await AccountIdAsync(services: factory.Services);
        mail.Recipient.ShouldBe(expected: Email);
        mail.SenderName.ShouldBe(expected: SenderName);
        mail.SenderAddress.ShouldBe(expected: SenderAddress);
        mail.Subject.ShouldBe(expected: EnglishVerifySubject);
        mail.Language.ShouldBe(expected: English);
        string link = LinksOf(body: mail.Body).ShouldHaveSingleItem();
        ShouldBeTokenLink(link: link, page: VerifyEmailPage, accountId: accountId);
    }

    /// <summary>An account that signed up in Spanish gets the Spanish subject and body.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignUp_InSpanish_SendsTheSpanishText()
    {
        await using var sharedFactory = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();

        await SignUpInAsync(client: client, language: Spanish);
        CaughtMail.Message mail = await WaitForNewestMailAsync(folder: sharedFactory.MailFolder);

        mail.Language.ShouldBe(expected: Spanish);
        mail.Subject.ShouldBe(expected: SpanishVerifySubject);
        mail.Body.ShouldStartWith(expected: SpanishVerifyStart, caseSensitivity: Case.Sensitive);
        LinksOf(body: mail.Body).ShouldHaveSingleItem()
                .ShouldStartWith(expected: VerifyLinkStart, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// An account whose language has no e-mail texts gets the English e-mail, and the e-mail says it is English.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignUp_LanguageWithoutTexts_SendsTheEnglishText()
    {
        await using var sharedFactory = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();

        await SignUpInAsync(client: client, language: French);
        CaughtMail.Message mail = await WaitForNewestMailAsync(folder: sharedFactory.MailFolder);

        mail.Language.ShouldBe(expected: English);
        mail.Subject.ShouldBe(expected: EnglishVerifySubject);
        mail.Body.ShouldStartWith(expected: EnglishVerifyStart, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A queued e-mail of the kind that sets a new password is sent with one link to the reset page, with the id
    /// of the account and a token in its fragment.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task QueuedRow_ResetPassword_SendsALinkToTheResetPage()
    {
        await using var sharedFactory = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        Guid accountId = await AccountIdAsync(services: factory.Services);

        await QueueAsync(services: factory.Services, accountId: accountId, kind: MailKind.ResetPassword);
        CaughtMail.Message mail = await WaitForMailAsync(
                folder: sharedFactory.MailFolder,
                subject: EnglishResetSubject);

        mail.Recipient.ShouldBe(expected: Email);
        string link = LinksOf(body: mail.Body).ShouldHaveSingleItem();
        ShouldBeTokenLink(link: link, page: ResetPasswordPage, accountId: accountId);
    }

    /// <summary>
    /// A queued e-mail of the kind that tells of an existing account is sent with the link to the sign-in page
    /// and the link to the forgot-password page, and with no token and no fragment.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task QueuedRow_AccountExists_SendsTheNoticeWithoutAToken()
    {
        await using var sharedFactory = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        Guid accountId = await AccountIdAsync(services: factory.Services);

        await QueueAsync(services: factory.Services, accountId: accountId, kind: MailKind.AccountExists);
        CaughtMail.Message mail = await WaitForMailAsync(
                folder: sharedFactory.MailFolder,
                subject: EnglishAccountExistsSubject);

        string[] expectedLinks = [$"{PublicAddress}/sign-in", $"{PublicAddress}/forgot-password"];
        LinksOf(body: mail.Body).ShouldBe(expected: expectedLinks);
        mail.Body.ShouldNotContain(expected: "token=", caseSensitivity: Case.Insensitive);
        mail.Body.ShouldNotContain(expected: "#", caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// After the e-mail was caught, the worker deletes its queue row: asked every 50 ms, within five seconds no
    /// queue row of the account is left.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SentRow_AfterTheMail_IsDeleted()
    {
        await using var sharedFactory = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();

        await TestAccounts.SignUpAsync(client: client, email: Email);
        _ = await WaitForNewestMailAsync(folder: sharedFactory.MailFolder);

        Guid accountId = await AccountIdAsync(services: factory.Services);
        int rowsLeft = await WaitForNoRowAsync(services: factory.Services, accountId: accountId);
        rowsLeft.ShouldBe(expected: 0);
        CaughtMail.ReadAll(folder: sharedFactory.MailFolder).ShouldHaveSingleItem();
    }

    /// <summary>
    /// On a host with the poll time of every other test host, one hour, the worker runs no pass: half a second
    /// after an e-mail was queued through the account port, its row is still stored and pending, was never
    /// taken, and the mail folder holds no file. Tests that assert on stored queue rows rely on this.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DefaultTestHost_QueuedRow_StaysStored()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);

        await QueueAsync(services: factory.Services, accountId: accountId, kind: MailKind.VerifyEmail);
        await Task.Delay(delay: _defaultHostWait, cancellationToken: TestContext.Current.CancellationToken);

        OutboxMessage row = (await RowsAsync(services: factory.Services, accountId: accountId))
                .ShouldHaveSingleItem();
        row.State.ShouldBe(expected: OutboxState.Pending);
        row.Attempts.ShouldBe(expected: 0);
        row.TakenAt.ShouldBeNull();
        CaughtMail.ReadAll(folder: factory.MailFolder).ShouldBeEmpty();
    }

    /// <summary>
    /// A sign-up request that names another host, in its <c>Host</c> header and in a forwarded-host header, still
    /// gets an e-mail whose link starts with the public address of the settings, and the e-mail nowhere holds
    /// the other host.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignUp_RequestWithAnotherHostHeader_StillLinksToThePublicAddress()
    {
        await using var sharedFactory = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSignUp)
        {
            Content = JsonContent.Create(inputValue: TestAccounts.ValidSignUp(email: Email)),
        };
        request.Headers.Host = OtherHost;
        request.Headers.Add(name: "X-Forwarded-Host", value: OtherHost);

        using HttpResponseMessage response = await client.SendAsync(
                request: request,
                cancellationToken: TestContext.Current.CancellationToken);
        CaughtMail.Message mail = await WaitForNewestMailAsync(folder: sharedFactory.MailFolder);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        LinksOf(body: mail.Body).ShouldHaveSingleItem()
                .ShouldStartWith(expected: VerifyLinkStart, caseSensitivity: Case.Sensitive);
        mail.Body.ShouldNotContain(expected: OtherHost, caseSensitivity: Case.Insensitive);
    }

    /// <summary>
    /// Read as an address, the link of the verification e-mail and the link of the reset e-mail hold the id of
    /// the account and the token in the fragment only: the path is the page, there is no query, and neither the
    /// path nor the query holds the id or the token.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Link_AnyKind_KeepsTheTokenOutOfPathAndQuery()
    {
        await using var sharedFactory = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        Guid accountId = await AccountIdAsync(services: factory.Services);

        CaughtMail.Message verification = await WaitForMailAsync(
                folder: sharedFactory.MailFolder,
                subject: EnglishVerifySubject);
        await QueueAsync(services: factory.Services, accountId: accountId, kind: MailKind.ResetPassword);
        CaughtMail.Message reset = await WaitForMailAsync(
                folder: sharedFactory.MailFolder,
                subject: EnglishResetSubject);

        ShouldKeepTheTokenInTheFragment(
                link: LinksOf(body: verification.Body).ShouldHaveSingleItem(),
                page: VerifyEmailPage,
                accountId: accountId);
        ShouldKeepTheTokenInTheFragment(
                link: LinksOf(body: reset.Body).ShouldHaveSingleItem(),
                page: ResetPasswordPage,
                accountId: accountId);
    }

    /// <summary>
    /// After the worker sent an e-mail and deleted its row, the layer wrote one entry with the event id 3002, at
    /// information level, with the id of the row and the kind of the e-mail. No entry of the host, of any
    /// logger, holds the recipient, the text <c>token=</c>, the token itself or the public address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Worker_AfterSending_LoggedNoAddressTokenOrLink()
    {
        using var logs = new CapturedLogs();
        using var texts = new LogTexts();
        await using ResumeApiFactory sharedFactory = FactoryWith(logs: logs, texts: texts);
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();

        await TestAccounts.SignUpAsync(client: client, email: Email);
        CaughtMail.Message mail = await WaitForNewestMailAsync(folder: sharedFactory.MailFolder);
        Guid accountId = await AccountIdAsync(services: factory.Services);
        int rowsLeft = await WaitForNoRowAsync(services: factory.Services, accountId: accountId);

        rowsLeft.ShouldBe(expected: 0);
        CapturedLogEntry entry = EntriesOf(logs: logs, eventId: MailHandedOverEventId).ShouldHaveSingleItem();
        entry.Level.ShouldBe(expected: LogLevel.Information);
        entry.Value(name: "Kind").ShouldBe(expected: nameof(MailKind.VerifyEmail));
        Guid.TryParse(input: entry.Value(name: "MessageId"), result: out Guid _).ShouldBeTrue();
        string link = LinksOf(body: mail.Body).ShouldHaveSingleItem();
        string[] secrets = [Email, TokenMark, TokenOf(link: link), PublicAddress];
        ShouldHoldNoneOf(texts: texts, secrets: secrets);
    }

    /// <summary>
    /// A pass that fails, here because the queue port throws, is one warning with the event id 3000, and the
    /// worker goes on: a second pass fails and is logged too, and the host still answers a request.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Worker_PassThatFails_LogsAWarningAndGoesOn()
    {
        using var logs = new CapturedLogs();
        await using var sharedFactory = new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            services.AddSingleton<IOutboxStore, BrokenOutboxStore>();
        });
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();

        IReadOnlyList<CapturedLogEntry> entries = await WaitForEntriesAsync(
                logs: logs,
                eventId: PassFailedEventId,
                count: 2);
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: TestContext.Current.CancellationToken);

        entries.Count.ShouldBeGreaterThanOrEqualTo(expected: 2);
        entries.ShouldAllBe(elementPredicate: entry => entry.Level == LogLevel.Warning);
        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A send that fails is one warning with the event id 3001, with the id of the row, the kind of the e-mail
    /// and the type of the failure, and without the text of the failure, which here holds the recipient: no
    /// entry of the host holds the recipient. The row is pending again after its one attempt, and no e-mail is caught.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Worker_SendThatFails_LogsAWarningAndMakesTheRowPending()
    {
        using var logs = new CapturedLogs();
        using var texts = new LogTexts();
        await using ResumeApiFactory sharedFactory = FactoryWith(
                logs: logs,
                texts: texts,
                moreServices: services => services.AddSingleton<IMailSender, FailingMailSender>());
        await using WebApplicationFactory<Program> factory = WithFastWorker(sharedFactory: sharedFactory);
        using HttpClient client = factory.CreateClient();

        await TestAccounts.SignUpAsync(client: client, email: Email);
        IReadOnlyList<CapturedLogEntry> entries = await WaitForEntriesAsync(
                logs: logs,
                eventId: SendFailedEventId,
                count: 1);

        Guid accountId = await AccountIdAsync(services: factory.Services);
        OutboxMessage row = (await RowsAsync(services: factory.Services, accountId: accountId))
                .ShouldHaveSingleItem();
        row.State.ShouldBe(expected: OutboxState.Pending);
        row.TakenAt.ShouldBeNull();
        row.Attempts.ShouldBe(expected: 1);
        CapturedLogEntry entry = entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(expected: LogLevel.Warning);
        entry.Value(name: "MessageId").ShouldBe(expected: row.Id.ToString());
        entry.Value(name: "Kind").ShouldBe(expected: nameof(MailKind.VerifyEmail));
        entry.Value(name: "FailureType").ShouldBe(expected: typeof(InvalidOperationException).FullName);
        string[] secrets = [Email, TokenMark, PublicAddress];
        ShouldHoldNoneOf(texts: texts, secrets: secrets);
        CaughtMail.ReadAll(folder: sharedFactory.MailFolder).ShouldBeEmpty();
    }

    private const string PollIntervalKey = "Mail:PollInterval";
    private const string ShortPollInterval = "00:00:00.100";
    private const string ApplicationNamespace = "ResumeConstructor.Core.Application";
    private const int PassFailedEventId = 3000;
    private const int SendFailedEventId = 3001;
    private const int MailHandedOverEventId = 3002;
    private const int MailWaitSeconds = 10;
    private const int RowWaitSeconds = 5;

    private const string Email = "ada.lovelace@example.test";
    private const string SenderName = "Resume Constructor";
    private const string SenderAddress = "no-reply@app.test";
    private const string PublicAddress = "https://app.test";
    private const string OtherHost = "evil.example";
    private const string VerifyEmailPage = "verify-email";
    private const string ResetPasswordPage = "reset-password";
    private const string VerifyLinkStart = PublicAddress + "/" + VerifyEmailPage + "#id=";
    private const string TokenMark = "&token=";

    private const string English = "en";
    private const string Spanish = "es";
    private const string French = "fr";
    private const string EnglishVerifySubject = "Verify your e-mail address";
    private const string EnglishVerifyStart = "Open this link to verify the e-mail address";
    private const string EnglishResetSubject = "Set a new password";
    private const string EnglishAccountExistsSubject = "You already have an account";
    private const string SpanishVerifySubject = "Verifica tu correo electrónico";
    private const string SpanishVerifyStart = "Abre este enlace para verificar el correo electrónico";

    private static readonly TimeSpan _pollDelay = TimeSpan.FromMilliseconds(milliseconds: 50);
    private static readonly TimeSpan _defaultHostWait = TimeSpan.FromMilliseconds(milliseconds: 500);

    private static WebApplicationFactory<Program> WithFastWorker(ResumeApiFactory sharedFactory)
    {
        return sharedFactory.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: PollIntervalKey, value: ShortPollInterval);
            builder.UseSetting(key: "Documents:TermsVersion", value: TestAccounts.DocumentVersion);
            builder.UseSetting(key: "Documents:PrivacyVersion", value: TestAccounts.DocumentVersion);
        });
    }

    private static ResumeApiFactory FactoryWith(
            CapturedLogs logs,
            LogTexts texts,
            Action<IServiceCollection>? moreServices = null)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            services.AddSingleton<ILoggerProvider>(implementationInstance: texts);
            moreServices?.Invoke(obj: services);
        });
    }

    private static async Task SignUpInAsync(HttpClient client, string language)
    {
        var request = new SignUpRequestDto(
                email: Email,
                password: TestAccounts.Password,
                acceptsDocuments: true,
                termsVersion: TestAccounts.DocumentVersion,
                privacyVersion: TestAccounts.DocumentVersion,
                language: language);
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignUp,
                value: request,
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    private static async Task<Guid> AccountIdAsync(IServiceProvider services)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        AccountDto? account = await store.FindByEmailAsync(
                email: Email,
                cancellationToken: TestContext.Current.CancellationToken);
        account.ShouldNotBeNull();
        return account.Id;
    }

    private static async Task QueueAsync(IServiceProvider services, Guid accountId, MailKind kind)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        bool isQueued = await store.QueueMailAsync(
                accountId: accountId,
                kind: kind,
                minimumInterval: TimeSpan.Zero,
                cancellationToken: TestContext.Current.CancellationToken);
        isQueued.ShouldBeTrue();
    }

    private static async Task<OutboxMessage[]> RowsAsync(IServiceProvider services, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return await context.Set<OutboxMessage>()
                .AsNoTracking()
                .Where(predicate: message => message.AccountId == accountId)
                .ToArrayAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task<int> WaitForNoRowAsync(IServiceProvider services, Guid accountId)
    {
        using CancellationTokenSource bound = BoundedBy(seconds: RowWaitSeconds);
        int rowsLeft = (await RowsAsync(services: services, accountId: accountId)).Length;
        while (rowsLeft > 0 && !bound.IsCancellationRequested)
        {
            await Task.Delay(delay: _pollDelay, cancellationToken: TestContext.Current.CancellationToken);
            rowsLeft = (await RowsAsync(services: services, accountId: accountId)).Length;
        }

        return rowsLeft;
    }

    private static async Task<CaughtMail.Message> WaitForNewestMailAsync(string folder)
    {
        using CancellationTokenSource bound = BoundedBy(seconds: MailWaitSeconds);
        return await CaughtMail.WaitForAsync(folder: folder, recipient: Email, cancellationToken: bound.Token);
    }

    private static async Task<CaughtMail.Message> WaitForMailAsync(string folder, string subject)
    {
        using CancellationTokenSource bound = BoundedBy(seconds: MailWaitSeconds);
        while (true)
        {
            CaughtMail.Message newest = await CaughtMail.WaitForAsync(
                    folder: folder,
                    recipient: Email,
                    cancellationToken: bound.Token);
            if (string.Equals(a: newest.Subject, b: subject, comparisonType: StringComparison.Ordinal))
            {
                return newest;
            }

            if (bound.IsCancellationRequested)
            {
                throw new TimeoutException(
                        message: $"No e-mail with the subject '{subject}' was caught in the folder {folder}.");
            }

            await Task.Delay(delay: _pollDelay, cancellationToken: TestContext.Current.CancellationToken);
        }
    }

    private static async Task<IReadOnlyList<CapturedLogEntry>> WaitForEntriesAsync(
            CapturedLogs logs,
            int eventId,
            int count)
    {
        using CancellationTokenSource bound = BoundedBy(seconds: MailWaitSeconds);
        IReadOnlyList<CapturedLogEntry> entries = EntriesOf(logs: logs, eventId: eventId);
        while (entries.Count < count && !bound.IsCancellationRequested)
        {
            await Task.Delay(delay: _pollDelay, cancellationToken: TestContext.Current.CancellationToken);
            entries = EntriesOf(logs: logs, eventId: eventId);
        }

        return entries;
    }

    private static CancellationTokenSource BoundedBy(int seconds)
    {
        var bound = CancellationTokenSource.CreateLinkedTokenSource(token: TestContext.Current.CancellationToken);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: seconds));
        return bound;
    }

    private static IReadOnlyList<CapturedLogEntry> EntriesOf(CapturedLogs logs, int eventId)
    {
        return
        [
            .. logs.InNamespace(rootNamespace: ApplicationNamespace)
                    .Where(predicate: entry => entry.EventId == eventId),
        ];
    }

    private static string[] LinksOf(string body)
    {
        return
        [
            .. body.Split(separator: '\n')
                    .Where(predicate: line => line.Contains(value: "://", comparisonType: StringComparison.Ordinal)),
        ];
    }

    private static string TokenOf(string link)
    {
        int mark = link.IndexOf(value: TokenMark, comparisonType: StringComparison.Ordinal);
        mark.ShouldBeGreaterThan(expected: 0);
        return link[(mark + TokenMark.Length)..];
    }

    private static void ShouldBeTokenLink(string link, string page, Guid accountId)
    {
        string start = $"{PublicAddress}/{page}#id={accountId}{TokenMark}";
        link.ShouldStartWith(expected: start, caseSensitivity: Case.Sensitive);
        string token = link[start.Length..];
        token.ShouldNotBeEmpty();
        token.ShouldAllBe(elementPredicate: character =>
                char.IsAsciiLetterOrDigit(c: character) || character == '-' || character == '_');
    }

    private static void ShouldKeepTheTokenInTheFragment(string link, string page, Guid accountId)
    {
        string id = accountId.ToString();
        string token = TokenOf(link: link);
        var address = new Uri(uriString: link);
        token.ShouldNotBeEmpty();
        address.AbsolutePath.ShouldBe(expected: $"/{page}");
        address.Query.ShouldBeEmpty();
        address.PathAndQuery.ShouldNotContain(expected: id, caseSensitivity: Case.Insensitive);
        address.PathAndQuery.ShouldNotContain(expected: token, caseSensitivity: Case.Sensitive);
        address.Fragment.ShouldBe(expected: $"#id={id}{TokenMark}{token}");
    }

    private static void ShouldHoldNoneOf(LogTexts texts, string[] secrets)
    {
        IReadOnlyList<string> all = texts.All();
        all.ShouldNotBeEmpty();
        foreach (string text in all)
        {
            foreach (string secret in secrets)
            {
                text.ShouldNotContain(expected: secret, caseSensitivity: Case.Insensitive);
            }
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

    private sealed class BrokenOutboxStore : IOutboxStore
    {
        public Task<IReadOnlyList<OutboxMessageDto>> FindDueAsync(
                DateTimeOffset now,
                int count,
                CancellationToken cancellationToken)
        {
            throw Broken();
        }

        public Task<bool> TryTakeAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken)
        {
            throw Broken();
        }

        public Task<int> ReleaseExpiredAsync(DateTimeOffset takenAtOrBefore, CancellationToken cancellationToken)
        {
            throw Broken();
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            throw Broken();
        }

        public Task RescheduleAsync(Guid id, DateTimeOffset dueAt, CancellationToken cancellationToken)
        {
            throw Broken();
        }

        public Task ParkAsync(Guid id, CancellationToken cancellationToken)
        {
            throw Broken();
        }

        private static InvalidOperationException Broken()
        {
            return new InvalidOperationException(message: "The queue of this test cannot be read.");
        }
    }

    private sealed class FailingMailSender : IMailSender
    {
        public Task SendAsync(MailMessageDto message, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException(message: $"The mailbox {message.Recipient} of this test is closed.");
        }
    }
}
