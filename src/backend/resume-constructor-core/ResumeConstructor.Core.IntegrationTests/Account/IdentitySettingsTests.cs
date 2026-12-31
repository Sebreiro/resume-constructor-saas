using System;
using System.Buffers.Binary;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs that Identity takes its numbers from the section <c>Account</c> of the settings of the host: the
/// iteration count of the password hash, the lockout of an account and the lifetimes of the two links; and that
/// a host with a count that is not positive does not start.
/// </summary>
public sealed class IdentitySettingsTests
{
    /// <summary>
    /// The stored password hash of a new account is in the version 3 format of Identity, names HMAC-SHA512 as
    /// its function, and holds the iteration count of the setting of the host, which is 1000 on a test host.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_ConfiguredIterations_AreInTheStoredHash()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        uint configured = factory.Services.GetRequiredService<IConfiguration>()
                .GetValue<uint>(key: "Account:PasswordHashIterations");

        await TestAccounts.SignUpAsync(client: client, email: Email);
        string? hash = await ReadPasswordHashAsync(factory: factory);

        hash.ShouldNotBeNull();
        byte[] bytes = Convert.FromBase64String(s: hash);
        bytes.Length.ShouldBeGreaterThan(expected: HeaderLength);
        bytes[FormatMarkerOffset].ShouldBe(expected: IdentityVersion3);
        ReadNumber(bytes: bytes, offset: FunctionOffset).ShouldBe(expected: HmacSha512);
        configured.ShouldBe(expected: TestHostIterations);
        ReadNumber(bytes: bytes, offset: IterationsOffset).ShouldBe(expected: configured);
    }

    /// <summary>
    /// A host with values of its own in the section <c>Account</c> gives them to Identity: the failed tries that
    /// lock an account and the time it stays locked, for new accounts too, the lifetime of the default token
    /// provider, which makes the verification link, and the lifetime of the provider named
    /// <c>PasswordReset</c>, which Identity uses for the reset link.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Options_AnyHost_TakeLockoutAndLifetimesFromTheSettings()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(
                configuration: UseOwnAccountSettings);

        IdentityOptions identity = factory.Services.GetRequiredService<IOptions<IdentityOptions>>().Value;
        TimeSpan verificationLifetime = factory.Services
                .GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value.TokenLifespan;
        TimeSpan resetLifetime = factory.Services
                .GetRequiredService<IOptions<PasswordResetTokenProviderOptions>>().Value.TokenLifespan;

        identity.Lockout.MaxFailedAccessAttempts.ShouldBe(expected: 3);
        identity.Lockout.DefaultLockoutTimeSpan.ShouldBe(expected: TimeSpan.FromMinutes(minutes: 7));
        identity.Lockout.AllowedForNewUsers.ShouldBeTrue();
        identity.Tokens.PasswordResetTokenProvider.ShouldBe(expected: "PasswordReset");
        identity.Tokens.ProviderMap.Keys.ShouldContain(expected: "PasswordReset", comparer: StringComparer.Ordinal);
        verificationLifetime.ShouldBe(expected: TimeSpan.FromHours(hours: 30));
        resetLifetime.ShouldBe(expected: TimeSpan.FromMinutes(minutes: 20));
    }

    /// <summary>
    /// A host whose setting <c>Account:PasswordHashIterations</c> is zero does not start, and the one failure it
    /// reports names that setting.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_IterationCountZero_FailsAndNamesTheSetting()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: "Account:PasswordHashIterations", value: "0"));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(
                expected: "Account:PasswordHashIterations",
                caseSensitivity: Case.Sensitive);
    }

    private const string Email = "grace.hopper@example.test";

    private const byte IdentityVersion3 = 0x01;
    private const uint HmacSha512 = 2;
    private const uint TestHostIterations = 1000;
    private const int FormatMarkerOffset = 0;
    private const int FunctionOffset = 1;
    private const int IterationsOffset = 5;
    private const int HeaderLength = 13;

    private static void UseOwnAccountSettings(IWebHostBuilder builder)
    {
        builder.UseSetting(key: "Account:LockoutMaxFailedAttempts", value: "3");
        builder.UseSetting(key: "Account:LockoutDuration", value: "00:07:00");
        builder.UseSetting(key: "Account:VerificationLinkLifetime", value: "1.06:00:00");
        builder.UseSetting(key: "Account:ResetLinkLifetime", value: "00:20:00");
    }

    private static uint ReadNumber(byte[] bytes, int offset)
    {
        return BinaryPrimitives.ReadUInt32BigEndian(source: bytes.AsSpan(start: offset, length: sizeof(uint)));
    }

    private static async Task<string?> ReadPasswordHashAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        StoredAccount[] accounts = await context.Set<StoredAccount>().AsNoTracking().ToArrayAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return accounts.ShouldHaveSingleItem().PasswordHash;
    }
}
