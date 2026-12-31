using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Mail;

/// <summary>
/// Proofs of the settings the e-mails need, on the real host: the public address of the app, from which every
/// link of an e-mail is built, the sender, and the poll time of the mail worker. A host whose setting is missing
/// or has a wrong form does not start, and the error names the setting and never its value. A host of this class
/// that starts sets the poll time of the mail worker to 100 ms, because it reads the e-mail its sign-up causes.
/// </summary>
public sealed class MailSettingsTests
{
    /// <summary>
    /// A host in the Production environment with no public address does not start, and the error names that
    /// setting and not the sender, which is given.
    /// </summary>
    [Fact]
    public void CreateClient_ProductionWithoutPublicAddress_FailsAndNamesTheSetting()
    {
        using var sharedFactory = new ResumeApiFactory(environment: Environments.Production);
        using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: PublicAddressKey, value: string.Empty));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Message.ShouldContain(expected: PublicAddressKey, caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: SenderAddressKey, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host whose public address is not an absolute <c>http</c> or <c>https</c> address without a path, a query
    /// and a fragment does not start. The error names the setting and does not repeat the value.
    /// </summary>
    /// <param name="address">The value of the setting.</param>
    [Theory]
    [InlineData("app.test")]
    [InlineData("localhost:5173")]
    [InlineData("ftp://app.test")]
    [InlineData("http://app.test/path")]
    [InlineData("http://app.test?x=1")]
    [InlineData("http://app.test#top")]
    public void CreateClient_PublicAddressNotAnAbsoluteHttpAddress_FailsAndNamesTheSetting(string address)
    {
        using var sharedFactory = new ResumeApiFactory();
        using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: PublicAddressKey, value: address));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Message.ShouldContain(expected: PublicAddressKey, caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: address, caseSensitivity: Case.Insensitive);
    }

    /// <summary>
    /// A host outside the Development environment whose public address is an <c>http</c> address does not start:
    /// the links of its e-mails would open the app over a connection that anybody on the way can change. The
    /// error names the setting and does not repeat the value.
    /// </summary>
    /// <param name="environment">The environment of the host.</param>
    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void CreateClient_HttpPublicAddressOutsideDevelopment_FailsAndNamesTheSetting(string environment)
    {
        using var sharedFactory = new ResumeApiFactory(environment: environment);
        using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: PublicAddressKey, value: HttpAddress));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Message.ShouldContain(expected: PublicAddressKey, caseSensitivity: Case.Sensitive);
        exception.Message.ShouldContain(expected: "https", caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: HttpAddress, caseSensitivity: Case.Insensitive);
    }

    /// <summary>
    /// A host whose public address is an <c>https</c> address starts in every environment, and a host in the
    /// Development environment also starts with an <c>http</c> address, as the local run has.
    /// </summary>
    /// <param name="environment">The environment of the host.</param>
    /// <param name="address">The value of the setting.</param>
    [Theory]
    [InlineData("Production", HttpsAddress)]
    [InlineData("Staging", HttpsAddress)]
    [InlineData("Development", HttpsAddress)]
    [InlineData("Development", HttpAddress)]
    public void CreateClient_PublicAddressFitForTheEnvironment_Starts(string environment, string address)
    {
        using var sharedFactory = new ResumeApiFactory(environment: environment);
        using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: PublicAddressKey, value: address));

        using HttpClient client = factory.CreateClient();

        IConfiguration settings = factory.Services.GetRequiredService<IConfiguration>();
        settings[key: PublicAddressKey].ShouldBe(expected: address);
    }

    /// <summary>
    /// A host whose public address ends with a slash starts: the slash is not a path. The slash is dropped when
    /// a link is built, so the link of the e-mail a sign-up causes has one slash between the address and the
    /// page.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_PublicAddressWithATrailingSlash_Starts()
    {
        await using var sharedFactory = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder =>
                {
                    builder.UseSetting(key: PublicAddressKey, value: AddressWithSlash);
                    builder.UseSetting(key: PollIntervalKey, value: ShortPollInterval);
                    builder.UseSetting(key: "Documents:TermsVersion", value: TestAccounts.DocumentVersion);
                    builder.UseSetting(key: "Documents:PrivacyVersion", value: TestAccounts.DocumentVersion);
                });

        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);

        IConfiguration settings = factory.Services.GetRequiredService<IConfiguration>();
        settings[key: PublicAddressKey].ShouldBe(expected: AddressWithSlash);
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(
                token: TestContext.Current.CancellationToken);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        CaughtMail.Message mail = await CaughtMail.WaitForAsync(
                folder: sharedFactory.MailFolder,
                recipient: Email,
                cancellationToken: bound.Token);
        mail.Body.ShouldContain(expected: LinkStart, caseSensitivity: Case.Sensitive);
        mail.Body.ShouldNotContain(expected: AddressWithSlash + "/", caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host with no sender address does not start, and the error names that setting and neither the sender
    /// name nor the public address, which are given.
    /// </summary>
    [Fact]
    public void CreateClient_WithoutSenderAddress_FailsAndNamesTheSetting()
    {
        using var sharedFactory = new ResumeApiFactory();
        using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: SenderAddressKey, value: string.Empty));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Message.ShouldContain(expected: SenderAddressKey, caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: SenderNameKey, caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: PublicAddressKey, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host whose mail worker would poll without a pause does not start, and the error names the poll time and
    /// not the sender, which is given.
    /// </summary>
    [Fact]
    public void CreateClient_PollIntervalZero_FailsAndNamesTheSetting()
    {
        using var sharedFactory = new ResumeApiFactory();
        using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: PollIntervalKey, value: NoPollInterval));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Message.ShouldContain(expected: PollIntervalKey, caseSensitivity: Case.Sensitive);
        exception.Message.ShouldNotContain(expected: SenderAddressKey, caseSensitivity: Case.Sensitive);
    }

    private const string PublicAddressKey = "App:PublicAddress";
    private const string SenderNameKey = "Mail:SenderName";
    private const string SenderAddressKey = "Mail:SenderAddress";
    private const string PollIntervalKey = "Mail:PollInterval";

    private const string HttpAddress = "http://mail-links.test";
    private const string HttpsAddress = "https://mail-links.test";
    private const string AddressWithSlash = "http://app.test/";
    private const string LinkStart = "\nhttp://app.test/verify-email#id=";
    private const string ShortPollInterval = "00:00:00.100";
    private const string NoPollInterval = "00:00:00";
    private const string Email = "ada.lovelace@example.test";
    private const int MailWaitSeconds = 10;
}
