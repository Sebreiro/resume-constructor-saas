using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of a sign-up for an address that already has an account, and of the limit of the sign-up route, on the
/// real host. The answer is the one of a new address, 204 with no body, so it does not tell that the address is
/// known, and the owner of the address is told by an e-mail, at most once in the mail interval. An account whose
/// address is verified is not changed and gets "you already have an account". An account whose address is not
/// verified belongs to nobody yet, so its sign-up starts again: its password is removed and the password of the
/// request is not stored, its security stamp is new, its consents and its language are those of the request, and
/// it gets the verification e-mail again. A queued e-mail is proved by the mail stamp of the account and the
/// kind, which stays when the e-mail is sent, and never by the row of the queue, which a mail worker may send
/// and delete at any moment.
/// </summary>
public sealed class SignUpKnownAddressTests
{
    /// <summary>
    /// A sign-up for the address of a verified account answers 204 and queues the e-mail "you already have an
    /// account": the account gets a mail stamp of that kind with the time of the host's clock. The verification
    /// e-mail is not queued again, and there is still one account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_KnownVerifiedAddress_Returns204AndQueuesTheAccountExistsMail()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        await MarkVerifiedAsync(services: factory.Services);
        clock.Advance(by: _oneSecond);

        Answer answer = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: factory.Services);
        stamps.Length.ShouldBe(expected: 2);
        QueuedAt(stamps: stamps, kind: MailKind.AccountExists).ShouldBe(expected: _start + _oneSecond);
        QueuedAt(stamps: stamps, kind: MailKind.VerifyEmail).ShouldBe(expected: _start);
        (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// A sign-up for the address of an account that is not verified answers 204 and queues the verification
    /// e-mail again: the mail stamp of that kind moves to the time of the second request, one second after the
    /// first. No other e-mail is queued, and there is still one account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_KnownUnverifiedAddress_Returns204AndQueuesTheVerificationAgain()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        clock.Advance(by: _oneSecond);

        Answer answer = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: EmailInAnotherCase));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: factory.Services);
        stamps.ShouldHaveSingleItem().Kind.ShouldBe(expected: MailKind.VerifyEmail);
        QueuedAt(stamps: stamps, kind: MailKind.VerifyEmail).ShouldBe(expected: _start + _oneSecond);
        (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// The answer for a known address is the answer for a new one: the same status, the same content length, no
    /// body and the same set of header names, for an account that is not verified and for a verified one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_KnownAddress_AnswersExactlyAsANewOne()
    {
        await using var factory = new ResumeApiFactory();

        Answer forNew = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        Answer forUnverified = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        await MarkVerifiedAsync(services: factory.Services);
        Answer forVerified = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));

        forNew.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        forNew.Text.ShouldBeEmpty();
        foreach (Answer forKnown in new[] { forUnverified, forVerified })
        {
            forKnown.StatusCode.ShouldBe(expected: forNew.StatusCode);
            forKnown.ContentLength.ShouldBe(expected: forNew.ContentLength);
            forKnown.Text.ShouldBe(expected: forNew.Text);
            forKnown.HeaderNames.ShouldBe(expected: forNew.HeaderNames);
        }
    }

    /// <summary>
    /// On a host whose mail interval is one minute, a sign-up for a known address one second after the first
    /// answers 204 and queues nothing: the mail stamp of the verification e-mail still holds the time of the
    /// first request.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_KnownAddressWithinTheMailInterval_QueuesNothingAndStillReturns204()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory shared = CreateFactory(clock: clock);
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: "Account:MailInterval",
                value: "00:01:00");
        await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        clock.Advance(by: _oneSecond);

        Answer answer = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(services: factory.Services);
        stamps.ShouldHaveSingleItem().Kind.ShouldBe(expected: MailKind.VerifyEmail);
        QueuedAt(stamps: stamps, kind: MailKind.VerifyEmail).ShouldBe(expected: _start);
    }

    /// <summary>
    /// A sign-up for the address of a verified account, with another password and another language, changes
    /// nothing of the account: the stored password hash, the security stamp and the language are the ones of the
    /// first sign-up, and the two consent rows still hold the time of the first sign-up. So nobody takes a
    /// verified account over by signing up again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_KnownVerifiedAddressWithAnotherPassword_ChangesNothing()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        await MarkVerifiedAsync(services: factory.Services);
        StoredAccount before = (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
        clock.Advance(by: _oneSecond);

        Answer answer = await PostAsync(factory: factory, body: SecondSignUp());

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount after = (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
        before.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        after.Language.ShouldBe(expected: TestAccounts.Language);
        after.EmailConfirmed.ShouldBeTrue();
        AccountConsent[] consents = await ReadAsync<AccountConsent>(services: factory.Services);
        consents.Length.ShouldBe(expected: 2);
        consents.ShouldAllBe(elementPredicate: consent => consent.AcceptedAt == _start);
    }

    /// <summary>
    /// A sign-up for the address of an account that is not verified, with another password and another
    /// language, starts the sign-up of that account again: the account has no password hash, so neither the
    /// first password nor the one of this request is stored, its security stamp is new, its language is the one
    /// of this request, and its two consent rows hold the time of this request. There is still one account,
    /// with the id and the address it had.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_KnownUnverifiedAddress_RemovesTheHashAndRenewsTheStamp()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        StoredAccount before = (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
        clock.Advance(by: _oneSecond);

        Answer answer = await PostAsync(factory: factory, body: SecondSignUp());

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount after = (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
        before.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        after.PasswordHash.ShouldBeNull();
        after.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        after.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        after.Language.ShouldBe(expected: AnotherLanguage);
        after.Id.ShouldBe(expected: before.Id);
        after.Email.ShouldBe(expected: Email);
        after.EmailConfirmed.ShouldBeFalse();
        AccountConsent[] consents = await ReadAsync<AccountConsent>(services: factory.Services);
        consents.Length.ShouldBe(expected: 2);
        consents.ShouldAllBe(elementPredicate: consent => consent.AcceptedAt == _start + _oneSecond);
    }

    /// <summary>
    /// A sign-up for a known address costs one password hash, like one for a new address: the hash is computed
    /// before the address is looked up, so the time of the answer does not tell the two apart. The hasher of the
    /// host is wrapped by a stand-in of the test that counts its calls.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_KnownAddress_HashesThePasswordBeforeTheDuplicateCheck()
    {
        var count = new HashCount();
        await using var factory = new ResumeApiFactory(
                testServices: services => CountHashes(services: services, count: count));

        Answer forNew = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        int hashesForNew = count.Value;
        Answer forKnown = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        int hashesForKnown = count.Value - hashesForNew;

        forNew.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        forKnown.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        hashesForNew.ShouldBe(expected: 1);
        hashesForKnown.ShouldBe(expected: 1);
        (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// On a host whose sign-up limit is one request, the second sign-up answers 429 as
    /// <c>application/problem+json</c> with the code <c>RateLimited</c>, a <c>traceId</c> and a
    /// <c>Retry-After</c> header of whole seconds, and stores no account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_OverTheLimit_Returns429WithRetryAfter()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: "RateLimits:SignUp:PermitLimit",
                value: "1");

        Answer first = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: Email));
        Answer second = await PostAsync(factory: factory, body: TestAccounts.ValidSignUp(email: OtherEmail));

        first.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        second.MediaType.ShouldBe(expected: ProblemMediaType);
        var problem = JsonNode.Parse(json: second.Text);
        problem.ShouldNotBeNull();
        problem["code"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "RateLimited");
        problem["traceId"].ShouldNotBeNull().GetValue<string>().ShouldNotBeNullOrWhiteSpace();
        int.TryParse(
                s: second.RetryAfter.ShouldHaveSingleItem(),
                style: NumberStyles.None,
                provider: CultureInfo.InvariantCulture,
                result: out int retryAfterSeconds).ShouldBeTrue();
        retryAfterSeconds.ShouldBeGreaterThan(expected: 0);
        StoredAccount[] accounts = await ReadAsync<StoredAccount>(services: factory.Services);
        accounts.ShouldHaveSingleItem().Email.ShouldBe(expected: Email);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string EmailInAnotherCase = "ADA.Lovelace@Example.TEST";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string AnotherPassword = "Another-Password-No-002";
    private const string AnotherLanguage = "es";
    private const string ProblemMediaType = "application/problem+json";
    private const string RetryAfterHeader = "Retry-After";

    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);

    private static readonly DateTimeOffset _start = new(
            year: 2027,
            month: 2,
            day: 3,
            hour: 4,
            minute: 5,
            second: 6,
            offset: TimeSpan.Zero);

    private static ResumeApiFactory CreateFactory(TestClock clock)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
    }

    private static SignUpRequestDto SecondSignUp()
    {
        return new SignUpRequestDto(
                email: Email,
                password: AnotherPassword,
                acceptsDocuments: true,
                termsVersion: TestAccounts.DocumentVersion,
                privacyVersion: TestAccounts.PrivacyVersion,
                language: AnotherLanguage);
    }

    private static WebApplicationFactory<Program> WithSetting(ResumeApiFactory shared, string key, string value)
    {
        return shared.WithWebHostBuilder(configuration: builder => builder.UseSetting(key: key, value: value));
    }

    private static void CountHashes(IServiceCollection services, HashCount count)
    {
        ServiceDescriptor registered = services.Last(
                predicate: descriptor => descriptor.ServiceType == typeof(IPasswordHasher<StoredAccount>));
        Type? implementation = registered.ImplementationType;
        implementation.ShouldNotBeNull();
        services.Replace(
                descriptor: ServiceDescriptor.Scoped<IPasswordHasher<StoredAccount>>(
                        implementationFactory: provider => new CountingHasher(
                                inner: (IPasswordHasher<StoredAccount>)ActivatorUtilities.CreateInstance(
                                        provider: provider,
                                        instanceType: implementation),
                                count: count)));
    }

    private static async Task<Answer> PostAsync(WebApplicationFactory<Program> factory, SignUpRequestDto body)
    {
        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignUp,
                value: body,
                cancellationToken: TestContext.Current.CancellationToken);
        string text = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        IEnumerable<string> headerNames = response.Headers.Select(selector: header => header.Key)
                .Concat(second: response.Content.Headers.Select(selector: header => header.Key));
        bool hasRetryAfter = response.Headers.TryGetValues(
                name: RetryAfterHeader,
                values: out IEnumerable<string>? retryAfter);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                contentLength: response.Content.Headers.ContentLength,
                headerNames: [.. headerNames.Order(comparer: StringComparer.OrdinalIgnoreCase)],
                retryAfter: hasRetryAfter && retryAfter is not null ? [.. retryAfter] : [],
                text: text);
    }

    private static async Task MarkVerifiedAsync(IServiceProvider services)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        int changed = await context.Set<StoredAccount>().ExecuteUpdateAsync(
                setPropertyCalls: setters => setters.SetProperty(
                        propertyExpression: account => account.EmailConfirmed,
                        valueExpression: true),
                cancellationToken: TestContext.Current.CancellationToken);
        changed.ShouldBe(expected: 1);
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(IServiceProvider services)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static DateTimeOffset QueuedAt(AccountMailStamp[] stamps, MailKind kind)
    {
        return stamps.Single(predicate: stamp => stamp.Kind == kind).LastQueuedAt;
    }

    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string? mediaType,
                long? contentLength,
                IReadOnlyList<string> headerNames,
                IReadOnlyList<string> retryAfter,
                string text)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            ContentLength = contentLength;
            HeaderNames = headerNames;
            RetryAfter = retryAfter;
            Text = text;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal long? ContentLength { get; }

        internal IReadOnlyList<string> HeaderNames { get; }

        internal IReadOnlyList<string> RetryAfter { get; }

        internal string Text { get; }
    }

    private sealed class HashCount
    {
        internal int Value
        {
            get { return Volatile.Read(location: ref _value); }
        }

        internal void Increment()
        {
            Interlocked.Increment(location: ref _value);
        }

        private int _value;
    }

    private sealed class CountingHasher : IPasswordHasher<StoredAccount>
    {
        public CountingHasher(IPasswordHasher<StoredAccount> inner, HashCount count)
        {
            _inner = inner;
            _count = count;
        }

        public string HashPassword(StoredAccount user, string password)
        {
            _count.Increment();
            return _inner.HashPassword(user: user, password: password);
        }

        public PasswordVerificationResult VerifyHashedPassword(
                StoredAccount user,
                string hashedPassword,
                string providedPassword)
        {
            return _inner.VerifyHashedPassword(
                    user: user,
                    hashedPassword: hashedPassword,
                    providedPassword: providedPassword);
        }

        private readonly IPasswordHasher<StoredAccount> _inner;
        private readonly HashCount _count;
    }
}
