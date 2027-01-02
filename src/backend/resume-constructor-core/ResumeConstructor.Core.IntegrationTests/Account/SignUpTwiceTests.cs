using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs that an account whose address is not verified cannot be kept by the person who made it, on the routes
/// of the real host, with the e-mails a user gets. Two sign-ups for one address leave no password: the second
/// one removes the password of the first and stores none, and ends the verification link of the first. The
/// reader of the mailbox verifies the address with the newest link and then gets the reset-password e-mail,
/// whose link sets the only password. Every host of these tests has a mail interval of one minute and a clock
/// the test moves, and every test waits for an e-mail before the next request, so the order of the e-mails is
/// the order of the requests.
/// </summary>
public sealed class SignUpTwiceTests
{
    /// <summary>
    /// Two sign-ups for one address with two passwords, the second one mail interval after the first, and then
    /// the verification with the link of the second e-mail, which answers 204: a sign-in with either password
    /// answers 401 with the code <c>InvalidCredentials</c>, the answer of a wrong address or password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignUpTwice_ThenVerify_NeitherPasswordSignsIn()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory shared = CreateFactory(clock: clock);
        await using WebApplicationFactory<Program> host = WithMailInterval(shared: shared);
        using HttpClient client = host.CreateClient();
        await SignUpAsync(client: client, password: FirstPassword);
        _ = await WaitForMailAsync(shared: shared, number: 1);
        clock.Advance(by: _mailInterval);
        await SignUpAsync(client: client, password: SecondPassword);
        MailLink.Target link = MailLink.Parse(body: (await WaitForMailAsync(shared: shared, number: 2)).Body);

        Answer verified = await VerifyAsync(client: client, link: link);
        Answer withFirst = await SignInAsync(client: client, password: FirstPassword);
        Answer withSecond = await SignInAsync(client: client, password: SecondPassword);

        verified.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldBeProblem(answer: withFirst, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        ShouldBeProblem(answer: withSecond, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        StoredAccount account = (await ReadAsync<StoredAccount>(services: host.Services)).ShouldHaveSingleItem();
        account.EmailConfirmed.ShouldBeTrue();
        account.PasswordHash.ShouldBeNull();
    }

    /// <summary>
    /// After a second sign-up, one mail interval after the first, the link of the first verification e-mail
    /// answers 400 with the code <c>LinkInvalid</c> and verifies nothing, and the link of the second e-mail
    /// answers 204.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignUpTwice_EarlierVerificationLink_StopsWorking()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory shared = CreateFactory(clock: clock);
        await using WebApplicationFactory<Program> host = WithMailInterval(shared: shared);
        using HttpClient client = host.CreateClient();
        await SignUpAsync(client: client, password: FirstPassword);
        MailLink.Target earlier = MailLink.Parse(body: (await WaitForMailAsync(shared: shared, number: 1)).Body);
        clock.Advance(by: _mailInterval);
        await SignUpAsync(client: client, password: SecondPassword);
        MailLink.Target newer = MailLink.Parse(body: (await WaitForMailAsync(shared: shared, number: 2)).Body);

        Answer withEarlier = await VerifyAsync(client: client, link: earlier);
        bool verifiedByEarlier = (await ReadAsync<StoredAccount>(services: host.Services)).Single().EmailConfirmed;
        Answer withNewer = await VerifyAsync(client: client, link: newer);

        ShouldBeProblem(answer: withEarlier, statusCode: HttpStatusCode.BadRequest, code: "LinkInvalid");
        verifiedByEarlier.ShouldBeFalse();
        withNewer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        earlier.AccountId.ShouldBe(expected: newer.AccountId);
    }

    /// <summary>
    /// A second sign-up one second after the first, inside the mail interval, answers 204 and queues no second
    /// e-mail, so the mail stamp of the verification e-mail stays at the time of the first sign-up; the link of
    /// the first e-mail is dead all the same, because the security stamp is new. One mail interval later "send
    /// again" queues a verification e-mail, and its link answers 204.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignUpTwice_WithinTheMailInterval_EndsTheEarlierLinkAndAResendAfterTheIntervalWorks()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory shared = CreateFactory(clock: clock);
        await using WebApplicationFactory<Program> host = WithMailInterval(shared: shared);
        using HttpClient client = host.CreateClient();
        await SignUpAsync(client: client, password: FirstPassword);
        MailLink.Target earlier = MailLink.Parse(body: (await WaitForMailAsync(shared: shared, number: 1)).Body);
        clock.Advance(by: _oneSecond);

        Answer second = await PostAsync(
                client: client,
                route: ApiRoutes.AccountSignUp,
                body: SignUpBody(password: SecondPassword));
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: host.Services);
        Answer withEarlier = await VerifyAsync(client: client, link: earlier);
        clock.Advance(by: _mailInterval);
        await ResendAsync(client: client);
        MailLink.Target resent = MailLink.Parse(body: (await WaitForMailAsync(shared: shared, number: 2)).Body);
        Answer withResent = await VerifyAsync(client: client, link: resent);

        second.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        second.Text.ShouldBeEmpty();
        stamps.ShouldHaveSingleItem().LastQueuedAt.ShouldBe(expected: _start);
        ShouldBeProblem(answer: withEarlier, statusCode: HttpStatusCode.BadRequest, code: "LinkInvalid");
        withResent.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        (await ReadAsync<StoredAccount>(services: host.Services)).ShouldHaveSingleItem().EmailConfirmed.ShouldBeTrue();
    }

    /// <summary>
    /// The verification of an account that has no password and no link of Google answers 204 with no body and
    /// queues the reset-password e-mail: the account gets a mail stamp of that kind, and the link of the caught
    /// e-mail sets a password that signs in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostVerifyEmail_AccountWithoutAWayIn_QueuesTheResetPasswordMail()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory shared = CreateFactory(clock: clock);
        await using WebApplicationFactory<Program> host = WithMailInterval(shared: shared);
        using HttpClient client = host.CreateClient();
        MailLink.Target link = await SignUpTwiceAsync(shared: shared, client: client, clock: clock);
        clock.Advance(by: _oneSecond);

        Answer verified = await VerifyAsync(client: client, link: link);
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: host.Services);
        MailLink.Target reset = MailLink.Parse(body: (await WaitForMailAsync(shared: shared, number: 3)).Body);
        Answer passwordSet = await PostAsync(
                client: client,
                route: ApiRoutes.AccountResetPassword,
                body: new ResetPasswordRequestDto(
                        accountId: reset.AccountIdText,
                        token: reset.Token,
                        newPassword: OwnersPassword));
        Answer signedIn = await SignInAsync(client: client, password: OwnersPassword);

        verified.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        verified.Text.ShouldBeEmpty();
        stamps.Single(predicate: stamp => stamp.Kind == MailKind.ResetPassword).LastQueuedAt
                .ShouldBe(expected: clock.GetUtcNow());
        reset.Path.ShouldBe(expected: "/reset-password");
        reset.AccountId.ShouldBe(expected: link.AccountId);
        passwordSet.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        signedIn.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// The verification of an account that has its password queues no reset-password e-mail: after the answer
    /// 204 the account has the one mail stamp of its verification e-mail, and it signs in with its password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostVerifyEmail_AccountWithAPassword_QueuesNoResetMail()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory shared = CreateFactory(clock: clock);
        await using WebApplicationFactory<Program> host = WithMailInterval(shared: shared);
        using HttpClient client = host.CreateClient();
        await SignUpAsync(client: client, password: FirstPassword);
        MailLink.Target link = MailLink.Parse(body: (await WaitForMailAsync(shared: shared, number: 1)).Body);
        clock.Advance(by: _oneSecond);

        Answer verified = await VerifyAsync(client: client, link: link);
        Answer signedIn = await SignInAsync(client: client, password: FirstPassword);

        verified.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        signedIn.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: host.Services);
        stamps.ShouldHaveSingleItem().Kind.ShouldBe(expected: MailKind.VerifyEmail);
    }

    /// <summary>
    /// An account that is verified between the moment a second sign-up reads it and the moment it asks for the
    /// restart is treated as a verified one. A stand-in around the restart port of the host verifies the address
    /// through the link port just before the restart is asked for. The second sign-up answers 204, the account
    /// keeps its password hash and its security stamp, and its owner gets "you already have an account".
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_AccountVerifiedWhileItSignsUpAgain_ChangesNothingAndQueuesTheAccountExistsMail()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock, testServices: VerifyBeforeARestart);
        using HttpClient client = factory.CreateClient();
        await SignUpAsync(client: client, password: FirstPassword);
        StoredAccount before = (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
        clock.Advance(by: _oneSecond);

        Answer second = await PostAsync(
                client: client,
                route: ApiRoutes.AccountSignUp,
                body: SignUpBody(password: SecondPassword));

        second.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount after = (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
        before.EmailConfirmed.ShouldBeFalse();
        after.EmailConfirmed.ShouldBeTrue();
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: factory.Services);
        stamps.Single(predicate: stamp => stamp.Kind == MailKind.AccountExists).LastQueuedAt
                .ShouldBe(expected: _start + _oneSecond);
        stamps.Single(predicate: stamp => stamp.Kind == MailKind.VerifyEmail).LastQueuedAt.ShouldBe(expected: _start);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string FirstPassword = "First-Password-No-001";
    private const string SecondPassword = "Second-Password-No-002";
    private const string OwnersPassword = "Owners-Password-No-003";
    private const string MailIntervalKey = "Account:MailInterval";
    private const string MailIntervalValue = "00:01:00";
    private const int MailWaitSeconds = 10;

    private static readonly TimeSpan _mailInterval = TimeSpan.FromMinutes(minutes: 1);

    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);

    private static readonly TimeSpan _mailPoll = TimeSpan.FromMilliseconds(milliseconds: 50);

    private static readonly DateTimeOffset _start = new(
            year: 2027,
            month: 2,
            day: 3,
            hour: 4,
            minute: 5,
            second: 6,
            offset: TimeSpan.Zero);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(TestClock clock, Action<IServiceCollection>? testServices = null)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<TimeProvider>(implementationInstance: clock);
            testServices?.Invoke(obj: services);
        });
    }

    private static WebApplicationFactory<Program> WithMailInterval(ResumeApiFactory shared)
    {
        return shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: MailIntervalKey, value: MailIntervalValue));
    }

    private static void VerifyBeforeARestart(IServiceCollection services)
    {
        ServiceDescriptor registered = services.Last(
                predicate: descriptor => descriptor.ServiceType == typeof(IAccountRestartStore));
        Type? implementation = registered.ImplementationType;
        implementation.ShouldNotBeNull();
        services.Replace(
                descriptor: ServiceDescriptor.Scoped<IAccountRestartStore>(
                        implementationFactory: provider => new VerifyingRestartStore(
                                inner: (IAccountRestartStore)ActivatorUtilities.CreateInstance(
                                        provider: provider,
                                        instanceType: implementation),
                                scopes: provider.GetRequiredService<IServiceScopeFactory>())));
    }

    private static SignUpRequestDto SignUpBody(string password)
    {
        return new SignUpRequestDto(
                email: Email,
                password: password,
                acceptsDocuments: true,
                termsVersion: TestAccounts.DocumentVersion,
                privacyVersion: TestAccounts.PrivacyVersion,
                language: TestAccounts.Language);
    }

    private static async Task<Answer> VerifyAsync(HttpClient client, MailLink.Target link)
    {
        return await PostAsync(
                client: client,
                route: ApiRoutes.AccountVerifyEmail,
                body: new VerifyEmailRequestDto(accountId: link.AccountIdText, token: link.Token));
    }

    private static async Task SignUpAsync(HttpClient client, string password)
    {
        Answer answer = await PostAsync(
                client: client,
                route: ApiRoutes.AccountSignUp,
                body: SignUpBody(password: password));
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// Signs the address up twice, the second time one mail interval after the first and with another password,
    /// and reads the link of the second verification e-mail.
    /// </summary>
    private static async Task<MailLink.Target> SignUpTwiceAsync(
            ResumeApiFactory shared,
            HttpClient client,
            TestClock clock)
    {
        await SignUpAsync(client: client, password: FirstPassword);
        _ = await WaitForMailAsync(shared: shared, number: 1);
        clock.Advance(by: _mailInterval);
        await SignUpAsync(client: client, password: SecondPassword);
        return MailLink.Parse(body: (await WaitForMailAsync(shared: shared, number: 2)).Body);
    }

    private static async Task ResendAsync(HttpClient client)
    {
        Answer answer = await PostAsync(
                client: client,
                route: ApiRoutes.AccountResendVerification,
                body: new ResendVerificationRequestDto(email: Email));
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    private static async Task<Answer> SignInAsync(HttpClient client, string password)
    {
        return await PostAsync(
                client: client,
                route: ApiRoutes.AccountSignIn,
                body: new SignInRequestDto(email: Email, password: password));
    }

    /// <summary>
    /// Waits until the mail folder of the host holds the e-mail with the given number, counted from one in the
    /// sending order, and reads it. Every e-mail of these tests goes to the one address, and the clock moves
    /// between two of them, so the number of an e-mail is the number of the request that caused it.
    /// </summary>
    private static async Task<CaughtMail.Message> WaitForMailAsync(ResumeApiFactory shared, int number)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        IReadOnlyList<CaughtMail.Message> mails = CaughtMail.ReadAll(folder: shared.MailFolder);
        while (mails.Count < number)
        {
            await Task.Delay(delay: _mailPoll, cancellationToken: bound.Token);
            mails = CaughtMail.ReadAll(folder: shared.MailFolder);
        }

        mails[number - 1].Recipient.ShouldBe(expected: Email);
        return mails[number - 1];
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(IServiceProvider services)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    private static async Task<Answer> PostAsync<TBody>(HttpClient client, string route, TBody body)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: route,
                value: body,
                cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        return new Answer(statusCode: response.StatusCode, text: text);
    }

    private static void ShouldBeProblem(Answer answer, HttpStatusCode statusCode, string code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        var problem = JsonNode.Parse(json: answer.Text);
        problem.ShouldNotBeNull();
        problem["code"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: code);
    }

    private sealed class Answer
    {
        internal Answer(HttpStatusCode statusCode, string text)
        {
            StatusCode = statusCode;
            Text = text;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string Text { get; }
    }

    /// <summary>
    /// The restart port of the host, with one step before a restart: the address of the account is verified
    /// through the account port and the link port, in a scope of its own, as another request would do it. So
    /// the restart meets an account that was verified after the sign-up read it.
    /// </summary>
    private sealed class VerifyingRestartStore : IAccountRestartStore
    {
        /// <summary>Initializes a new instance of the <see cref="VerifyingRestartStore"/> class.</summary>
        /// <param name="inner">The restart port of the product.</param>
        /// <param name="scopes">The factory of the scope the verification runs in.</param>
        public VerifyingRestartStore(IAccountRestartStore inner, IServiceScopeFactory scopes)
        {
            _inner = inner;
            _scopes = scopes;
        }

        /// <inheritdoc />
        public async Task<bool> RestartSignUpAsync(RestartSignUpDto restart, CancellationToken cancellationToken)
        {
            await VerifyAsync(accountId: restart.AccountId, cancellationToken: cancellationToken);
            return await _inner.RestartSignUpAsync(restart: restart, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<LinkedAccountOutcome> CreateLinkedAsync(
                NewLinkedAccountDto account,
                CancellationToken cancellationToken)
        {
            return _inner.CreateLinkedAsync(account: account, cancellationToken: cancellationToken);
        }

        private readonly IAccountRestartStore _inner;
        private readonly IServiceScopeFactory _scopes;

        private async Task VerifyAsync(Guid accountId, CancellationToken cancellationToken)
        {
            await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
            IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
            IAccountLinkStore links = scope.ServiceProvider.GetRequiredService<IAccountLinkStore>();
            string? token = await accounts.CreateEmailVerificationTokenAsync(
                    accountId: accountId,
                    cancellationToken: cancellationToken);
            LinkOutcome outcome = await links.ConfirmEmailAsync(
                    accountId: accountId,
                    token: token.ShouldNotBeNull(),
                    cancellationToken: cancellationToken);
            outcome.ShouldBe(expected: LinkOutcome.Done);
        }
    }
}
