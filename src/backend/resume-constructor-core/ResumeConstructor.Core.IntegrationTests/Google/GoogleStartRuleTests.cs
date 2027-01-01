using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.Integration.Google;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the start rules of the Google settings, on the real host: a host whose settings of the identity
/// provider are wrong or missing does not start, and the error names the setting and never its value. Outside
/// the Development environment the provider must be <c>Google</c>, the client id and the client secret must be
/// given, and the authority must be an absolute <c>https</c> address. In Development the provider is
/// <c>Google</c> or <c>StandIn</c>, and the authority and the two client values must be given. Every test
/// reads the refusal of the client of the identity provider itself, apart from a refusal of the stand-in.
/// </summary>
public sealed class GoogleStartRuleTests
{
    /// <summary>
    /// A host outside the Development environment whose settings name the stand-in does not start, and the one
    /// failure names the setting <c>Google:Provider</c>: no setting allows the stand-in there.
    /// </summary>
    /// <param name="environment">The environment of the host.</param>
    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void CreateClient_OutsideDevelopmentWithTheStandIn_FailsAndNamesTheSetting(string environment)
    {
        using var host = new ResumeApiFactory(environment: environment);
        using WebApplicationFactory<Program> factory = With(host: host, key: ProviderKey, value: StandIn);

        ShouldNameOnly(failures: RefusalOf(factory: factory), key: ProviderKey);
    }

    /// <summary>
    /// A host outside the Development environment with no client id does not start, and the one failure names
    /// the setting <c>Google:ClientId</c>. A value made of blanks counts as missing.
    /// </summary>
    [Fact]
    public void CreateClient_OutsideDevelopmentWithoutTheClientId_FailsAndNamesTheSetting()
    {
        using var host = new ResumeApiFactory(environment: Environments.Production);
        using WebApplicationFactory<Program> factory = With(host: host, key: ClientIdKey, value: Blank);

        ShouldNameOnly(failures: RefusalOf(factory: factory), key: ClientIdKey);
    }

    /// <summary>
    /// A host outside the Development environment with no client secret does not start, and the one failure
    /// names the setting <c>Google:ClientSecret</c>. A value made of blanks counts as missing.
    /// </summary>
    [Fact]
    public void CreateClient_OutsideDevelopmentWithoutTheClientSecret_FailsAndNamesTheSetting()
    {
        using var host = new ResumeApiFactory(environment: Environments.Production);
        using WebApplicationFactory<Program> factory = With(host: host, key: ClientSecretKey, value: Blank);

        ShouldNameOnly(failures: RefusalOf(factory: factory), key: ClientSecretKey);
    }

    /// <summary>
    /// A host outside the Development environment whose authority is not an absolute <c>https</c> address does
    /// not start: the keys and the tokens of the provider would come over a connection that anybody on the way
    /// can change. The one failure names the setting <c>Google:Authority</c> and asks for <c>https</c>.
    /// </summary>
    /// <param name="authority">The value of the setting: a plain address, a relative one or nothing.</param>
    [Theory]
    [InlineData("http://accounts.google.test")]
    [InlineData("accounts.google.test/identity")]
    [InlineData("")]
    public void CreateClient_OutsideDevelopmentWithAPlainAuthority_FailsAndNamesTheSetting(string authority)
    {
        using var host = new ResumeApiFactory(environment: Environments.Production);
        using WebApplicationFactory<Program> factory = With(host: host, key: AuthorityKey, value: authority);

        string failure = ShouldNameOnly(failures: RefusalOf(factory: factory), key: AuthorityKey);

        failure.ShouldContain(expected: "https", caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host outside the Development environment with the provider <c>Google</c>, an <c>https</c> authority and
    /// the two client values starts: the service status route answers. A slash at the end of the authority
    /// changes nothing.
    /// </summary>
    /// <param name="environment">The environment of the host.</param>
    /// <param name="authority">The value of the setting <c>Google:Authority</c>.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Production", "https://accounts.google.test")]
    [InlineData("Staging", "https://accounts.google.test/")]
    public async Task CreateClient_OutsideDevelopmentWithTheRealSettings_Starts(
            string environment,
            string authority)
    {
        await using var host = new ResumeApiFactory(environment: environment);
        await using WebApplicationFactory<Program> factory = With(host: host, key: AuthorityKey, value: authority);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: Token);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A Development host that uses the stand-in and lacks the authority or one of the two client values does
    /// not start, and the one failure of the client names that setting.
    /// </summary>
    /// <param name="key">The setting the host is given as blank.</param>
    [Theory]
    [InlineData(AuthorityKey)]
    [InlineData(ClientIdKey)]
    [InlineData(ClientSecretKey)]
    public void CreateClient_DevelopmentWithTheStandInWithoutItsValues_FailsAndNamesTheSetting(string key)
    {
        using var host = new ResumeApiFactory();
        using WebApplicationFactory<Program> factory = With(host: host, key: key, value: Blank);

        ShouldNameOnly(failures: RefusalOf(factory: factory), key: key);
    }

    /// <summary>
    /// A Development host with the provider <c>Google</c> needs the two client values as every host of that
    /// provider does: without one of them it does not start, and the one failure names that setting.
    /// </summary>
    /// <param name="key">The setting the host is given as blank.</param>
    [Theory]
    [InlineData(ClientIdKey)]
    [InlineData(ClientSecretKey)]
    public void CreateClient_DevelopmentWithGoogleWithoutAClientValue_FailsAndNamesTheSetting(string key)
    {
        using var host = new ResumeApiFactory();
        using WebApplicationFactory<Program> factory = host.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: ProviderKey, value: Google);
            builder.UseSetting(key: key, value: Blank);
        });

        ShouldNameOnly(failures: RefusalOf(factory: factory), key: key);
    }

    /// <summary>
    /// A developer who sets the provider to <c>Google</c> and gives a client id and a client secret starts the
    /// local product with nothing else changed. The host then has no route of the stand-in: each of its four
    /// paths is an unknown path.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_DevelopmentWithGoogleAndTheClientValues_Starts()
    {
        await using var host = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = host.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: ProviderKey, value: Google);
            builder.UseSetting(key: ClientIdKey, value: GivenClientId);
            builder.UseSetting(key: ClientSecretKey, value: GivenClientSecret);
        });
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage status = await client.GetAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: Token);

        status.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        foreach (string path in _standInPages)
        {
            using HttpResponseMessage page = await client.GetAsync(requestUri: path, cancellationToken: Token);
            page.StatusCode.ShouldBe(expected: HttpStatusCode.NotFound);
        }

        using var form = new FormUrlEncodedContent(nameValueCollection: []);
        using HttpResponseMessage token = await client.PostAsync(
                requestUri: StandInTokenPath,
                content: form,
                cancellationToken: Token);
        token.StatusCode.ShouldBe(expected: HttpStatusCode.NotFound);
    }

    /// <summary>
    /// A host whose provider is neither <c>Google</c> nor <c>StandIn</c> does not start in any environment, and
    /// the one failure names the setting <c>Google:Provider</c>. The name is compared letter by letter, so a
    /// name in another letter case is unknown too.
    /// </summary>
    /// <param name="environment">The environment of the host.</param>
    /// <param name="provider">The value of the setting <c>Google:Provider</c>.</param>
    [Theory]
    [InlineData("Development", "AnotherProvider")]
    [InlineData("Development", "standin")]
    [InlineData("Development", "")]
    [InlineData("Production", "AnotherProvider")]
    [InlineData("Production", "google")]
    [InlineData("Staging", "")]
    public void CreateClient_UnknownProviderName_FailsAndNamesTheSetting(string environment, string provider)
    {
        using var host = new ResumeApiFactory(environment: environment);
        using WebApplicationFactory<Program> factory = With(host: host, key: ProviderKey, value: provider);

        ShouldNameOnly(failures: RefusalOf(factory: factory), key: ProviderKey);
    }

    /// <summary>
    /// A refusal holds no value of a setting. A host outside Development with an unknown provider and a plain
    /// authority, and with a client id and a client secret that are given, does not start: the two failures are
    /// reported together, and the error holds neither the provider, nor the authority, nor the client id, nor
    /// the client secret it was given.
    /// </summary>
    [Fact]
    public void CreateClient_AnyRefusal_HoldsNoValueOfASetting()
    {
        using var host = new ResumeApiFactory(environment: Environments.Production);
        using WebApplicationFactory<Program> factory = host.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: ProviderKey, value: GivenProvider);
            builder.UseSetting(key: AuthorityKey, value: GivenAuthority);
            builder.UseSetting(key: ClientIdKey, value: GivenClientId);
            builder.UseSetting(key: ClientSecretKey, value: GivenClientSecret);
        });

        Exception exception = Should.Throw<Exception>(actual: () => factory.CreateClient());

        string[] failures = FailuresOfTheClient(exception: exception);
        failures.Length.ShouldBe(expected: 2);
        failures.Count(predicate: failure => Names(failure: failure, key: ProviderKey)).ShouldBe(expected: 1);
        failures.Count(predicate: failure => Names(failure: failure, key: AuthorityKey)).ShouldBe(expected: 1);
        string[] values = [GivenProvider, GivenAuthority, GivenClientId, GivenClientSecret];
        foreach (string value in values)
        {
            exception.ToString().ShouldNotContain(expected: value, caseSensitivity: Case.Insensitive);
        }
    }

    private const string ProviderKey = "Google:Provider";
    private const string AuthorityKey = "Google:Authority";
    private const string ClientIdKey = "Google:ClientId";
    private const string ClientSecretKey = "Google:ClientSecret";

    private const string Google = "Google";
    private const string StandIn = "StandIn";
    private const string Blank = "  ";

    private const string GivenProvider = "provider-of-the-refusal-test";
    private const string GivenAuthority = "http://authority-of-the-refusal-test.test";
    private const string GivenClientId = "client-id-of-the-start-rule-test";
    private const string GivenClientSecret = "client-secret-of-the-start-rule-test";

    private const string StandInTokenPath = "/dev/google-stand-in/token";

    private static readonly string[] _keys = [ProviderKey, AuthorityKey, ClientIdKey, ClientSecretKey];

    private static readonly string[] _standInPages =
    [
        "/dev/google-stand-in/.well-known/openid-configuration",
        "/dev/google-stand-in/keys",
        "/dev/google-stand-in/authorize",
    ];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static WebApplicationFactory<Program> With(ResumeApiFactory host, string key, string value)
    {
        return host.WithWebHostBuilder(configuration: builder => builder.UseSetting(key: key, value: value));
    }

    private static string[] RefusalOf(WebApplicationFactory<Program> factory)
    {
        Exception exception = Should.Throw<Exception>(actual: () => factory.CreateClient());

        return FailuresOfTheClient(exception: exception);
    }

    private static string[] FailuresOfTheClient(Exception exception)
    {
        IEnumerable<Exception> thrown = exception is AggregateException aggregate
                ? aggregate.Flatten().InnerExceptions
                : [exception];
        OptionsValidationException refusal = thrown
                .OfType<OptionsValidationException>()
                .Where(predicate: candidate => candidate.OptionsType == typeof(GoogleOptions))
                .ShouldHaveSingleItem();
        return [.. refusal.Failures];
    }

    private static string ShouldNameOnly(string[] failures, string key)
    {
        string failure = failures.ShouldHaveSingleItem();

        failure.ShouldContain(expected: key, caseSensitivity: Case.Sensitive);
        foreach (string other in _keys.Where(predicate: candidate => !Names(failure: candidate, key: key)))
        {
            failure.ShouldNotContain(expected: other, caseSensitivity: Case.Sensitive);
        }

        return failure;
    }

    private static bool Names(string failure, string key)
    {
        return failure.Contains(value: key, comparisonType: StringComparison.Ordinal);
    }
}
