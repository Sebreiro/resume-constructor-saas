using System;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// Checks <see cref="PublicAddressOptions"/> when the host starts: the public address of the app must be given,
/// and it must be an absolute <c>http</c> or <c>https</c> address with no path, no query and no fragment. A slash
/// at its end is not a path. The links of the e-mails are built from this address and from nothing of a request,
/// so a host without it does not start. A failure names the setting and never its value.
/// </summary>
internal sealed class PublicAddressOptionsValidator : IValidateOptions<PublicAddressOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, PublicAddressOptions options)
    {
        if (string.IsNullOrWhiteSpace(value: options.PublicAddress))
        {
            return ValidateOptionsResult.Fail(failureMessage: AddressMissing);
        }

        return IsBareHttpAddress(address: options.PublicAddress)
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failureMessage: AddressOfWrongForm);
    }

    private const string RootPath = "/";

    private const string AddressMissing =
            $"The setting {PublicAddressOptions.PublicAddressKey} is missing or empty: "
                    + "the links of the e-mails are built from it.";

    private const string AddressOfWrongForm =
            $"The setting {PublicAddressOptions.PublicAddressKey} must be an absolute http or https address "
                    + "with no path, no query and no fragment.";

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
