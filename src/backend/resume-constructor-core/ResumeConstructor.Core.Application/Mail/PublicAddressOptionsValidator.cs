using System;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// Checks <see cref="PublicAddressOptions"/> when the host starts: the public address of the app must be given,
/// and it must be an absolute <c>http</c> or <c>https</c> address with no path, no query and no fragment. A slash
/// at its end is not a path. The links of the e-mails are built from this address and from nothing of a request,
/// so a host without it does not start. Outside the Development environment the address must be an <c>https</c>
/// address: the link of an e-mail opens the page that reads the token of the link, and a page that comes over
/// <c>http</c> can be changed on the way. A failure names the setting and never its value.
/// </summary>
internal sealed class PublicAddressOptionsValidator : IValidateOptions<PublicAddressOptions>
{
    /// <summary>Initializes a new instance of the <see cref="PublicAddressOptionsValidator"/> class.</summary>
    /// <param name="environment">The environment the host runs in.</param>
    public PublicAddressOptionsValidator(IHostEnvironment environment)
    {
        _environment = environment;
    }

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, PublicAddressOptions options)
    {
        if (string.IsNullOrWhiteSpace(value: options.PublicAddress))
        {
            return ValidateOptionsResult.Fail(failureMessage: AddressMissing);
        }

        if (!IsBareHttpAddress(address: options.PublicAddress))
        {
            return ValidateOptionsResult.Fail(failureMessage: AddressOfWrongForm);
        }

        return _environment.IsDevelopment() || IsHttps(address: options.PublicAddress)
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failureMessage: AddressMustBeHttps);
    }

    private const string RootPath = "/";

    private const string AddressMissing =
            $"The setting {PublicAddressOptions.PublicAddressKey} is missing or empty: "
                    + "the links of the e-mails are built from it.";

    private const string AddressOfWrongForm =
            $"The setting {PublicAddressOptions.PublicAddressKey} must be an absolute http or https address "
                    + "with no path, no query and no fragment.";

    private const string AddressMustBeHttps =
            $"The setting {PublicAddressOptions.PublicAddressKey} must be an https address "
                    + "outside the Development environment.";

    private readonly IHostEnvironment _environment;

    private static bool IsHttps(string address)
    {
        return Uri.TryCreate(uriString: address, uriKind: UriKind.Absolute, result: out Uri? uri)
                && string.Equals(a: uri.Scheme, b: Uri.UriSchemeHttps, comparisonType: StringComparison.Ordinal);
    }

    private static bool IsBareHttpAddress(string address)
    {
        if (!Uri.TryCreate(uriString: address, uriKind: UriKind.Absolute, result: out Uri? uri))
        {
            return false;
        }

        bool isHttp = string.Equals(a: uri.Scheme, b: Uri.UriSchemeHttp, comparisonType: StringComparison.Ordinal)
                || string.Equals(a: uri.Scheme, b: Uri.UriSchemeHttps, comparisonType: StringComparison.Ordinal);
        return isHttp
                && string.Equals(a: uri.AbsolutePath, b: RootPath, comparisonType: StringComparison.Ordinal)
                && uri.Query.Length == 0
                && uri.Fragment.Length == 0;
    }
}
