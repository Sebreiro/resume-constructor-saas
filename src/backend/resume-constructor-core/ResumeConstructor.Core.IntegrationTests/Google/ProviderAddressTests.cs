using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using ResumeConstructor.Core.Integration.Abstractions.Identity;
using ResumeConstructor.Core.Integration.Google;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of which addresses of a provider's own document the client follows. A Production host has an
/// <c>https</c> authority, and a handler of the test answers in place of the provider, so a test can send a
/// discovery document the stand-in never sends. Nothing leaves the process.
/// </summary>
public sealed class ProviderAddressTests
{
    /// <summary>
    /// A discovery document that names only <c>https</c> addresses is used: a sign-in starts at its authorize
    /// endpoint. It shows that the refusals of the other test come from the plain address and nothing else.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_EveryAddressHttps_ReturnsAnAddressOfTheAuthorizeEndpoint()
    {
        var documents = new ProviderDocuments(plainMember: null);

        IdentityRequestDto? request = await StartAsync(documents: documents);

        request.ShouldNotBeNull().Address.ShouldStartWith(
                expected: $"https://{ProviderHost}/{AuthorizeMember}?",
                customMessage: null,
                caseSensitivity: Case.Sensitive);
        documents.PlainRequests.ShouldBeEmpty();
    }

    /// <summary>
    /// Under an <c>https</c> authority a discovery document that names one plain <c>http</c> address is not
    /// used, whichever address it is: no sign-in starts, and nothing is asked at the plain address. So whoever
    /// could change the document cannot move the keys, the browser or the client secret to an open line.
    /// </summary>
    /// <param name="plainMember">The member of the document that names a plain address.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(KeysMember)]
    [InlineData(AuthorizeMember)]
    [InlineData(TokenMember)]
    public async Task StartAsync_OneAddressPlain_ReturnsNullAndAsksNothingThere(string plainMember)
    {
        var documents = new ProviderDocuments(plainMember: plainMember);

        IdentityRequestDto? request = await StartAsync(documents: documents);

        request.ShouldBeNull();
        documents.PlainRequests.ShouldBeEmpty();
    }

    private const string ProviderHost = "accounts.google.com";
    private const string KeysMember = "jwks_uri";
    private const string AuthorizeMember = "authorization_endpoint";
    private const string TokenMember = "token_endpoint";
    private const string RedirectAddress = "https://app.test/api/account/google/callback";

    /// <summary>Starts a sign-in on a Production host whose provider answers with the given documents.</summary>
    private static async Task<IdentityRequestDto?> StartAsync(ProviderDocuments documents)
    {
        await using var host = new ResumeApiFactory(
                environment: Environments.Production,
                testServices: documents.AddTo);
        IIdentityProvider provider = host.Services.GetService<IIdentityProvider>().ShouldNotBeNull();
        return await provider.StartAsync(
                redirectAddress: RedirectAddress,
                cancellationToken: TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// The documents of a provider: its discovery document, in which one member may name a plain address, and a
    /// key set with one key. A test adds it to the services of its host, where it answers every call of the
    /// client and keeps the address of each request that was not sent over <c>https</c>.
    /// </summary>
    private sealed class ProviderDocuments
    {
        internal ProviderDocuments(string? plainMember)
        {
            _plainMember = plainMember;
        }

        internal ConcurrentQueue<string> PlainRequests { get; } = new();

        internal void AddTo(IServiceCollection services)
        {
            services.AddHttpClient(name: GoogleRegistration.HttpClientName)
                    .ConfigurePrimaryHttpMessageHandler(configureHandler: () => new Handler(documents: this));
        }

        private const string JsonType = "application/json";

        private readonly string? _plainMember;

        private static string KeySet()
        {
            using var key = RSA.Create(keySizeInBits: 2048);
            RSAParameters parameters = key.ExportParameters(includePrivateParameters: false);
            var entry = new JsonObject
            {
                ["kty"] = "RSA",
                ["use"] = "sig",
                ["alg"] = "RS256",
                ["kid"] = "key-of-the-test",
                ["n"] = Base64UrlEncoder.Encode(inArray: parameters.Modulus),
                ["e"] = Base64UrlEncoder.Encode(inArray: parameters.Exponent),
            };
            return new JsonObject { ["keys"] = new JsonArray(entry) }.ToJsonString();
        }

        private string Discovery()
        {
            return new JsonObject
            {
                ["issuer"] = $"https://{ProviderHost}",
                [KeysMember] = AddressOf(member: KeysMember),
                [AuthorizeMember] = AddressOf(member: AuthorizeMember),
                [TokenMember] = AddressOf(member: TokenMember),
            }.ToJsonString();
        }

        private string AddressOf(string member)
        {
            bool isPlain = string.Equals(a: member, b: _plainMember, comparisonType: StringComparison.Ordinal);
            return $"{(isPlain ? "http" : "https")}://{ProviderHost}/{member}";
        }

        private sealed class Handler : HttpMessageHandler
        {
            internal Handler(ProviderDocuments documents)
            {
                _documents = documents;
            }

            /// <inheritdoc />
            protected override Task<HttpResponseMessage> SendAsync(
                    HttpRequestMessage request,
                    CancellationToken cancellationToken)
            {
                Uri address = request.RequestUri.ShouldNotBeNull();
                if (!string.Equals(a: address.Scheme, b: Uri.UriSchemeHttps, comparisonType: StringComparison.Ordinal))
                {
                    _documents.PlainRequests.Enqueue(item: address.AbsoluteUri);
                }

                string content = address.AbsolutePath.EndsWith(
                        value: KeysMember,
                        comparisonType: StringComparison.Ordinal)
                        ? KeySet()
                        : _documents.Discovery();
                return Task.FromResult(result: new HttpResponseMessage(statusCode: HttpStatusCode.OK)
                {
                    Content = new StringContent(content: content, encoding: Encoding.UTF8, mediaType: JsonType),
                });
            }

            private readonly ProviderDocuments _documents;
        }
    }
}
