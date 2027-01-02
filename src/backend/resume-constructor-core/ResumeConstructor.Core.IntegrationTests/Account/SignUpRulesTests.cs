using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the rules of a sign-up on the real host. A request that breaks a rule of a field answers 400 as
/// <c>application/problem+json</c> with the code <c>ValidationFailed</c>, a <c>traceId</c> and one field error
/// per failed member, in the order of the form; a request with a version name of a document that is not the
/// current one answers 409 with the code <c>DocumentsChanged</c>; and a refused request stores no account. The
/// lengths of a password and the version names come from the settings of the host.
/// </summary>
public sealed class SignUpRulesTests
{
    /// <summary>An address that is empty, or only blanks, is refused as a required field.</summary>
    /// <param name="email">The address of the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task PostSignUp_EmptyAddress_Returns400WithRequiredOnEmail(string email)
    {
        await using var factory = new ResumeApiFactory();

        Answer answer = await PostAsync(factory: factory, body: Body(email: email));

        await ShouldBeRefusedAsync(factory: factory, answer: answer, "email:Required:none");
    }

    /// <summary>
    /// A text that is not an address is refused: no <c>@</c>, nothing before or after it, a blank inside, no dot
    /// after it, a dot first or last after it, two <c>@</c>, or more than 254 characters.
    /// </summary>
    /// <param name="email">The address of the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("plain")]
    [InlineData("a@")]
    [InlineData("@b.io")]
    [InlineData("a b@c.io")]
    [InlineData("a@b")]
    [InlineData("a@@b.io")]
    [InlineData("a@.io")]
    [InlineData("a@b.")]
    [InlineData(TooLongAddress)]
    public async Task PostSignUp_NotAnAddress_Returns400WithInvalidEmail(string email)
    {
        await using var factory = new ResumeApiFactory();

        Answer answer = await PostAsync(factory: factory, body: Body(email: email));

        await ShouldBeRefusedAsync(factory: factory, answer: answer, "email:InvalidEmail:none");
    }

    /// <summary>
    /// An address with a plus part, with an apostrophe, or with letters outside ASCII is accepted and stored as
    /// it was given: the rule judges the shape of an address and nothing else.
    /// </summary>
    /// <param name="email">The address of the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("ada+resume@example.test")]
    [InlineData("o'brien@example.test")]
    [InlineData("j\u00F6rg@ex\u00E4mple.test")]
    public async Task PostSignUp_UnusualButValidAddress_IsAccepted(string email)
    {
        await using var factory = new ResumeApiFactory();

        Answer answer = await PostAsync(factory: factory, body: Body(email: email));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount[] accounts = await ReadAccountsAsync(services: factory.Services);
        accounts.ShouldHaveSingleItem().Email.ShouldBe(expected: email);
    }

    /// <summary>
    /// A password of eleven characters is refused as too short, and the field error carries the least length of
    /// the settings, 12. The answer does not hold the password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_PasswordShorterThanTheLeastLength_Returns400WithTooShortAndTheLimit()
    {
        await using var factory = new ResumeApiFactory();
        string password = PasswordOf(length: DefaultLeastLength - 1);

        Answer answer = await PostAsync(factory: factory, body: Body(password: password));

        await ShouldBeRefusedAsync(factory: factory, answer: answer, "password:TooShort:12");
        answer.Text.ShouldNotContain(expected: password, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A password of 129 characters is refused as too long, and the field error carries the greatest length of
    /// the settings, 128. The answer does not hold the password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_PasswordLongerThanTheGreatestLength_Returns400WithTooLongAndTheLimit()
    {
        await using var factory = new ResumeApiFactory();
        string password = PasswordOf(length: DefaultGreatestLength + 1);

        Answer answer = await PostAsync(factory: factory, body: Body(password: password));

        await ShouldBeRefusedAsync(factory: factory, answer: answer, "password:TooLong:128");
        answer.Text.ShouldNotContain(expected: password, caseSensitivity: Case.Sensitive);
    }

    /// <summary>A password of exactly the least or the greatest length of the settings is accepted.</summary>
    /// <param name="length">The length of the password of the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(DefaultLeastLength)]
    [InlineData(DefaultGreatestLength)]
    public async Task PostSignUp_PasswordOfExactlyTheLeastOrTheGreatestLength_IsAccepted(int length)
    {
        await using var factory = new ResumeApiFactory();

        Answer answer = await PostAsync(factory: factory, body: Body(password: PasswordOf(length: length)));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        (await ReadAccountsAsync(services: factory.Services)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// A host whose setting <c>Account:PasswordMinLength</c> is 8 refuses a password of seven characters with the
    /// limit 8 and accepts one of eight: the lengths are the host's settings, not numbers of the code.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_OtherLengthsInTheSettings_AreUsed()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: "Account:PasswordMinLength",
                value: "8");

        Answer tooShort = await PostAsync(factory: factory, body: Body(password: PasswordOf(length: 7)));
        Answer accepted = await PostAsync(factory: factory, body: Body(password: PasswordOf(length: 8)));

        ShouldBeValidationProblem(answer: tooShort, "password:TooShort:8");
        accepted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        (await ReadAccountsAsync(services: factory.Services)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// A sign-up without the acceptance of the two documents is refused as a required field, and no account is
    /// stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_WithoutTheAcceptance_Returns400AndStoresNothing()
    {
        await using var factory = new ResumeApiFactory();

        Answer answer = await PostAsync(factory: factory, body: Body(acceptsDocuments: false));

        await ShouldBeRefusedAsync(factory: factory, answer: answer, "acceptsDocuments:Required:none");
    }

    /// <summary>
    /// A language code that is not two or three lower-case letters, with at most one part of two to eight letters
    /// or digits after a hyphen, is refused as an invalid field.
    /// </summary>
    /// <param name="language">The language code of the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("")]
    [InlineData("e")]
    [InlineData("EN")]
    [InlineData("english")]
    [InlineData("e1")]
    [InlineData("en-")]
    [InlineData("en-U")]
    [InlineData("en_US")]
    [InlineData("en-US-x")]
    [InlineData("en-123456789")]
    public async Task PostSignUp_BadLanguageCode_Returns400WithInvalidOnLanguage(string language)
    {
        await using var factory = new ResumeApiFactory();

        Answer answer = await PostAsync(factory: factory, body: Body(language: language));

        await ShouldBeRefusedAsync(factory: factory, answer: answer, "language:Invalid:none");
    }

    /// <summary>
    /// A language code of three letters, or with a region or a script after a hyphen, is accepted and stored as
    /// it was given, also when the product has no texts in that language.
    /// </summary>
    /// <param name="language">The language code of the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("fil")]
    [InlineData("pt-BR")]
    [InlineData("es-419")]
    [InlineData("zh-Hant")]
    public async Task PostSignUp_LanguageCodeWithThreeLettersOrASecondPart_IsAccepted(string language)
    {
        await using var factory = new ResumeApiFactory();

        Answer answer = await PostAsync(factory: factory, body: Body(language: language));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount[] accounts = await ReadAccountsAsync(services: factory.Services);
        accounts.ShouldHaveSingleItem().Language.ShouldBe(expected: language);
    }

    /// <summary>
    /// A sign-up that breaks the rule of every field gets one field error per field, in the order of the form:
    /// the address, the password, the acceptance, the language.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_SeveralBadFields_ReportsEachInTheOrderOfTheForm()
    {
        await using var factory = new ResumeApiFactory();
        SignUpRequestDto body = Body(email: "plain", password: "short", acceptsDocuments: false, language: "EN");

        Answer answer = await PostAsync(factory: factory, body: body);

        await ShouldBeRefusedAsync(
                factory: factory,
                answer: answer,
                "email:InvalidEmail:none",
                "password:TooShort:12",
                "acceptsDocuments:Required:none",
                "language:Invalid:none");
    }

    /// <summary>
    /// A sign-up that names another version of the terms of service, or of the privacy policy, than the current
    /// one of the settings answers 409 as <c>application/problem+json</c> with the code
    /// <c>DocumentsChanged</c>, a <c>traceId</c> and no field errors, and no account is stored.
    /// </summary>
    /// <param name="termsVersion">The version name of the terms of service of the request.</param>
    /// <param name="privacyVersion">The version name of the privacy policy of the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(OldVersion, TestAccounts.PrivacyVersion)]
    [InlineData(TestAccounts.DocumentVersion, OldVersion)]
    public async Task PostSignUp_OldTermsOrPrivacyVersion_Returns409DocumentsChangedAndStoresNothing(
            string termsVersion,
            string privacyVersion)
    {
        await using var factory = new ResumeApiFactory();
        SignUpRequestDto body = Body(termsVersion: termsVersion, privacyVersion: privacyVersion);

        Answer answer = await PostAsync(factory: factory, body: body);

        await ShouldBeDocumentsChangedAsync(factory: factory, answer: answer);
    }

    /// <summary>
    /// The privacy policy changed when Google sign-in arrived and again with the library, so its version name is newer
    /// than the one it had first. A sign-up that names the earlier version of the privacy policy answers 409 with the
    /// code <c>DocumentsChanged</c> and stores no account, and the same sign-up with the current name is accepted.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_EarlierPrivacyVersion_Returns409DocumentsChanged()
    {
        await using var factory = new ResumeApiFactory();

        Answer refused = await PostAsync(factory: factory, body: Body(privacyVersion: EarlierPrivacyVersion));

        await ShouldBeDocumentsChangedAsync(factory: factory, answer: refused);
        Answer accepted = await PostAsync(
                factory: factory,
                body: Body(privacyVersion: TestAccounts.PrivacyVersion));
        accepted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        (await ReadAccountsAsync(services: factory.Services)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// The blanks around an address are removed before the address is checked and stored: an address with blanks
    /// around it is accepted, and the stored address has none.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_AddressWithSpacesAround_IsStoredTrimmed()
    {
        await using var factory = new ResumeApiFactory();

        Answer answer = await PostAsync(factory: factory, body: Body(email: $"  {Email}\t "));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount[] accounts = await ReadAccountsAsync(services: factory.Services);
        accounts.ShouldHaveSingleItem().Email.ShouldBe(expected: Email);
    }

    /// <summary>
    /// A host whose version name of a document is blank does not start, and the one failure it reports names
    /// that setting.
    /// </summary>
    /// <param name="key">The setting that holds the version name.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Documents:TermsVersion")]
    [InlineData("Documents:PrivacyVersion")]
    public async Task CreateClient_BlankDocumentVersion_FailsAndNamesTheSetting(string key)
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(shared: shared, key: key, value: "  ");

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(expected: key, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host whose least password length is below one, whose greatest length is below the least, or whose mail
    /// interval is negative does not start, and the one failure it reports names that setting.
    /// </summary>
    /// <param name="key">The setting that holds the number.</param>
    /// <param name="value">The value of the setting.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Account:PasswordMinLength", "0")]
    [InlineData("Account:PasswordMaxLength", "11")]
    [InlineData("Account:MailInterval", "-00:00:01")]
    public async Task CreateClient_AccountNumberOutOfRange_FailsAndNamesTheSetting(string key, string value)
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(shared: shared, key: key, value: value);

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(expected: key, caseSensitivity: Case.Sensitive);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OldVersion = "2025-01-old";
    private const string EarlierPrivacyVersion = "2026-12-draft";
    private const string ProblemMediaType = "application/problem+json";
    private const string NoLimit = "none";
    private const int DefaultLeastLength = 12;
    private const int DefaultGreatestLength = 128;

    private const string EightyFiveLetters =
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    private const string TooLongAddress = EightyFiveLetters + EightyFiveLetters + EightyFiveLetters + "@b.io";

    private static SignUpRequestDto Body(
            string email = Email,
            string password = TestAccounts.Password,
            bool acceptsDocuments = true,
            string termsVersion = TestAccounts.DocumentVersion,
            string privacyVersion = TestAccounts.PrivacyVersion,
            string language = TestAccounts.Language)
    {
        return new SignUpRequestDto(
                email: email,
                password: password,
                acceptsDocuments: acceptsDocuments,
                termsVersion: termsVersion,
                privacyVersion: privacyVersion,
                language: language);
    }

    private static string PasswordOf(int length)
    {
        return new string(c: 'p', count: length);
    }

    private static WebApplicationFactory<Program> WithSetting(ResumeApiFactory shared, string key, string value)
    {
        return shared.WithWebHostBuilder(configuration: builder => builder.UseSetting(key: key, value: value));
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
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text);
    }

    private static async Task<StoredAccount[]> ReadAccountsAsync(IServiceProvider services)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return await context.Set<StoredAccount>().AsNoTracking().ToArrayAsync(
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task ShouldBeRefusedAsync(
            WebApplicationFactory<Program> factory,
            Answer answer,
            params string[] errors)
    {
        ShouldBeValidationProblem(answer: answer, errors: errors);
        (await ReadAccountsAsync(services: factory.Services)).ShouldBeEmpty();
    }

    private static async Task ShouldBeDocumentsChangedAsync(WebApplicationFactory<Program> factory, Answer answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.Conflict);
        JsonObject problem = ProblemOf(answer: answer);
        TextOf(node: problem["code"]).ShouldBe(expected: "DocumentsChanged");
        problem.ContainsKey(propertyName: "errors").ShouldBeFalse();
        (await ReadAccountsAsync(services: factory.Services)).ShouldBeEmpty();
    }

    private static void ShouldBeValidationProblem(Answer answer, params string[] errors)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        JsonObject problem = ProblemOf(answer: answer);
        TextOf(node: problem["code"]).ShouldBe(expected: "ValidationFailed");
        IEnumerable<JsonObject> items = problem["errors"] is JsonArray array ? array.OfType<JsonObject>() : [];
        string[] actual = [.. items.Select(selector: Describe)];
        actual.ShouldBe(expected: errors);
    }

    private static JsonObject ProblemOf(Answer answer)
    {
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        var body = JsonNode.Parse(json: answer.Text);
        body.ShouldNotBeNull();
        JsonObject problem = body.AsObject();
        TextOf(node: problem["traceId"]).ShouldNotBeNullOrWhiteSpace();
        problem.ContainsKey(propertyName: "detail").ShouldBeFalse();
        return problem;
    }

    private static string Describe(JsonObject error)
    {
        string limit = error["limit"] is JsonNode node
                ? node.GetValue<int>().ToString(provider: CultureInfo.InvariantCulture)
                : NoLimit;
        return $"{TextOf(node: error["field"])}:{TextOf(node: error["code"])}:{limit}";
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private sealed class Answer
    {
        internal Answer(HttpStatusCode statusCode, string? mediaType, string text)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }
    }
}
