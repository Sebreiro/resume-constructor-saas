using System;
using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Hosting;

/// <summary>
/// Proofs of the settings of the host: which defaults every environment gets from <c>appsettings.json</c>, and
/// which exist in the Development environment only, because they are safe only on a local run. The settings are
/// read from the files of the host project without building a host, so nothing starts and no file is made.
/// </summary>
public sealed class HostSettingsTests
{
    /// <summary>
    /// Outside Development the settings hold no public address of the app, no mail adapter name, no sender and no
    /// catcher folder, and not even their sections where the whole section is local: an operator has to give them.
    /// </summary>
    [Fact]
    public void CreateBuilder_Production_HasNoDefaultForTheLocalOnlySettings()
    {
        using ConfigurationManager settings = SettingsOf(environment: Environments.Production);

        foreach (string key in _localOnlyKeys)
        {
            settings[key: key].ShouldBeNull(customMessage: key);
        }

        settings.GetSection(key: "App").Exists().ShouldBeFalse();
        settings.GetSection(key: "MailCatcher").Exists().ShouldBeFalse();
    }

    /// <summary>Outside Development the session cookie is always sent over HTTPS only.</summary>
    [Fact]
    public void CreateBuilder_Production_AlwaysSendsTheCookieOverHttpsOnly()
    {
        using ConfigurationManager settings = SettingsOf(environment: Environments.Production);

        settings[key: "Session:CookieSecure"].ShouldBe(expected: "Always");
    }

    /// <summary>
    /// In the Development environment the settings name the values of the local run: the address of the web app,
    /// a cookie that follows the request, the local mail catcher with a sender, and the catcher folder, which from
    /// the project folder of the host is the folder <c>.local/mail</c> under the repository root.
    /// </summary>
    [Fact]
    public void CreateBuilder_Development_NamesTheLocalValues()
    {
        using ConfigurationManager settings = SettingsOf(environment: Environments.Development);

        settings[key: "App:PublicAddress"].ShouldBe(expected: "http://localhost:5173");
        settings[key: "Session:CookieSecure"].ShouldBe(expected: "SameAsRequest");
        settings[key: "Mail:Adapter"].ShouldBe(expected: "LocalCatcher");
        settings[key: "Mail:SenderName"].ShouldNotBeNullOrWhiteSpace();
        settings[key: "Mail:SenderAddress"].ShouldNotBeNullOrWhiteSpace();
        string? folder = settings[key: "MailCatcher:Folder"];
        folder.ShouldNotBeNull();
        folder.ShouldEndWith(expected: LocalMailFolder, caseSensitivity: Case.Sensitive);
        Path.GetFullPath(path: folder, basePath: RepositoryRoot.PathOf(relativePath: HostProjectPath))
                .ShouldBe(expected: RepositoryRoot.PathOf(relativePath: LocalMailFolder));
    }

    /// <summary>
    /// Every environment gets the same defaults of the account rules, the session, the document versions, the
    /// rate limits and the times of the mail queue.
    /// </summary>
    /// <param name="environment">The environment whose settings are read.</param>
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void CreateBuilder_AnyEnvironment_HoldsTheAccountDefaults(string environment)
    {
        using ConfigurationManager settings = SettingsOf(environment: environment);

        ShouldHoldTheAccountRules(settings: settings);
        ShouldHoldTheSessionAndTheDocuments(settings: settings);
        ShouldHoldTheRateLimits(settings: settings);
        ShouldHoldTheMailTimes(settings: settings);
    }

    /// <summary>
    /// In every environment nine tenths of the sign-in window are longer than the lockout of an account, so the
    /// sign-in limit holds a client address longer than an account stays locked.
    /// </summary>
    /// <param name="environment">The environment whose settings are read.</param>
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void CreateBuilder_AnyEnvironment_SignInWindowOutlastsTheLockout(string environment)
    {
        using ConfigurationManager settings = SettingsOf(environment: environment);

        TimeSpan window = settings.GetValue<TimeSpan>(key: "RateLimits:SignIn:Window");
        TimeSpan lockout = settings.GetValue<TimeSpan>(key: "Account:LockoutDuration");

        lockout.ShouldBeGreaterThan(expected: TimeSpan.Zero);
        (window * SpentPermitReturnShare).ShouldBeGreaterThan(expected: lockout);
    }

    private const string HostProjectPath = "src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot";
    private const string LocalMailFolder = ".local/mail";
    private const string DraftVersion = "2026-12-draft";
    private const double SpentPermitReturnShare = 0.9;

    private static readonly string[] _localOnlyKeys =
    [
        "App:PublicAddress",
        "Mail:Adapter",
        "Mail:SenderName",
        "Mail:SenderAddress",
        "MailCatcher:Folder",
    ];

    private static readonly string[] _rateLimits = ["SignUp", "SignIn", "ResendVerification", "ForgotPassword"];

    private static ConfigurationManager SettingsOf(string environment)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(options: new WebApplicationOptions
        {
            EnvironmentName = environment,
            ContentRootPath = RepositoryRoot.PathOf(relativePath: HostProjectPath),
        });
        return builder.Configuration;
    }

    private static void ShouldHoldTheAccountRules(ConfigurationManager settings)
    {
        settings.GetValue<int?>(key: "Account:PasswordMinLength").ShouldBe(expected: 12);
        settings.GetValue<int?>(key: "Account:PasswordMaxLength").ShouldBe(expected: 128);
        settings.GetValue<int?>(key: "Account:PasswordHashIterations").ShouldBe(expected: 220000);
        settings.GetValue<int?>(key: "Account:LockoutMaxFailedAttempts").ShouldBe(expected: 5);
        settings.GetValue<TimeSpan?>(key: "Account:LockoutDuration")
                .ShouldBe(expected: TimeSpan.FromMinutes(minutes: 5));
        settings.GetValue<TimeSpan?>(key: "Account:VerificationLinkLifetime")
                .ShouldBe(expected: TimeSpan.FromDays(days: 1));
        settings.GetValue<TimeSpan?>(key: "Account:ResetLinkLifetime")
                .ShouldBe(expected: TimeSpan.FromHours(hours: 1));
        settings.GetValue<TimeSpan?>(key: "Account:MailInterval")
                .ShouldBe(expected: TimeSpan.FromMinutes(minutes: 1));
    }

    private static void ShouldHoldTheSessionAndTheDocuments(ConfigurationManager settings)
    {
        settings.GetValue<TimeSpan?>(key: "Session:Lifetime").ShouldBe(expected: TimeSpan.FromDays(days: 30));
        settings.GetValue<TimeSpan?>(key: "Session:StampCheckInterval")
                .ShouldBe(expected: TimeSpan.FromMinutes(minutes: 5));
        settings[key: "Documents:TermsVersion"].ShouldBe(expected: DraftVersion);
        settings[key: "Documents:PrivacyVersion"].ShouldBe(expected: DraftVersion);
    }

    private static void ShouldHoldTheRateLimits(ConfigurationManager settings)
    {
        foreach (string limit in _rateLimits)
        {
            settings.GetValue<int?>(key: $"RateLimits:{limit}:PermitLimit")
                    .ShouldBe(expected: 5, customMessage: limit);
            settings.GetValue<TimeSpan?>(key: $"RateLimits:{limit}:Window")
                    .ShouldBe(expected: TimeSpan.FromMinutes(minutes: 10), customMessage: limit);
        }
    }

    private static void ShouldHoldTheMailTimes(ConfigurationManager settings)
    {
        settings.GetValue<TimeSpan?>(key: "Mail:PollInterval").ShouldBe(expected: TimeSpan.FromSeconds(seconds: 5));
        settings.GetValue<int?>(key: "Mail:MaxAttempts").ShouldBe(expected: 5);
        settings.GetValue<TimeSpan?>(key: "Mail:RetryBaseDelay")
                .ShouldBe(expected: TimeSpan.FromSeconds(seconds: 30));
        settings.GetValue<TimeSpan?>(key: "Mail:TakeTimeout").ShouldBe(expected: TimeSpan.FromMinutes(minutes: 5));
    }
}
