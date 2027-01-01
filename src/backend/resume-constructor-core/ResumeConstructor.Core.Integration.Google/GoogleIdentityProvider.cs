using System.Buffers.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using ResumeConstructor.Core.Integration.Abstractions.Identity;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// The identity port on OpenID Connect: the client that asks Google, or its stand-in, who a person is. It builds
/// the address the browser goes to from the authorization endpoint of the provider's configuration, with the
/// code flow, a state value, a nonce and a PKCE challenge. The state value, the nonce and the PKCE verifier are
/// 32 bytes each from the system's random generator, written as base64url text. The client keeps nothing
/// between two calls: the caller holds the three values until the browser returns.
/// </summary>
internal sealed class GoogleIdentityProvider : IIdentityProvider
{
    /// <summary>Initializes a new instance of the <see cref="GoogleIdentityProvider"/> class.</summary>
    /// <param name="options">The settings of the client, which hold the client id.</param>
    /// <param name="cache">The cache that holds the configuration of the provider.</param>
    public GoogleIdentityProvider(IOptions<GoogleOptions> options, ProviderConfigurationCache cache)
    {
        _options = options;
        _cache = cache;
    }

    /// <inheritdoc />
    public async Task<IdentityRequestDto?> StartAsync(string redirectAddress, CancellationToken cancellationToken)
    {
        OpenIdConnectConfiguration? configuration = await _cache.GetAsync(cancellationToken: cancellationToken);
        if (configuration is null)
        {
            return null;
        }

        string state = NewRandomText();
        string nonce = NewRandomText();
        string codeVerifier = NewRandomText();
        KeyValuePair<string, string?>[] query =
        [
            new(key: OpenIdConnectParameterNames.ClientId, value: _options.Value.ClientId),
            new(key: OpenIdConnectParameterNames.RedirectUri, value: redirectAddress),
            new(key: OpenIdConnectParameterNames.ResponseType, value: OpenIdConnectResponseType.Code),
            new(key: OpenIdConnectParameterNames.Scope, value: Scope),
            new(key: OpenIdConnectParameterNames.State, value: state),
            new(key: OpenIdConnectParameterNames.Nonce, value: nonce),
            new(key: ChallengeParameter, value: ChallengeOf(codeVerifier: codeVerifier)),
            new(key: ChallengeMethodParameter, value: ChallengeMethod),
            new(key: OpenIdConnectParameterNames.Prompt, value: OpenIdConnectPrompt.SelectAccount),
        ];
        return new IdentityRequestDto(
                address: QueryHelpers.AddQueryString(uri: configuration.AuthorizationEndpoint, queryString: query),
                state: state,
                nonce: nonce,
                codeVerifier: codeVerifier);
    }

    /// <inheritdoc />
    public Task<IdentityOutcomeDto> RedeemAsync(IdentityRedemptionDto redemption, CancellationToken cancellationToken)
    {
        return Task.FromResult(result: new IdentityOutcomeDto(succeeded: false, identity: null));
    }

    private const string Scope = "openid email";
    private const string ChallengeParameter = "code_challenge";
    private const string ChallengeMethodParameter = "code_challenge_method";
    private const string ChallengeMethod = "S256";
    private const int RandomBytes = 32;

    private readonly IOptions<GoogleOptions> _options;
    private readonly ProviderConfigurationCache _cache;

    private static string NewRandomText()
    {
        return Base64Url.EncodeToString(source: RandomNumberGenerator.GetBytes(count: RandomBytes));
    }

    private static string ChallengeOf(string codeVerifier)
    {
        return Base64Url.EncodeToString(source: SHA256.HashData(source: Encoding.ASCII.GetBytes(s: codeVerifier)));
    }
}
