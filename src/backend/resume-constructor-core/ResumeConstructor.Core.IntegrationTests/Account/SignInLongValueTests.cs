using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of what sign-in does with a value that is longer than any address or password of an account, on the
/// real host with a password hasher that counts its checks: an address of more than 254 characters and a
/// password of more than the greatest length of a password are answered as a wrong password, 401 with the code
/// <c>InvalidCredentials</c>, and no password is hashed for them. A value of exactly its greatest length is
/// checked like any other, with one hash.
/// </summary>
public sealed class SignInLongValueTests
{
    /// <summary>
    /// An address one character over its greatest length, sent with the right password of an account, and the
    /// address of an account sent with a password one character over its greatest length are both answered
    /// with the body and the header names of an address without an account, and the hasher checks nothing.
    /// </summary>
    /// <param name="addressIsLong">True when the address is too long, false when the password is.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostSignIn_ValueOverItsLength_Returns401WithoutAHash(bool addressIsLong)
    {
        var probe = new HasherProbe();
        await using ResumeApiFactory factory = CreateFactory(probe: probe);
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        Answer unknown = await PostAsync(client: client, email: OtherEmail, password: WrongPassword);
        int before = probe.Verifications;

        Answer answer = await PostAsync(
                client: client,
                email: addressIsLong ? AddressOf(length: MaxEmailLength + 1) : Email,
                password: addressIsLong ? TestAccounts.Password : PasswordOf(length: MaxPasswordLength + 1));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        answer.Code.ShouldBe(expected: "InvalidCredentials");
        answer.MediaType.ShouldBe(expected: unknown.MediaType);
        answer.BodyWithoutTheTraceId.ShouldBe(expected: unknown.BodyWithoutTheTraceId);
        answer.HeaderNames.ShouldBe(expected: unknown.HeaderNames);
        probe.Verifications.ShouldBe(expected: before);
    }

    /// <summary>
    /// An address of exactly its greatest length and a password of exactly its greatest length are checked: the
    /// answer is 401 with the code <c>InvalidCredentials</c> after one hash, as for every wrong sign-in.
    /// </summary>
    /// <param name="addressIsLong">True when the address has its greatest length, false when the password has.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostSignIn_ValueOfItsGreatestLength_IsCheckedWithOneHash(bool addressIsLong)
    {
        var probe = new HasherProbe();
        await using ResumeApiFactory factory = CreateFactory(probe: probe);
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        int before = probe.Verifications;

        Answer answer = await PostAsync(
                client: client,
                email: addressIsLong ? AddressOf(length: MaxEmailLength) : Email,
                password: addressIsLong ? TestAccounts.Password : PasswordOf(length: MaxPasswordLength));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        answer.Code.ShouldBe(expected: "InvalidCredentials");
        probe.Verifications.ShouldBe(expected: before + 1);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "alan.turing@example.test";
    private const string WrongPassword = "Wrong-Password-No-002";
    private const string Domain = "@example.test";
    private const string TraceIdMember = "traceId";
    private const int MaxEmailLength = 254;
    private const int MaxPasswordLength = 128;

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

    private static string AddressOf(int length)
    {
        return new string(c: 'a', count: length - Domain.Length) + Domain;
    }

    private static string PasswordOf(int length)
    {
        return new string(c: 'p', count: length);
    }

    private static async Task<Answer> PostAsync(HttpClient client, string email, string password)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignIn,
                value: new SignInRequestDto(email: email, password: password),
                cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        JsonObject body = JsonNode.Parse(json: text).ShouldNotBeNull().AsObject();
        string? code = body["code"]?.GetValue<string>();
        body.Remove(propertyName: TraceIdMember).ShouldBeTrue();
        string[] headerNames =
        [
            .. response.Headers.Select(selector: header => header.Key)
                    .Concat(second: response.Content.Headers.Select(selector: header => header.Key))
                    .Order(comparer: StringComparer.OrdinalIgnoreCase),
        ];
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                code: code,
                bodyWithoutTheTraceId: body.ToJsonString(),
                headerNames: headerNames);
    }

    /// <summary>What a test reads from one answer of the sign-in route.</summary>
    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string? mediaType,
                string? code,
                string bodyWithoutTheTraceId,
                string[] headerNames)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Code = code;
            BodyWithoutTheTraceId = bodyWithoutTheTraceId;
            HeaderNames = headerNames;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string? Code { get; }

        internal string BodyWithoutTheTraceId { get; }

        internal string[] HeaderNames { get; }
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
