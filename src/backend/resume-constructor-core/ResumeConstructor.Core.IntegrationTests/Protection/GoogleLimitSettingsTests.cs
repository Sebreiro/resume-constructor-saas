using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// Proofs of the settings of the three limits of the Google sign-in, per client address: the limit of the route
/// that starts a sign-in, the limit of the callback and the limit of the sign-up with Google. A host whose permit
/// limit or window of one of them is not positive does not start, and the one failure it reports names the full
/// setting: none of the three limits can be switched off by a wrong number. The test class of each route proves
/// the limit of that route.
/// </summary>
public sealed class GoogleLimitSettingsTests
{
    /// <summary>
    /// A host whose permit limit of one Google limit is zero does not start, and the one failure it reports
    /// names that setting.
    /// </summary>
    /// <param name="limit">The name of the limit in the section <c>RateLimits</c>.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(GoogleStart)]
    [InlineData(GoogleCallback)]
    [InlineData(GoogleSignUp)]
    public async Task CreateClient_GoogleLimitPermitZero_FailsAndNamesTheSetting(string limit)
    {
        string key = $"RateLimits:{limit}:PermitLimit";
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(shared: shared, key: key, value: "0");

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(expected: key, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host whose window of one Google limit is zero does not start, and the one failure it reports names that
    /// setting.
    /// </summary>
    /// <param name="limit">The name of the limit in the section <c>RateLimits</c>.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(GoogleStart)]
    [InlineData(GoogleCallback)]
    [InlineData(GoogleSignUp)]
    public async Task CreateClient_GoogleLimitWindowZero_FailsAndNamesTheSetting(string limit)
    {
        string key = $"RateLimits:{limit}:Window";
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: key,
                value: "00:00:00");

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(expected: key, caseSensitivity: Case.Sensitive);
    }

    private const string GoogleStart = "GoogleStart";
    private const string GoogleCallback = "GoogleCallback";
    private const string GoogleSignUp = "GoogleSignUp";

    private static WebApplicationFactory<Program> WithSetting(ResumeApiFactory shared, string key, string value)
    {
        return shared.WithWebHostBuilder(configuration: builder => builder.UseSetting(key: key, value: value));
    }
}
