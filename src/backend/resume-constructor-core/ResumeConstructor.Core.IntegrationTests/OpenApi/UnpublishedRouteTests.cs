using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.OpenApi;

/// <summary>
/// Tests of the routes of a sign-in with Google that the published contract leaves out. The callback is no
/// request of the app: the identity provider sends a browser to it, and its answer is a redirect a client
/// cannot read. The routes of the Google stand-in are no part of the product. So the document the host serves
/// holds neither, while the host maps the callback, as a <c>GET</c> that is answered without the request
/// header of the app.
/// </summary>
public sealed class UnpublishedRouteTests
{
    /// <summary>
    /// The document the host serves holds no path of the callback, and its text nowhere names the callback.
    /// The route that starts a sign-in, which the app calls, is there.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_HoldsNoCallbackPath()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = host.CreateClient();

        string text = await GetDocumentTextAsync(client: client);

        string[] paths = PathsOf(text: text);
        paths.Contains(value: ApiRoutes.AccountGoogleStart, comparer: StringComparer.Ordinal).ShouldBeTrue();
        paths.Contains(value: ApiRoutes.AccountGoogleCallback, comparer: StringComparer.OrdinalIgnoreCase)
                .ShouldBeFalse();
        paths.Where(predicate: path => Holds(text: path, value: CallbackWord)).ShouldBeEmpty();
        Holds(text: text, value: ApiRoutes.AccountGoogleCallback).ShouldBeFalse();
    }

    /// <summary>
    /// The document the host serves holds no path of the Google stand-in, although the host of the tests maps
    /// the stand-in: every path is a path of the product, under <c>/api/</c>, and the text of the document
    /// nowhere names the stand-in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_HoldsNoStandInPath()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = host.CreateClient();

        string text = await GetDocumentTextAsync(client: client);
        using HttpResponseMessage standIn = await client.GetAsync(
                requestUri: StandInConfigurationPath,
                cancellationToken: Token);

        standIn.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        string[] paths = PathsOf(text: text);
        paths.ShouldNotBeEmpty();
        paths.Where(predicate: path => !path.StartsWith(value: ApiPrefix, comparisonType: StringComparison.Ordinal))
                .ShouldBeEmpty();
        Holds(text: text, value: StandInWord).ShouldBeFalse();
    }

    /// <summary>
    /// The host maps the callback once, for <c>GET</c> and for no other method: a browser that comes back from
    /// the identity provider can only send a <c>GET</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Endpoints_OfTheHost_MapTheCallbackAsAGetOnly()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = host.CreateClient();
        EndpointDataSource routes = host.Services.GetRequiredService<EndpointDataSource>();

        RouteEndpoint[] callbacks =
        [
            .. routes.Endpoints.OfType<RouteEndpoint>().Where(predicate: endpoint => string.Equals(
                    a: endpoint.RoutePattern.RawText,
                    b: ApiRoutes.AccountGoogleCallback,
                    comparisonType: StringComparison.OrdinalIgnoreCase)),
        ];

        RouteEndpoint callback = callbacks.ShouldHaveSingleItem();
        IReadOnlyList<string> methods = callback.Metadata.GetMetadata<IHttpMethodMetadata>()
                .ShouldNotBeNull()
                .HttpMethods;
        methods.ShouldBe(expected: [HttpMethod.Get.Method]);
        using var post = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountGoogleCallback);
        using HttpResponseMessage posted = await client.SendAsync(request: post, cancellationToken: Token);
        posted.StatusCode.ShouldBe(expected: HttpStatusCode.MethodNotAllowed);
    }

    /// <summary>
    /// The callback is answered without the request header of the app, which a browser that comes from another
    /// site cannot send: the answer is the redirect of the callback, here with the result <c>failed</c> since
    /// the browser has no flow cookie, and not the refusal 400 of a changing request without the header.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetCallback_WithoutTheRequestHeader_IsAnswered()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        client.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: ApiRoutes.AccountGoogleCallback + CallbackQuery,
                cancellationToken: Token);

        GoogleFlow.LocationOf(response: answer).ShouldBe(
                expected: $"{GoogleFlow.SignInPage}?{GoogleResultCodes.QueryName}={GoogleResultCodes.Failed}");
    }

    private const string DocumentPath = "/openapi/v1.json";
    private const string PathsMember = "paths";
    private const string ApiPrefix = "/api/";
    private const string CallbackWord = "callback";
    private const string StandInWord = "stand-in";
    private const string StandInConfigurationPath = "/dev/google-stand-in/.well-known/openid-configuration";
    private const string CallbackQuery = "?code=a-code&state=a-state";

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static bool Holds(string text, string value)
    {
        return text.Contains(value: value, comparisonType: StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string> GetDocumentTextAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(requestUri: DocumentPath, cancellationToken: Token);
        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        return await response.Content.ReadAsStringAsync(cancellationToken: Token);
    }

    private static string[] PathsOf(string text)
    {
        JsonObject document = JsonNode.Parse(json: text).ShouldNotBeNull().AsObject();
        JsonObject paths = document[PathsMember].ShouldNotBeNull().AsObject();
        return [.. paths.Select(selector: path => path.Key)];
    }
}
