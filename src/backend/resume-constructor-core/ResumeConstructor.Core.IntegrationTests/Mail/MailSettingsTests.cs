using System.Net.Http;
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
/// that starts sets the poll time of the mail worker to 100 ms.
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

    /// <summary>A host whose public address ends with a slash starts: the slash is not a path.</summary>
    [Fact]
    public void CreateClient_PublicAddressWithATrailingSlash_Starts()
    {
        using var sharedFactory = new ResumeApiFactory();
        using WebApplicationFactory<Program> factory = sharedFactory.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: PublicAddressKey, value: AddressWithSlash);
            builder.UseSetting(key: PollIntervalKey, value: ShortPollInterval);
        });

        using HttpClient client = factory.CreateClient();

        IConfiguration settings = factory.Services.GetRequiredService<IConfiguration>();
        settings[key: PublicAddressKey].ShouldBe(expected: AddressWithSlash);
        settings[key: PollIntervalKey].ShouldBe(expected: ShortPollInterval);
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

    private const string AddressWithSlash = "http://app.test/";
    private const string ShortPollInterval = "00:00:00.100";
    private const string NoPollInterval = "00:00:00";
}
