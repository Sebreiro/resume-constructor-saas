using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The steps of a sign-in with Google as a browser takes them, which the tests of the flow share. A test gets
/// a client that behaves like one browser, starts a sign-in through the start route and reads the address of
/// the identity provider; <see cref="StandInPage"/> then signs in at the page of the stand-in, and the browser
/// is sent to the callback. The helpers also read what an answer of the callback tells a browser: where it is
/// sent and which cookies it gets or loses.
/// </summary>
internal static class GoogleFlow
{
    /// <summary>The wire name of the purpose of a sign-in, as the body of the start route carries it.</summary>
    internal const string SignInPurpose = "SignIn";

    /// <summary>
    /// The wire name of the purpose of a connect, with which a signed-in user links a Google account to the
    /// account of the session.
    /// </summary>
    internal const string ConnectPurpose = "Connect";

    /// <summary>The name of the member of the body of the start route that holds the purpose.</summary>
    internal const string PurposeMember = "purpose";

    /// <summary>The name of the member of the body of the start route that holds the return path.</summary>
    internal const string ReturnToMember = "returnTo";

    /// <summary>The public address of every test host, under which every page of the app lies.</summary>
    internal const string PublicAddress = "https://app.test";

    /// <summary>The address of the sign-in page of the app on a test host.</summary>
    internal const string SignInPage = PublicAddress + "/sign-in";

    /// <summary>The address of the page of the app that finishes a sign-up with Google, on a test host.</summary>
    internal const string SignUpPage = PublicAddress + "/sign-up/google";

    /// <summary>The address of the account page of the app on a test host, where a connect ends.</summary>
    internal const string AccountPage = PublicAddress + "/account";

    /// <summary>The name of the value of an address of the app that holds the return path.</summary>
    internal const string ReturnToName = "returnTo";

    /// <summary>The name of the flow cookie, which lives from the start of a sign-in to its callback.</summary>
    internal const string FlowCookie = "rc_google_flow";

    /// <summary>The name of the cookie of a pending sign-up with Google.</summary>
    internal const string PendingSignUpCookie = "rc_google_sign_up";

    /// <summary>The name of the session cookie.</summary>
    internal const string SessionCookie = "rc_session";

    /// <summary>The path of every cookie of a sign-in with Google.</summary>
    internal const string CookiePath = "/api/account/google";

    /// <summary>
    /// Makes a client that stands for one browser in a flow: it keeps the cookies of the answers and sends them
    /// again, by their paths, and it follows no redirect by itself, so a test reads each address the browser is
    /// sent to. Like every client of the factory it sends the request header.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <returns>The client. The test disposes it.</returns>
    internal static HttpClient CreateClient(WebApplicationFactory<Program> factory)
    {
        return factory.CreateClient(options: new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
        });
    }

    /// <summary>
    /// Starts a sign-in through the start route, expects the answer 200 and returns the address of the identity
    /// provider the answer holds. The body names the purpose of a sign-in, and the return path only when one is
    /// given. A client of <see cref="CreateClient"/> keeps the flow cookie of the answer.
    /// </summary>
    /// <param name="client">A client of the host under test.</param>
    /// <param name="returnTo">The path of the app the visitor wanted to open, or nothing.</param>
    /// <returns>A task whose result is the address the browser goes to.</returns>
    internal static async Task<string> StartAsync(HttpClient client, string? returnTo = null)
    {
        return await StartAsync(client: client, body: SignInBody(returnTo: returnTo));
    }

    /// <summary>
    /// Starts a flow through the start route with a given body, expects the answer 200 and returns the address
    /// of the identity provider the answer holds. A client of <see cref="CreateClient"/> keeps the flow cookie
    /// of the answer.
    /// </summary>
    /// <param name="client">A client of the host under test.</param>
    /// <param name="body">The body of the request, of <see cref="SignInBody"/> or <see cref="ConnectBody"/>.</param>
    /// <returns>A task whose result is the address the browser goes to.</returns>
    internal static async Task<string> StartAsync(HttpClient client, JsonObject body)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleStart,
                value: body,
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        JsonNode? answer = await response.Content.ReadFromJsonAsync<JsonNode>(
                cancellationToken: TestContext.Current.CancellationToken);
        return answer.ShouldNotBeNull()[AddressMember].ShouldNotBeNull().GetValue<string>();
    }

    /// <summary>
    /// Makes the body of a start for a sign-in: the purpose, and the return path only when one is given, so a
    /// start without a return path sends no such member.
    /// </summary>
    /// <param name="returnTo">The path of the app the visitor wanted to open, or nothing.</param>
    /// <returns>The body of the request.</returns>
    internal static JsonObject SignInBody(string? returnTo = null)
    {
        return BodyOf(purpose: SignInPurpose, returnTo: returnTo);
    }

    /// <summary>
    /// Makes the body of a start for a connect: the purpose, and a return path only when one is given. The app
    /// sends none with a connect; a test gives one to show that the product does not keep it.
    /// </summary>
    /// <param name="returnTo">A return path, or nothing.</param>
    /// <returns>The body of the request.</returns>
    internal static JsonObject ConnectBody(string? returnTo = null)
    {
        return BodyOf(purpose: ConnectPurpose, returnTo: returnTo);
    }

    /// <summary>
    /// Makes an account that is linked to a Google account, without a request: through the port that a sign-up
    /// with Google uses, taken from the services of the host. The account has a verified address, no password,
    /// the two consents of the current documents and <see cref="TestAccounts.Language"/>.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="email">The e-mail address of the account.</param>
    /// <param name="subject">The subject of the Google account the account is linked to.</param>
    /// <returns>A task whose result is the id of the account.</returns>
    internal static async Task<Guid> AddLinkedAccountAsync(
            WebApplicationFactory<Program> factory,
            string email,
            string subject)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountRestartStore store = scope.ServiceProvider.GetRequiredService<IAccountRestartStore>();
        DateTimeOffset now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        var account = new NewLinkedAccountDto(
                id: Guid.CreateVersion7(timestamp: now),
                email: email,
                language: TestAccounts.Language,
                consents:
                [
                    new AccountConsentDto(kind: DocumentKind.Terms, version: TestAccounts.DocumentVersion),
                    new AccountConsentDto(kind: DocumentKind.Privacy, version: TestAccounts.PrivacyVersion),
                ],
                createdAt: now,
                loginProvider: AccountLoginProviders.Google,
                providerKey: subject);

        LinkedAccountOutcome outcome = await store.CreateLinkedAsync(
                account: account,
                cancellationToken: TestContext.Current.CancellationToken);

        outcome.ShouldBe(expected: LinkedAccountOutcome.Created);
        return account.Id;
    }

    /// <summary>
    /// Takes a browser through a whole sign-in with Google: the start, the form of the page of the stand-in
    /// with the button continue, and the callback the stand-in sends the browser to. It returns the answer of
    /// the callback, which the test disposes.
    /// </summary>
    /// <param name="client">A client of <see cref="CreateClient"/>.</param>
    /// <param name="email">The e-mail address typed into the page of the stand-in.</param>
    /// <param name="verified">Whether the stand-in says that the address is verified.</param>
    /// <param name="subject">The subject of the Google account, or nothing to let the stand-in derive one.</param>
    /// <param name="returnTo">The path of the app the visitor wanted to open, or nothing.</param>
    /// <returns>A task whose result is the answer of the callback.</returns>
    internal static async Task<HttpResponseMessage> SignInAsync(
            HttpClient client,
            string email,
            bool verified = true,
            string? subject = null,
            string? returnTo = null)
    {
        string address = await StartAsync(client: client, returnTo: returnTo);
        Uri callback = await StandInPage.SubmitAsync(
                client: client,
                address: address,
                email: email,
                verified: verified,
                subject: subject);
        return await CallbackAsync(client: client, address: callback);
    }

    /// <summary>
    /// Takes the browser of a signed-in user through a whole connect: the start with the purpose of a connect,
    /// the form of the page of the stand-in with the button continue, and the callback the stand-in sends the
    /// browser to. It returns the answer of the callback, which the test disposes. The client has to hold the
    /// session of the account that connects, or the start is refused and the helper fails.
    /// </summary>
    /// <param name="client">A client of <see cref="CreateClient"/> that is signed in.</param>
    /// <param name="email">The e-mail address typed into the page of the stand-in.</param>
    /// <param name="verified">Whether the stand-in says that the address is verified.</param>
    /// <param name="subject">The subject of the Google account, or nothing to let the stand-in derive one.</param>
    /// <returns>A task whose result is the answer of the callback.</returns>
    internal static async Task<HttpResponseMessage> ConnectAsync(
            HttpClient client,
            string email,
            bool verified = true,
            string? subject = null)
    {
        string address = await StartAsync(client: client, body: ConnectBody());
        Uri callback = await StandInPage.SubmitAsync(
                client: client,
                address: address,
                email: email,
                verified: verified,
                subject: subject);
        return await CallbackAsync(client: client, address: callback);
    }

    /// <summary>
    /// Takes a browser to the page that finishes a sign-up with Google: the start, the form of the page of the
    /// stand-in with the button continue, and the callback, which has to send the browser to that page and to
    /// give it the cookie of a pending sign-up. The address must be one no verified account holds, and the
    /// Google account one no account is linked to. A client of <see cref="CreateClient"/> keeps the cookie.
    /// </summary>
    /// <param name="client">A client of <see cref="CreateClient"/>.</param>
    /// <param name="email">The e-mail address typed into the page of the stand-in.</param>
    /// <param name="subject">The subject of the Google account, or nothing to let the stand-in derive one.</param>
    /// <returns>A task that completes when the browser holds the cookie of a pending sign-up.</returns>
    internal static async Task ReachConsentPageAsync(HttpClient client, string email, string? subject = null)
    {
        using HttpResponseMessage answer = await SignInAsync(client: client, email: email, subject: subject);

        LocationOf(response: answer).ShouldBe(expected: SignUpPage);
        Sets(response: answer, name: PendingSignUpCookie).ShouldBeTrue();
    }

    /// <summary>
    /// Makes the body of the route that finishes a sign-up with Google: the acceptance of the two documents,
    /// their version names and the language. Without arguments it is a body the product accepts: the
    /// acceptance, <see cref="TestAccounts.DocumentVersion"/> for the terms of service,
    /// <see cref="TestAccounts.PrivacyVersion"/> for the privacy policy and <see cref="TestAccounts.Language"/>.
    /// </summary>
    /// <param name="acceptsDocuments">Whether the visitor accepts the two documents.</param>
    /// <param name="termsVersion">The version name of the terms of service the visitor saw.</param>
    /// <param name="privacyVersion">The version name of the privacy policy the visitor saw.</param>
    /// <param name="language">The code of the language the visitor uses the app in.</param>
    /// <returns>The body of the request.</returns>
    internal static JsonObject SignUpBody(
            bool acceptsDocuments = true,
            string termsVersion = TestAccounts.DocumentVersion,
            string privacyVersion = TestAccounts.PrivacyVersion,
            string language = TestAccounts.Language)
    {
        return new JsonObject
        {
            [AcceptsDocumentsMember] = acceptsDocuments,
            [TermsVersionMember] = termsVersion,
            [PrivacyVersionMember] = privacyVersion,
            [LanguageMember] = language,
        };
    }

    /// <summary>
    /// Finishes a sign-up with Google as the page of the app does: it posts a body to the route that makes the
    /// account, with the cookies the client keeps. Without a body it posts the one of <see cref="SignUpBody"/>
    /// that the product accepts.
    /// </summary>
    /// <param name="client">A client of the host under test.</param>
    /// <param name="body">The body of the request, or nothing for a body the product accepts.</param>
    /// <returns>A task whose result is the answer of the route, which the test disposes.</returns>
    internal static async Task<HttpResponseMessage> AcceptAsync(HttpClient client, JsonObject? body = null)
    {
        return await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleSignUp,
                value: body ?? SignUpBody(),
                cancellationToken: TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Requests the callback as a browser does that an identity provider sent there: the path and the query of
    /// the given address, at the host under test, with the cookies the client keeps.
    /// </summary>
    /// <param name="client">A client of the host under test that follows no redirect by itself.</param>
    /// <param name="address">The address of the callback, with its query.</param>
    /// <returns>A task whose result is the answer of the callback, which the test disposes.</returns>
    internal static async Task<HttpResponseMessage> CallbackAsync(HttpClient client, Uri address)
    {
        return await client.GetAsync(
                requestUri: address.PathAndQuery,
                cancellationToken: TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Reads where an answer sends the browser and expects a redirect: the status 302 and the header
    /// <c>Location</c>, returned exactly as the answer wrote it.
    /// </summary>
    /// <param name="response">The answer of the callback.</param>
    /// <returns>The address of the redirect, as written.</returns>
    internal static string LocationOf(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(expected: HttpStatusCode.Redirect);
        return response.Headers.Location.ShouldNotBeNull().OriginalString;
    }

    /// <summary>Reads the values of the query of an address.</summary>
    /// <param name="address">An absolute address.</param>
    /// <returns>The values of the query by their names.</returns>
    internal static Dictionary<string, StringValues> QueryOf(string address)
    {
        return QueryHelpers.ParseQuery(queryString: new Uri(uriString: address).Query);
    }

    /// <summary>
    /// Finds the <c>Set-Cookie</c> header of an answer for one cookie. An answer sets or deletes a cookie at
    /// most once.
    /// </summary>
    /// <param name="response">The answer.</param>
    /// <param name="name">The name of the cookie.</param>
    /// <returns>The whole header, or nothing when the answer does not name the cookie.</returns>
    internal static string? SetCookieOf(HttpResponseMessage response, string name)
    {
        if (!response.Headers.TryGetValues(name: SetCookieHeader, values: out IEnumerable<string>? headers))
        {
            return null;
        }

        return headers.SingleOrDefault(predicate: header => header.StartsWith(
                value: name + "=",
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>Reads the value of the cookie of a <c>Set-Cookie</c> header.</summary>
    /// <param name="setCookie">The whole header.</param>
    /// <returns>The value of the cookie; empty when the header deletes the cookie.</returns>
    internal static string CookieValueOf(string setCookie)
    {
        string pair = setCookie.Split(separator: ';')[0];
        return pair[(pair.IndexOf(value: '=', comparisonType: StringComparison.Ordinal) + 1)..];
    }

    /// <summary>Reads one attribute of a <c>Set-Cookie</c> header, whatever its letter case.</summary>
    /// <param name="setCookie">The whole header.</param>
    /// <param name="attribute">The name of the attribute.</param>
    /// <returns>
    /// The value of the attribute, an empty text for an attribute without a value, or nothing when the header
    /// has no such attribute.
    /// </returns>
    internal static string? CookieAttributeOf(string setCookie, string attribute)
    {
        foreach (string part in setCookie.Split(separator: ';', options: StringSplitOptions.TrimEntries).Skip(count: 1))
        {
            int equals = part.IndexOf(value: '=', comparisonType: StringComparison.Ordinal);
            string name = equals < 0 ? part : part[..equals];
            if (string.Equals(a: name, b: attribute, comparisonType: StringComparison.OrdinalIgnoreCase))
            {
                return equals < 0 ? string.Empty : part[(equals + 1)..];
            }
        }

        return null;
    }

    /// <summary>Tells whether an answer gives the browser a cookie: it names the cookie with a value.</summary>
    /// <param name="response">The answer.</param>
    /// <param name="name">The name of the cookie.</param>
    /// <returns>True when the answer sets the cookie.</returns>
    internal static bool Sets(HttpResponseMessage response, string name)
    {
        return SetCookieOf(response: response, name: name) is string header
                && CookieValueOf(setCookie: header).Length > 0;
    }

    /// <summary>
    /// Tells whether an answer takes a cookie of the Google flow from the browser: it names the cookie with no
    /// value, with the path the cookie was set with and with a time of expiry that is long past.
    /// </summary>
    /// <param name="response">The answer.</param>
    /// <param name="name">The name of the cookie.</param>
    /// <returns>True when the answer deletes the cookie.</returns>
    internal static bool Deletes(HttpResponseMessage response, string name)
    {
        return SetCookieOf(response: response, name: name) is string header
                && CookieValueOf(setCookie: header).Length == 0
                && string.Equals(
                        a: CookieAttributeOf(setCookie: header, attribute: "path"),
                        b: CookiePath,
                        comparisonType: StringComparison.Ordinal)
                && CookieAttributeOf(setCookie: header, attribute: "expires") is string expires
                && expires.Contains(value: "1970", comparisonType: StringComparison.Ordinal);
    }

    /// <summary>
    /// Asks the session route who the browser is signed in as, with the cookies the client keeps.
    /// </summary>
    /// <param name="client">A client of the host under test.</param>
    /// <returns>
    /// A task whose result is the e-mail address of the account of the session, or nothing when the browser is
    /// signed out.
    /// </returns>
    internal static async Task<string?> SignedInEmailAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.AccountSession,
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        JsonNode body = (await response.Content.ReadFromJsonAsync<JsonNode>(
                cancellationToken: TestContext.Current.CancellationToken)).ShouldNotBeNull();
        string state = body[StateMember].ShouldNotBeNull().GetValue<string>();
        return string.Equals(a: state, b: SignedIn, comparisonType: StringComparison.Ordinal)
                ? body[EmailMember].ShouldNotBeNull().GetValue<string>()
                : null;
    }

    /// <summary>Finds the account of an address in the database of a host, through the account port.</summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="email">The e-mail address to look for.</param>
    /// <returns>A task whose result is the account, or nothing when the address has no account.</returns>
    internal static async Task<AccountDto?> FindAccountAsync(WebApplicationFactory<Program> factory, string email)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        return await accounts.FindByEmailAsync(
                email: email,
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private const string AddressMember = "address";
    private const string AcceptsDocumentsMember = "acceptsDocuments";
    private const string TermsVersionMember = "termsVersion";
    private const string PrivacyVersionMember = "privacyVersion";
    private const string LanguageMember = "language";
    private const string StateMember = "state";
    private const string EmailMember = "email";
    private const string SignedIn = "SignedIn";
    private const string SetCookieHeader = "Set-Cookie";

    private static JsonObject BodyOf(string purpose, string? returnTo)
    {
        var body = new JsonObject { [PurposeMember] = purpose };
        if (returnTo is not null)
        {
            body[ReturnToMember] = returnTo;
        }

        return body;
    }
}
