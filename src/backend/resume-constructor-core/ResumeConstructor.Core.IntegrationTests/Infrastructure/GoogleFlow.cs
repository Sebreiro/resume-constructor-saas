using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using ResumeConstructor.Core.API.Abstractions;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The steps of a sign-in with Google as a browser takes them, which the tests of the flow share. A test gets
/// a client that behaves like one browser, starts a sign-in through the start route and reads the address of
/// the identity provider; <see cref="StandInPage"/> then signs in at the page of the stand-in.
/// </summary>
internal static class GoogleFlow
{
    /// <summary>The wire name of the purpose of a sign-in, as the body of the start route carries it.</summary>
    internal const string SignInPurpose = "SignIn";

    /// <summary>The name of the member of the body of the start route that holds the purpose.</summary>
    internal const string PurposeMember = "purpose";

    /// <summary>The name of the member of the body of the start route that holds the return path.</summary>
    internal const string ReturnToMember = "returnTo";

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
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleStart,
                value: SignInBody(returnTo: returnTo),
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        JsonNode? body = await response.Content.ReadFromJsonAsync<JsonNode>(
                cancellationToken: TestContext.Current.CancellationToken);
        return body.ShouldNotBeNull()[AddressMember].ShouldNotBeNull().GetValue<string>();
    }

    /// <summary>
    /// Makes the body of a start for a sign-in: the purpose, and the return path only when one is given, so a
    /// start without a return path sends no such member.
    /// </summary>
    /// <param name="returnTo">The path of the app the visitor wanted to open, or nothing.</param>
    /// <returns>The body of the request.</returns>
    internal static JsonObject SignInBody(string? returnTo = null)
    {
        var body = new JsonObject { [PurposeMember] = SignInPurpose };
        if (returnTo is not null)
        {
            body[ReturnToMember] = returnTo;
        }

        return body;
    }

    private const string AddressMember = "address";
}
