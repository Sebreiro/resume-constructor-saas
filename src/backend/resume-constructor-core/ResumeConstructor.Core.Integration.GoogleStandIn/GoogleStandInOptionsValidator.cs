using System.Collections.Generic;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// Checks the settings of a host that uses the stand-in, and of no other host: in the Development environment
/// with the setting <c>Google:Provider</c> set to the stand-in, the settings <c>Google:Authority</c>,
/// <c>Google:ClientId</c>, <c>Google:ClientSecret</c> and <c>App:PublicAddress</c> must each hold a value. Each
/// failure names its setting and never a value. The check runs when the host starts, so such a host does not
/// start. A host that does not use the stand-in always passes: its settings belong to the real client.
/// </summary>
internal sealed class GoogleStandInOptionsValidator : IValidateOptions<GoogleStandInOptions>
{
    /// <summary>Initializes a new instance of the <see cref="GoogleStandInOptionsValidator"/> class.</summary>
    /// <param name="environment">The environment of the host, which decides whether the stand-in is used.</param>
    public GoogleStandInOptionsValidator(IHostEnvironment environment)
    {
        _environment = environment;
    }

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, GoogleStandInOptions options)
    {
        if (!GoogleStandInOptions.IsActive(environment: _environment, provider: options.Provider))
        {
            return ValidateOptionsResult.Success;
        }

        List<string> failures = [];
        AddWhenMissing(failures: failures, value: options.Authority, key: GoogleStandInOptions.AuthorityKey);
        AddWhenMissing(failures: failures, value: options.ClientId, key: GoogleStandInOptions.ClientIdKey);
        AddWhenMissing(failures: failures, value: options.ClientSecret, key: GoogleStandInOptions.ClientSecretKey);
        AddWhenMissing(failures: failures, value: options.PublicAddress, key: GoogleStandInOptions.PublicAddressKey);
        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private readonly IHostEnvironment _environment;

    private static void AddWhenMissing(List<string> failures, string value, string key)
    {
        if (string.IsNullOrWhiteSpace(value: value))
        {
            failures.Add(item: $"The setting {key} is missing or empty: the Google stand-in needs it.");
        }
    }
}
