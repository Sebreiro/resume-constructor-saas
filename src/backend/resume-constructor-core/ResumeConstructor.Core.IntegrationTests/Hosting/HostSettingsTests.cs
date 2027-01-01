using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Hosting;

/// <summary>
/// Proofs of the settings of the host: which defaults every environment gets from <c>appsettings.json</c>, and
/// which exist in the Development environment only, because they are safe only on a local run. Those settings are
/// read from the files of the host project without building a host, so nothing starts and no file is made. The
/// class also proves what every test host gets from the factory: a mail folder of its own, the test values of the
/// settings and the request header on every client.
/// </summary>
public sealed class HostSettingsTests
{
    /// <summary>
    /// Outside Development the settings hold no public address of the app, no mail adapter name, no sender, no
    /// catcher folder and no client id or client secret of Google, and not even their sections where the whole
    /// section is local: an operator has to give them.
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
    /// Outside Development the identity provider is Google itself, at its own address, and the two cookies of a
    /// Google sign-in last ten and fifteen minutes.
    /// </summary>
    [Fact]
    public void CreateBuilder_Production_NamesGoogleAsTheProvider()
    {
        using ConfigurationManager settings = SettingsOf(environment: Environments.Production);

        settings[key: "Google:Provider"].ShouldBe(expected: "Google");
        settings[key: "Google:Authority"].ShouldBe(expected: GoogleAuthority);
        settings.GetValue<TimeSpan?>(key: "Google:FlowLifetime")
                .ShouldBe(expected: TimeSpan.FromMinutes(minutes: 10));
        settings.GetValue<TimeSpan?>(key: "Google:SignUpLifetime")
                .ShouldBe(expected: TimeSpan.FromMinutes(minutes: 15));
    }

    /// <summary>
    /// In the Development environment the settings name the values of the local run: the address of the web app,
    /// a cookie that follows the request, the local mail catcher with a sender, the catcher folder, which from
    /// the project folder of the host is the folder <c>.local/mail</c> under the repository root, and the
    /// stand-in of Google at the local address of the backend with its fixed client values, which are no secrets.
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
        settings[key: "Google:Provider"].ShouldBe(expected: StandInProvider);
        settings[key: "Google:Authority"].ShouldBe(expected: "http://localhost:5080/dev/google-stand-in");
        settings[key: "Google:ClientId"].ShouldBe(expected: StandInClientId);
        settings[key: "Google:ClientSecret"].ShouldBe(expected: StandInClientSecret);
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
    /// Every environment gets the same numbers of the three limits of the Google sign-in: twenty starts, twenty
    /// callbacks and five sign-ups of one client address, each in ten minutes.
    /// </summary>
    /// <param name="environment">The environment whose settings are read.</param>
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void CreateBuilder_AnyEnvironment_HoldsTheGoogleLimits(string environment)
    {
        using ConfigurationManager settings = SettingsOf(environment: environment);

        ShouldHoldTheLimit(settings: settings, limit: "GoogleStart", permitLimit: 20);
        ShouldHoldTheLimit(settings: settings, limit: "GoogleCallback", permitLimit: 20);
        ShouldHoldTheLimit(settings: settings, limit: "GoogleSignUp", permitLimit: 5);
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

    /// <summary>
    /// Every client of a factory sends the request header that a changing request must carry, with the name and
    /// the value of the contract, so no test has to add it.
    /// </summary>
    [Fact]
    public void CreateClient_AnyFactory_SendsTheRequestHeader()
    {
        using var factory = new ResumeApiFactory();

        using HttpClient client = factory.CreateClient();

        bool isSent = client.DefaultRequestHeaders.TryGetValues(
                name: ApiHeaders.Request,
                values: out IEnumerable<string>? values);
        isSent.ShouldBeTrue();
        values.ShouldNotBeNull();
        values.ShouldHaveSingleItem().ShouldBe(expected: ApiHeaders.RequestValue);
    }

    /// <summary>
    /// Two factories have two mail folders. Each is the folder <c>mail</c> inside the temp folder of its factory,
    /// beside the database file, and the host's setting of the catcher folder names it.
    /// </summary>
    [Fact]
    public void Services_TwoFactories_HaveTheirOwnMailFolders()
    {
        using var first = new ResumeApiFactory();
        using var second = new ResumeApiFactory();

        ShouldUseItsMailFolder(factory: first);
        ShouldUseItsMailFolder(factory: second);
        string.Equals(a: first.MailFolder, b: second.MailFolder, comparisonType: StringComparison.Ordinal)
                .ShouldBeFalse();
    }

    /// <summary>
    /// A host of the factory gets the test values in every environment: the public address, the local catcher
    /// with a sender, a low hash iteration count, no wait between e-mails, a mail poll time of one hour and rate
    /// limits that no test reaches. It also gets the Google values of its environment: in Development the
    /// stand-in at the address of the in-process server, elsewhere Google itself with test client values.
    /// </summary>
    /// <param name="environment">The environment of the host.</param>
    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void Services_AnyFactory_UseTheTestValues(string environment)
    {
        using var factory = new ResumeApiFactory(environment: environment);

        IConfiguration settings = factory.Services.GetRequiredService<IConfiguration>();

        settings[key: "App:PublicAddress"].ShouldBe(expected: "https://app.test");
        settings[key: "Mail:Adapter"].ShouldBe(expected: "LocalCatcher");
        settings[key: "Mail:SenderName"].ShouldNotBeNullOrWhiteSpace();
        settings[key: "Mail:SenderAddress"].ShouldNotBeNullOrWhiteSpace();
        settings.GetValue<int?>(key: "Account:PasswordHashIterations").ShouldBe(expected: 1000);
        settings.GetValue<TimeSpan?>(key: "Account:MailInterval").ShouldBe(expected: TimeSpan.Zero);
        settings.GetValue<TimeSpan?>(key: "Mail:PollInterval").ShouldBe(expected: TimeSpan.FromHours(hours: 1));
        foreach (string limit in _rateLimits)
        {
            settings.GetValue<int?>(key: $"RateLimits:{limit}:PermitLimit")
                    .ShouldBe(expected: 100000, customMessage: limit);
        }

        ShouldUseTheGoogleValues(settings: settings, environment: environment);
    }

    private const string HostProjectPath = "src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot";
    private const string LocalMailFolder = ".local/mail";
    private const string TermsVersion = "2026-12-draft";
    private const string PrivacyVersion = "2026-12-draft-2";
    private const string GoogleAuthority = "https://accounts.google.com";
    private const string StandInProvider = "StandIn";
    private const string StandInClientId = "resume-constructor-local";
    private const string StandInClientSecret = "local-stand-in-not-a-secret";
    private const double SpentPermitReturnShare = 0.9;

    private static readonly string[] _localOnlyKeys =
    [
        "App:PublicAddress",
        "Mail:Adapter",
        "Mail:SenderName",
        "Mail:SenderAddress",
        "MailCatcher:Folder",
        "Google:ClientId",
        "Google:ClientSecret",
    ];

    private static readonly string[] _accountLimits = ["SignUp", "SignIn", "ResendVerification", "ForgotPassword"];

    private static readonly string[] _rateLimits =
    [
        .. _accountLimits,
        "GoogleStart",
        "GoogleCallback",
        "GoogleSignUp",
    ];

    private static ConfigurationManager SettingsOf(string environment)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(options: new WebApplicationOptions
        {
            EnvironmentName = environment,
            ContentRootPath = RepositoryRoot.PathOf(relativePath: HostProjectPath),
        });
        return builder.Configuration;
    }

    private static void ShouldUseItsMailFolder(ResumeApiFactory factory)
    {
        string? tempFolder = Path.GetDirectoryName(
                path: factory.Services.GetRequiredService<DatabaseFile>().FullPath);
        tempFolder.ShouldNotBeNull();
        factory.MailFolder.ShouldBe(expected: Path.Combine(path1: tempFolder, path2: "mail"));
        factory.Services.GetRequiredService<IConfiguration>()[key: "MailCatcher:Folder"]
                .ShouldBe(expected: factory.MailFolder);
    }

    private static void ShouldUseTheGoogleValues(IConfiguration settings, string environment)
    {
        if (string.Equals(a: environment, b: Environments.Development, comparisonType: StringComparison.Ordinal))
        {
            settings[key: "Google:Provider"].ShouldBe(expected: StandInProvider);
            settings[key: "Google:Authority"].ShouldBe(expected: "http://localhost/dev/google-stand-in");
            settings[key: "Google:ClientId"].ShouldBe(expected: StandInClientId);
            settings[key: "Google:ClientSecret"].ShouldBe(expected: StandInClientSecret);
            return;
        }

        settings[key: "Google:Provider"].ShouldBe(expected: "Google");
        settings[key: "Google:Authority"].ShouldBe(expected: GoogleAuthority);
        settings[key: "Google:ClientId"].ShouldBe(expected: "test-client-id");
        settings[key: "Google:ClientSecret"].ShouldBe(expected: "test-client-secret");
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
        settings[key: "Documents:TermsVersion"].ShouldBe(expected: TermsVersion);
        settings[key: "Documents:PrivacyVersion"].ShouldBe(expected: PrivacyVersion);
    }

    private static void ShouldHoldTheRateLimits(ConfigurationManager settings)
    {
        foreach (string limit in _accountLimits)
        {
            ShouldHoldTheLimit(settings: settings, limit: limit, permitLimit: 5);
        }
    }

    private static void ShouldHoldTheLimit(ConfigurationManager settings, string limit, int permitLimit)
    {
        settings.GetValue<int?>(key: $"RateLimits:{limit}:PermitLimit")
                .ShouldBe(expected: permitLimit, customMessage: limit);
        settings.GetValue<TimeSpan?>(key: $"RateLimits:{limit}:Window")
                .ShouldBe(expected: TimeSpan.FromMinutes(minutes: 10), customMessage: limit);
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
