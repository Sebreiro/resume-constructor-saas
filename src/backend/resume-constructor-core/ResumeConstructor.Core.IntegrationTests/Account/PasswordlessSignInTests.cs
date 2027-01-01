using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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
/// Proofs of what the password routes of the real host do for an account that has no password: a verified
/// account with one link of Google, made through the restart port as a sign-up with Google makes it. A sign-in
/// with a password is answered exactly as for an address without an account and costs the same work, so no
/// answer tells that the account exists or that it has no password. A password sign-up for its address changes
/// nothing of it, and its owner gets "you already have an account", whose text names both ways in.
/// </summary>
public sealed class PasswordlessSignInTests
{
    /// <summary>
    /// A sign-in with any password for an account that has no password is answered exactly as a sign-in for an
    /// address without an account: 401 with the code <c>InvalidCredentials</c>, the same media type, the same
    /// body apart from the trace id, the same answer headers, and no cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_AccountWithoutAPassword_AnswersExactlyAsAnUnknownAddress()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await AddLinkedAsync(services: factory.Services, language: TestAccounts.Language);

        Answer passwordless = await SignInAsync(client: client, email: Email);
        Answer unknown = await SignInAsync(client: client, email: OtherEmail);

        unknown.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        unknown.Code().ShouldBe(expected: "InvalidCredentials");
        passwordless.StatusCode.ShouldBe(expected: unknown.StatusCode);
        passwordless.MediaType.ShouldBe(expected: unknown.MediaType);
        passwordless.BodyWithoutTheTraceId().ShouldBe(expected: unknown.BodyWithoutTheTraceId());
        passwordless.Headers.ShouldBe(expected: unknown.Headers);
        passwordless.SetCookies.ShouldBeEmpty();
        unknown.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// A sign-in for an account that has no password costs the work of one password check, as a sign-in for an
    /// address without an account and a wrong password for an account that has one: a stand-in around the hasher
    /// of the host counts one check for each of the three requests. So the time of the answer does not tell
    /// that the account has no password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_AccountWithoutAPassword_DoesTheWorkOfOnePasswordCheck()
    {
        var probe = new HasherProbe();
        await using ResumeApiFactory factory = CreateFactory(probe: probe);
        using HttpClient client = factory.CreateClient();
        _ = await AddLinkedAsync(services: factory.Services, language: TestAccounts.Language);
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: PasswordEmail);
        int checksAtStart = probe.Verifications;

        Answer passwordless = await SignInAsync(client: client, email: Email);
        int checksAfterPasswordless = probe.Verifications;
        Answer unknown = await SignInAsync(client: client, email: OtherEmail);
        int checksAfterUnknown = probe.Verifications;
        Answer wrong = await SignInAsync(client: client, email: PasswordEmail);
        int checksAfterWrong = probe.Verifications;

        passwordless.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        unknown.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        wrong.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        (checksAfterPasswordless - checksAtStart).ShouldBe(expected: 1);
        (checksAfterUnknown - checksAfterPasswordless).ShouldBe(expected: 1);
        (checksAfterWrong - checksAfterUnknown).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A password sign-up for the address of a verified account that has only a link of Google answers 204
    /// with no body and changes nothing of the account: it still has no password hash, so the password of the
    /// request is not stored, its security stamp, its language and its link are the ones it had, and there is
    /// one account. Its owner gets "you already have an account", proved by the mail stamp of that kind.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_VerifiedAccountWithOnlyAGoogleLink_Returns204AndQueuesTheAccountExistsMail()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await AddLinkedAsync(services: factory.Services, language: Spanish);
        StoredAccount before = (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();

        using HttpResponseMessage response = await SignUpAsync(client: client);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        text.ShouldBeEmpty();
        StoredAccount after = (await ReadAsync<StoredAccount>(services: factory.Services)).ShouldHaveSingleItem();
        after.Id.ShouldBe(expected: accountId);
        after.PasswordHash.ShouldBeNull();
        after.EmailConfirmed.ShouldBeTrue();
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        after.Language.ShouldBe(expected: Spanish);
        IdentityUserLogin<Guid> link = (await ReadAsync<IdentityUserLogin<Guid>>(services: factory.Services))
                .ShouldHaveSingleItem();
        link.UserId.ShouldBe(expected: accountId);
        link.ProviderKey.ShouldBe(expected: Subject);
        AccountMailStamp stamp = (await ReadAsync<AccountMailStamp>(services: factory.Services)).ShouldHaveSingleItem();
        stamp.AccountId.ShouldBe(expected: accountId);
        stamp.Kind.ShouldBe(expected: MailKind.AccountExists);
    }

    /// <summary>
    /// The e-mail "you already have an account" names both ways in, in the language of the account: after the
    /// link to the sign-in page and before the link to the forgot-password page its body says that the owner
    /// signs in with the password or with Google, whichever the account has.
    /// </summary>
    /// <param name="language">The language of the account.</param>
    /// <param name="subject">The subject of the e-mail in that language.</param>
    /// <param name="sentence">The sentence that names both ways in, in that language.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(TestAccounts.Language, EnglishSubject, EnglishSentence)]
    [InlineData(Spanish, SpanishSubject, SpanishSentence)]
    public async Task SendMail_AccountExists_SaysPasswordOrGoogle(string language, string subject, string sentence)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await AddLinkedAsync(services: factory.Services, language: language);

        using HttpResponseMessage response = await SignUpAsync(client: client);
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        CaughtMail.Message mail = await CaughtMail.WaitForAsync(
                folder: factory.MailFolder,
                recipient: Email,
                cancellationToken: bound.Token);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        mail.Subject.ShouldBe(expected: subject);
        int signInLink = mail.Body.IndexOf(value: "/sign-in", comparisonType: StringComparison.Ordinal);
        int said = mail.Body.IndexOf(value: sentence, comparisonType: StringComparison.Ordinal);
        int forgotLink = mail.Body.IndexOf(value: "/forgot-password", comparisonType: StringComparison.Ordinal);
        signInLink.ShouldBeGreaterThanOrEqualTo(expected: 0);
        said.ShouldBeGreaterThan(expected: signInLink);
        forgotLink.ShouldBeGreaterThan(expected: said);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "alan.turing@example.test";
    private const string PasswordEmail = "grace.hopper@example.test";
    private const string AnyPassword = "Any-Password-No-002";
    private const string Subject = "google-subject-0001";
    private const string Spanish = "es";
    private const string TraceIdMember = "traceId";
    private const string SetCookieHeader = "Set-Cookie";
    private const int MailWaitSeconds = 10;
    private const string EnglishSubject = "You already have an account";
    private const string SpanishSubject = "Ya tienes una cuenta";
    private const string EnglishSentence =
            "You can sign in with your password or with Google, whichever your account has.";

    private const string SpanishSentence =
            "Puedes iniciar sesión con tu contraseña o con Google, según lo que tenga tu cuenta.";

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(HasherProbe probe)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton(implementationInstance: probe);
            services.AddScoped<PasswordHasher<StoredAccount>>();
            services.AddScoped<IPasswordHasher<StoredAccount>, ProbedPasswordHasher>();
        });
    }

    /// <summary>
    /// Makes the account a sign-up with Google makes, through the restart port of the host: verified, with no
    /// password, with the two consents and with one link of Google.
    /// </summary>
    private static async Task<Guid> AddLinkedAsync(IServiceProvider services, string language)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        DateTimeOffset now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        var account = new NewLinkedAccountDto(
                id: Guid.CreateVersion7(timestamp: now),
                email: Email,
                language: language,
                consents:
                [
                    new AccountConsentDto(kind: DocumentKind.Terms, version: TestAccounts.DocumentVersion),
                    new AccountConsentDto(kind: DocumentKind.Privacy, version: TestAccounts.DocumentVersion),
                ],
                createdAt: now,
                loginProvider: AccountLoginProviders.Google,
                providerKey: Subject);
        IAccountRestartStore store = scope.ServiceProvider.GetRequiredService<IAccountRestartStore>();
        LinkedAccountOutcome outcome = await store.CreateLinkedAsync(account: account, cancellationToken: Token);
        outcome.ShouldBe(expected: LinkedAccountOutcome.Created);
        return account.Id;
    }

    private static async Task<HttpResponseMessage> SignUpAsync(HttpClient client)
    {
        return await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignUp,
                value: TestAccounts.ValidSignUp(email: Email),
                cancellationToken: Token);
    }

    private static async Task<Answer> SignInAsync(HttpClient client, string email)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignIn,
                value: new SignInRequestDto(email: email, password: AnyPassword),
                cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        IEnumerable<KeyValuePair<string, IEnumerable<string>>> headers = response.Headers
                .Concat(second: response.Content.Headers);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                headers:
                [
                    .. headers
                            .Select(selector: header =>
                                    $"{header.Key}: {string.Join(separator: ", ", values: header.Value)}")
                            .Order(comparer: StringComparer.OrdinalIgnoreCase),
                ],
                setCookies: response.Headers.TryGetValues(name: SetCookieHeader, values: out IEnumerable<string>? set)
                        ? [.. set]
                        : []);
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(IServiceProvider services)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string? mediaType,
                string text,
                IReadOnlyList<string> headers,
                IReadOnlyList<string> setCookies)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
            Headers = headers;
            SetCookies = setCookies;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }

        internal IReadOnlyList<string> Headers { get; }

        internal IReadOnlyList<string> SetCookies { get; }

        internal string? Code()
        {
            return Body()["code"]?.GetValue<string>();
        }

        internal string BodyWithoutTheTraceId()
        {
            JsonObject body = Body();
            body.Remove(propertyName: TraceIdMember).ShouldBeTrue();
            return body.ToJsonString();
        }

        private JsonObject Body()
        {
            var body = JsonNode.Parse(json: Text);
            body.ShouldNotBeNull();
            return body.AsObject();
        }
    }

    /// <summary>What a test learns from the hasher of its host: how often a password was checked.</summary>
    private sealed class HasherProbe
    {
        /// <summary>Gets how often the hasher of the host has checked a password.</summary>
        internal int Verifications
        {
            get { return Volatile.Read(location: ref _verifications); }
        }

        /// <summary>Notes one check of a password.</summary>
        internal void NoteVerification()
        {
            _ = Interlocked.Increment(location: ref _verifications);
        }

        private int _verifications;
    }

    /// <summary>The registered password hasher, which tells the probe of the test about every check.</summary>
    private sealed class ProbedPasswordHasher : IPasswordHasher<StoredAccount>
    {
        /// <summary>Initializes a new instance of the <see cref="ProbedPasswordHasher"/> class.</summary>
        /// <param name="inner">The hasher of the product.</param>
        /// <param name="probe">The probe of the test.</param>
        public ProbedPasswordHasher(PasswordHasher<StoredAccount> inner, HasherProbe probe)
        {
            _inner = inner;
            _probe = probe;
        }

        /// <inheritdoc />
        public string HashPassword(StoredAccount user, string password)
        {
            return _inner.HashPassword(user: user, password: password);
        }

        /// <inheritdoc />
        public PasswordVerificationResult VerifyHashedPassword(
                StoredAccount user,
                string hashedPassword,
                string providedPassword)
        {
            _probe.NoteVerification();
            return _inner.VerifyHashedPassword(
                    user: user,
                    hashedPassword: hashedPassword,
                    providedPassword: providedPassword);
        }

        private readonly PasswordHasher<StoredAccount> _inner;
        private readonly HasherProbe _probe;
    }
}
