using System;
using System.Collections.Generic;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// The start rules of <see cref="GoogleOptions"/>. They are checked when the host starts, so a host with a wrong
/// or missing setting of the identity provider does not start. In every environment the provider must be
/// <c>Google</c> or <c>StandIn</c>, and the authority, the client id and the client secret must be given; a
/// value made of blanks counts as missing. Outside the Development environment the provider must be
/// <c>Google</c>, because the stand-in accepts every identity, and the authority must be an absolute
/// <c>https</c> address, because the keys and the tokens of the provider come from it and a plain connection can
/// be changed on the way. No setting allows the stand-in there, and no setting turns the sign-in off. In
/// Development the authority may be a plain address, as the stand-in of a local run has. Every failure of one
/// start is reported, and each names the full key of its setting and never a value.
/// </summary>
internal sealed class GoogleOptionsValidator : IValidateOptions<GoogleOptions>
{
    /// <summary>Initializes a new instance of the <see cref="GoogleOptionsValidator"/> class.</summary>
    /// <param name="environment">The environment the host runs in, which decides how strict the rules are.</param>
    public GoogleOptionsValidator(IHostEnvironment environment)
    {
        _environment = environment;
    }

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, GoogleOptions options)
    {
        bool isDevelopment = _environment.IsDevelopment();
        List<string> failures = [];
        AddWhenSet(
                failures: failures,
                failure: ProviderFailure(provider: options.Provider, isDevelopment: isDevelopment));
        AddWhenSet(
                failures: failures,
                failure: AuthorityFailure(authority: options.Authority, isDevelopment: isDevelopment));
        if (string.IsNullOrWhiteSpace(value: options.ClientId))
        {
            failures.Add(item: ClientIdMissing);
        }

        if (string.IsNullOrWhiteSpace(value: options.ClientSecret))
        {
            failures.Add(item: ClientSecretMissing);
        }

        return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures: failures);
    }

    private const string ProviderUnknown =
            $"The setting {GoogleOptions.ProviderKey} must be {GoogleOptions.GoogleProvider} or "
                    + $"{GoogleOptions.StandInProvider}.";

    private const string StandInOutsideDevelopment =
            $"The setting {GoogleOptions.ProviderKey} must be {GoogleOptions.GoogleProvider} outside the "
                    + "Development environment: the stand-in of the identity provider serves local runs and "
                    + "tests only.";

    private const string AuthorityMissing =
            $"The setting {GoogleOptions.AuthorityKey} is missing or empty: "
                    + "the discovery document of the identity provider is read under it.";

    private const string AuthorityMustBeHttps =
            $"The setting {GoogleOptions.AuthorityKey} must be an absolute https address "
                    + "outside the Development environment.";

    private const string ClientIdMissing = $"The setting {GoogleOptions.ClientIdKey} is missing or empty.";

    private const string ClientSecretMissing = $"The setting {GoogleOptions.ClientSecretKey} is missing or empty.";

    private readonly IHostEnvironment _environment;

    private static void AddWhenSet(List<string> failures, string? failure)
    {
        if (failure is not null)
        {
            failures.Add(item: failure);
        }
    }

    private static string? ProviderFailure(string provider, bool isDevelopment)
    {
        if (IsProvider(provider: provider, name: GoogleOptions.GoogleProvider))
        {
            return null;
        }

        if (!IsProvider(provider: provider, name: GoogleOptions.StandInProvider))
        {
            return ProviderUnknown;
        }

        return isDevelopment ? null : StandInOutsideDevelopment;
    }

    private static string? AuthorityFailure(string authority, bool isDevelopment)
    {
        if (isDevelopment)
        {
            return string.IsNullOrWhiteSpace(value: authority) ? AuthorityMissing : null;
        }

        return IsAbsoluteHttps(address: authority) ? null : AuthorityMustBeHttps;
    }

    private static bool IsProvider(string provider, string name)
    {
        return string.Equals(a: provider, b: name, comparisonType: StringComparison.Ordinal);
    }

    private static bool IsAbsoluteHttps(string address)
    {
        return Uri.TryCreate(uriString: address, uriKind: UriKind.Absolute, result: out Uri? uri)
                && string.Equals(a: uri.Scheme, b: Uri.UriSchemeHttps, comparisonType: StringComparison.Ordinal);
    }
}
