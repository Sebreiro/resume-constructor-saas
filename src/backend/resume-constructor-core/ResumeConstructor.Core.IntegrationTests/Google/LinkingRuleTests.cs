using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// One proof per case of the linking rule, on the real host with the Google stand-in. The rule: a sign-in with
/// Google opens an account only when that account stores a link to this Google account, and the Google account
/// is known by its subject, never by its e-mail address. So an equal address opens nothing: without a link, a
/// sign-in ends at the sign-in page with a result that says why, or starts a sign-up, and an account whose
/// address is not verified is never opened, with or without a link. A link wins over what Google says about the
/// address. The lockout after wrong passwords belongs to the password: it does not block a sign-in with Google,
/// and a sign-in with Google does not reset its count.
/// </summary>
public sealed class LinkingRuleTests
{
    /// <summary>
    /// No link, and Google does not say that the address is verified: the browser returns to the sign-in page
    /// with the result <c>email-not-verified</c>. No account is made, no session cookie and no cookie of a
    /// pending sign-up is set, and the browser stays signed out.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_NoLinkAndGoogleDoesNotVerifyTheAddress_MakesAndOpensNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                verified: false,
                subject: Subject);

        ShouldReturnToSignIn(answer: answer, code: GoogleResultCodes.EmailNotVerified);
        ShouldOpenAndStartNothing(answer: answer);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldBeNull();
    }

    /// <summary>
    /// No link, and an account whose address is verified holds the address Google reports: the equal address
    /// opens nothing. The browser returns to the sign-in page with the result <c>account-exists</c> and stays
    /// signed out, and the account is not linked: it has its password and no link, as before.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_NoLinkAndAVerifiedAccountOfTheAddress_OpensAndLinksNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: client, email: Email);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);

        ShouldReturnToSignIn(answer: answer, code: GoogleResultCodes.AccountExists);
        ShouldOpenAndStartNothing(answer: answer);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        SignInMethodsDto methods = await MethodsOfAsync(host: host, accountId: accountId);
        methods.HasLogin.ShouldBeFalse();
        methods.HasPassword.ShouldBeTrue();
    }

    /// <summary>
    /// A verified account that is linked to one Google account is not opened by another Google account that
    /// reports the same address: the subject differs, so there is no link, and the answer is the result
    /// <c>account-exists</c>. The account keeps its one link.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_VerifiedAccountLinkedToAnotherGoogleAccountOfTheSameAddress_OpensNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                subject: OtherSubject);

        ShouldReturnToSignIn(answer: answer, code: GoogleResultCodes.AccountExists);
        ShouldOpenAndStartNothing(answer: answer);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        AccountDto? ofTheOtherSubject = await FindByLoginAsync(host: host, subject: OtherSubject);
        ofTheOtherSubject.ShouldBeNull();
        (await FindByLoginAsync(host: host, subject: Subject)).ShouldNotBeNull().Id.ShouldBe(expected: accountId);
    }

    /// <summary>
    /// No link, and the account that holds the address has not verified it: that account belongs to nobody
    /// yet and is never opened, so a sign-up starts as for a new address. The browser goes to the page that
    /// finishes a sign-up with the cookie of a pending sign-up, which holds the subject and the address Google
    /// gave. The browser stays signed out, and the unverified account is unchanged: the same id, an address
    /// that is not verified, its password and no link.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_NoLinkAndAnUnverifiedAccountOfTheAddress_StartsASignUpAndOpensNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await TestAccounts.SignUpAsync(client: client, email: Email);
        AccountDto before = (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldNotBeNull();

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignUpPage);
        GooglePendingSignUp pending = PendingSignUpOf(host: host, answer: answer).ShouldNotBeNull();
        pending.Subject.ShouldBe(expected: Subject);
        pending.Email.ShouldBe(expected: Email);
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        AccountDto after = (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldNotBeNull();
        after.Id.ShouldBe(expected: before.Id);
        before.EmailVerified.ShouldBeFalse();
        after.EmailVerified.ShouldBeFalse();
        SignInMethodsDto methods = await MethodsOfAsync(host: host, accountId: after.Id);
        methods.HasPassword.ShouldBeTrue();
        methods.HasLogin.ShouldBeFalse();
    }

    /// <summary>
    /// A link wins over what Google says about the address: the linked account is signed in also when Google
    /// does not say that the address is verified.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_LinkExistsAndGoogleDoesNotVerifyTheAddress_SignsIn()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                verified: false,
                subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignInPage);
        GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// An account whose address is not verified is never opened, not even through a link. The product stores no
    /// such link, so the test puts one there through the port: the sign-in then ends at the sign-in page with
    /// the result <c>failed</c>, the browser stays signed out, and the account is still not verified.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_LinkedAccountWhoseAddressIsNotVerified_OpensNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await TestAccounts.SignUpAsync(client: client, email: Email);
        AccountDto account = (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldNotBeNull();
        await AddLinkAsync(host: host, accountId: account.Id, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);

        ShouldReturnToSignIn(answer: answer, code: GoogleResultCodes.Failed);
        ShouldOpenAndStartNothing(answer: answer);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        (await FindByLoginAsync(host: host, subject: Subject)).ShouldNotBeNull().EmailVerified.ShouldBeFalse();
    }

    /// <summary>
    /// The lockout after wrong passwords does not block a sign-in with Google. Five wrong passwords lock the
    /// account, so its right password is refused, and a sign-in with the linked Google account still opens the
    /// account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_LockedAccountWithALink_SignsIn()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient passwords = host.CreateClient();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: passwords, email: Email);
        await AddLinkAsync(host: host, accountId: accountId, subject: Subject);

        HttpStatusCode[] wrong = await PostWrongPasswordsAsync(client: passwords, times: FailuresThatLock);
        HttpStatusCode locked = await PostPasswordAsync(client: passwords, password: TestAccounts.Password);
        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);

        wrong.ShouldAllBe(elementPredicate: status => status == HttpStatusCode.Unauthorized);
        locked.ShouldBe(expected: HttpStatusCode.Unauthorized);
        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A sign-in with Google does not reset the count of wrong passwords. Four wrong passwords, a sign-in with
    /// Google and one more wrong password are five wrong passwords in a row: the account is locked, so its
    /// right password is refused afterwards.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_GoogleSignIn_DoesNotResetTheCountOfWrongPasswords()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient passwords = host.CreateClient();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: passwords, email: Email);
        await AddLinkAsync(host: host, accountId: accountId, subject: Subject);

        HttpStatusCode[] firstFour = await PostWrongPasswordsAsync(client: passwords, times: FailuresThatLock - 1);
        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);
        HttpStatusCode[] fifth = await PostWrongPasswordsAsync(client: passwords, times: 1);
        HttpStatusCode rightPassword = await PostPasswordAsync(client: passwords, password: TestAccounts.Password);

        firstFour.ShouldAllBe(elementPredicate: status => status == HttpStatusCode.Unauthorized);
        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
        fifth.ShouldBe(expected: [HttpStatusCode.Unauthorized]);
        rightPassword.ShouldBe(expected: HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// A disconnect that commits while a sign-in looks its link up wins. The look-up reads the link first and
    /// the account after it; the disconnect commits between the two, so the sign-in holds the account of a link
    /// that is gone, with the new security stamp. It ends as failed: no session outlives the removed link, and
    /// the account keeps its password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_DisconnectCommitsDuringTheLookUp_OpensNothing()
    {
        var seam = new LookUpSeam();
        await using var host = new ResumeApiFactory(testServices: seam.AddTo);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: client, email: Email);
        await AddLinkAsync(host: host, accountId: accountId, subject: Subject);
        seam.Arm(step: () => RemoveLinkAsync(host: host, accountId: accountId));

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);

        seam.HasRun.ShouldBeTrue();
        ShouldReturnToSignIn(answer: answer, code: GoogleResultCodes.Failed);
        ShouldOpenAndStartNothing(answer: answer);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        SignInMethodsDto methods = await MethodsOfAsync(host: host, accountId: accountId);
        methods.HasPassword.ShouldBeTrue();
        methods.HasLogin.ShouldBeFalse();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Subject = "google-subject-of-ada-000000000001";
    private const string OtherSubject = "google-subject-of-another-00000002";
    private const string WrongPassword = "Wrong-Password-No-002";
    private const int FailuresThatLock = 5;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static void ShouldReturnToSignIn(HttpResponseMessage answer, string code)
    {
        string location = GoogleFlow.LocationOf(response: answer);
        location.ShouldBe(expected: $"{GoogleFlow.SignInPage}?{GoogleResultCodes.QueryName}={code}");
        Dictionary<string, StringValues> query = GoogleFlow.QueryOf(address: location);
        query.Keys.ShouldBe(expected: [GoogleResultCodes.QueryName]);
    }

    private static void ShouldOpenAndStartNothing(HttpResponseMessage answer)
    {
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        GoogleFlow.Sets(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeFalse();
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
    }

    private static GooglePendingSignUp? PendingSignUpOf(WebApplicationFactory<Program> host, HttpResponseMessage answer)
    {
        string header = GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.PendingSignUpCookie)
                .ShouldNotBeNull();
        var request = new DefaultHttpContext();
        request.Request.Headers.Cookie =
                $"{GoogleFlow.PendingSignUpCookie}={GoogleFlow.CookieValueOf(setCookie: header)}";
        return host.Services.GetRequiredService<GoogleCookies>().ReadPendingSignUp(httpContext: request);
    }

    private static async Task<SignInMethodsDto> MethodsOfAsync(WebApplicationFactory<Program> host, Guid accountId)
    {
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore store = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        SignInMethodsDto? methods = await store.GetSignInMethodsAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                cancellationToken: Token);
        return methods.ShouldNotBeNull();
    }

    private static async Task<AccountDto?> FindByLoginAsync(WebApplicationFactory<Program> host, string subject)
    {
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore store = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        return await store.FindByLoginAsync(
                provider: AccountLoginProviders.Google,
                providerKey: subject,
                cancellationToken: Token);
    }

    private static async Task AddLinkAsync(WebApplicationFactory<Program> host, Guid accountId, string subject)
    {
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore store = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        LoginChangeResultDto result = await store.AddLoginAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                providerKey: subject,
                securityStamp: await TestAccounts.SecurityStampOfAsync(factory: host, accountId: accountId),
                cancellationToken: Token);
        result.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
    }

    private static async Task RemoveLinkAsync(WebApplicationFactory<Program> host, Guid accountId)
    {
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore store = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        LoginChangeResultDto result = await store.RemoveLoginAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                securityStamp: await TestAccounts.SecurityStampOfAsync(factory: host, accountId: accountId),
                cancellationToken: Token);
        result.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
    }

    private static async Task<HttpStatusCode> PostPasswordAsync(HttpClient client, string password)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignIn,
                value: new SignInRequestDto(email: Email, password: password),
                cancellationToken: Token);
        return response.StatusCode;
    }

    private static async Task<HttpStatusCode[]> PostWrongPasswordsAsync(HttpClient client, int times)
    {
        List<HttpStatusCode> statuses = [];
        foreach (int unused in Enumerable.Range(start: 0, count: times))
        {
            statuses.Add(item: await PostPasswordAsync(client: client, password: WrongPassword));
        }

        return [.. statuses];
    }

    /// <summary>
    /// An interceptor of the context of the host that runs a step of the test once, between the two reads by
    /// which an account is found by its link: after the link was read, and before the account is. Both reads are
    /// those of one context: the mail worker of the host reads accounts too, in a context of its own. The
    /// interceptor changes nothing else.
    /// </summary>
    private sealed class LookUpSeam : DbCommandInterceptor
    {
        /// <inheritdoc />
        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
                DbCommand command,
                CommandEventData eventData,
                InterceptionResult<DbDataReader> result,
                CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains(value: LinkTable, comparisonType: StringComparison.Ordinal))
            {
                _linkReader = eventData.Context;
            }
            else if (_linkReader is not null
                    && ReferenceEquals(objA: _linkReader, objB: eventData.Context)
                    && command.CommandText.Contains(value: AccountTable, comparisonType: StringComparison.Ordinal)
                    && Interlocked.Exchange(location1: ref _step, value: null) is Func<Task> step)
            {
                await step();
                HasRun = true;
            }

            return result;
        }

        /// <summary>Gets a value indicating whether the step has run.</summary>
        internal bool HasRun { get; private set; }

        /// <summary>Sets the step for the next look-up, which takes it away.</summary>
        internal void Arm(Func<Task> step)
        {
            _linkReader = null;
            _step = step;
        }

        internal void AddTo(IServiceCollection services)
        {
            services.ConfigureDbContext<ResumeDbContext>(
                    optionsAction: options => options.AddInterceptors(this),
                    optionsLifetime: ServiceLifetime.Singleton);
        }

        private const string LinkTable = "FROM \"account_login\"";
        private const string AccountTable = "FROM \"account\"";

        private Func<Task>? _step;
        private DbContext? _linkReader;
    }
}
