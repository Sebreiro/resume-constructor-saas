using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// Proofs of the greatest size of a request body, on the real host: a body of more than 24576 bytes is answered
/// 413 as a problem body and never reaches a route, whether the request says its length or not, and a body of
/// exactly that size is answered by its route. Each body is a sign-in request, made longer with blanks after
/// the JSON object, so a body that reaches the route is answered 401.
/// </summary>
public sealed class RequestBodyLimitTests
{
    /// <summary>
    /// A body one byte over the limit answers 413 as <c>application/problem+json</c> with a <c>traceId</c> and
    /// no <c>code</c>, for a request that says its length and for one that does not.
    /// </summary>
    /// <param name="saysItsLength">Whether the request carries the length of its body.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostAccountRoute_BodyOverTheLimit_Returns413(bool saysItsLength)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpContent content = SignInBody(byteCount: MaxBodyBytes + 1, saysItsLength: saysItsLength);

        using HttpResponseMessage response = await client.PostAsync(
                requestUri: ApiRoutes.AccountSignIn,
                content: content,
                cancellationToken: Token);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.RequestEntityTooLarge);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: ProblemMediaType);
        JsonObject body = await ReadBodyAsync(response: response);
        body["status"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: (int)HttpStatusCode.RequestEntityTooLarge);
        body["traceId"].ShouldNotBeNull().GetValue<string>().ShouldNotBeNullOrWhiteSpace();
        body.ContainsKey(propertyName: "code").ShouldBeFalse();
        body.ContainsKey(propertyName: "detail").ShouldBeFalse();
    }

    /// <summary>
    /// A body of exactly the limit reaches its route, for a request that says its length and for one that does
    /// not: the sign-in route answers 401 with the code <c>InvalidCredentials</c> for the address without an
    /// account.
    /// </summary>
    /// <param name="saysItsLength">Whether the request carries the length of its body.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostAccountRoute_BodyOfTheLimit_ReachesTheRoute(bool saysItsLength)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpContent content = SignInBody(byteCount: MaxBodyBytes, saysItsLength: saysItsLength);

        using HttpResponseMessage response = await client.PostAsync(
                requestUri: ApiRoutes.AccountSignIn,
                content: content,
                cancellationToken: Token);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        JsonObject body = await ReadBodyAsync(response: response);
        body["code"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "InvalidCredentials");
    }

    private const int MaxBodyBytes = 24576;
    private const string JsonMediaType = "application/json";
    private const string ProblemMediaType = "application/problem+json";
    private const string SignIn = """{"email":"ada.lovelace@example.test","password":"Some-Password-No-001"}""";

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    /// <summary>
    /// Makes a sign-in body of exactly the given number of bytes: the JSON object, then blanks. The body either
    /// carries its length, as a browser sends it, or is written as a stream without one.
    /// </summary>
    private static HttpContent SignInBody(int byteCount, bool saysItsLength)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(s: SignIn.PadRight(totalWidth: byteCount));
        bytes.Length.ShouldBe(expected: byteCount);
        HttpContent content = saysItsLength ? new ByteArrayContent(content: bytes) : new StreamedContent(bytes: bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(mediaType: JsonMediaType);
        content.Headers.ContentLength.HasValue.ShouldBe(expected: saysItsLength);
        return content;
    }

    private static async Task<JsonObject> ReadBodyAsync(HttpResponseMessage response)
    {
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        return JsonNode.Parse(json: text).ShouldNotBeNull().AsObject();
    }

    /// <summary>A request body that is written as a stream and does not tell its length.</summary>
    private sealed class StreamedContent : HttpContent
    {
        /// <summary>Initializes a new instance of the <see cref="StreamedContent"/> class.</summary>
        /// <param name="bytes">The bytes of the body.</param>
        internal StreamedContent(byte[] bytes)
        {
            _bytes = bytes;
        }

        /// <inheritdoc />
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            return stream.WriteAsync(buffer: _bytes.AsMemory(), cancellationToken: CancellationToken.None).AsTask();
        }

        /// <inheritdoc />
        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }

        private readonly byte[] _bytes;
    }
}
