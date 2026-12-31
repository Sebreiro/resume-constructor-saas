using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Hosting;

/// <summary>
/// Proofs of the start refusal of the session cookie, on the real host: a host outside the Development
/// environment starts only when the setting <c>Session:CookieSecure</c> is <c>Always</c>, so no such host issues
/// a session cookie that a browser would send over plain HTTP. A host that is refused does not start, and the
/// error names the setting and never the value it was given. A Development host starts with a cookie that
/// follows the request, because the local run is on plain HTTP.
/// </summary>
public sealed class SessionStartupTests
{
    /// <summary>
    /// A Production host whose cookie follows the request does not start. The error has one failure, which
    /// names the setting <c>Session:CookieSecure</c> and does not repeat the value it was given.
    /// </summary>
    [Fact]
    public void CreateClient_ProductionWithCookieSecureSameAsRequest_FailsAndNamesTheSetting()
    {
        using var shared = new ResumeApiFactory(environment: Environments.Production);
        using WebApplicationFactory<Program> factory = WithCookieSecure(shared: shared, value: SameAsRequest);

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        ShouldNameOnlyTheSetting(exception: exception, value: SameAsRequest);
    }

    /// <summary>
    /// A Production host whose cookie never carries <c>Secure</c> does not start either: every value other than
    /// <c>Always</c> is refused. The error names the setting and does not repeat the value it was given.
    /// </summary>
    [Fact]
    public void CreateClient_ProductionWithCookieSecureNone_FailsAndNamesTheSetting()
    {
        using var shared = new ResumeApiFactory(environment: Environments.Production);
        using WebApplicationFactory<Program> factory = WithCookieSecure(shared: shared, value: None);

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        ShouldNameOnlyTheSetting(exception: exception, value: None);
    }

    /// <summary>
    /// A Production host whose cookie always carries <c>Secure</c> starts: the service status route answers.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_ProductionWithCookieSecureAlways_Starts()
    {
        await using var shared = new ResumeApiFactory(environment: Environments.Production);
        await using WebApplicationFactory<Program> factory = WithCookieSecure(shared: shared, value: Always);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: Token);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A Development host whose cookie follows the request starts: the service status route answers. The local
    /// run needs that value, because it is on plain HTTP.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_DevelopmentWithCookieSecureSameAsRequest_Starts()
    {
        await using var shared = new ResumeApiFactory(environment: Environments.Development);
        await using WebApplicationFactory<Program> factory = WithCookieSecure(shared: shared, value: SameAsRequest);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: Token);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// The refusal is not about one environment name: a Staging host whose cookie follows the request does not
    /// start, as every host outside Development does not, and the error names the setting.
    /// </summary>
    [Fact]
    public void CreateClient_StagingWithCookieSecureSameAsRequest_Fails()
    {
        using var shared = new ResumeApiFactory(environment: Environments.Staging);
        using WebApplicationFactory<Program> factory = WithCookieSecure(shared: shared, value: SameAsRequest);

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        ShouldNameOnlyTheSetting(exception: exception, value: SameAsRequest);
    }

    private const string CookieSecureKey = "Session:CookieSecure";
    private const string LifetimeKey = "Session:Lifetime";
    private const string Always = "Always";
    private const string SameAsRequest = "SameAsRequest";
    private const string None = "None";

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static WebApplicationFactory<Program> WithCookieSecure(ResumeApiFactory shared, string value)
    {
        return shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: CookieSecureKey, value: value));
    }

    private static void ShouldNameOnlyTheSetting(OptionsValidationException exception, string value)
    {
        string failure = exception.Failures.ShouldHaveSingleItem();

        failure.ShouldContain(expected: CookieSecureKey, caseSensitivity: Case.Sensitive);
        failure.ShouldNotContain(expected: value, caseSensitivity: Case.Insensitive);
        failure.ShouldNotContain(expected: LifetimeKey, caseSensitivity: Case.Sensitive);
    }
}
