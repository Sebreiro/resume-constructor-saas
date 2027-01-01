using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using ResumeConstructor.Core.Integration.Abstractions.Identity;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// The identity port on OpenID Connect: the client that asks Google, or its stand-in, who a person is. It builds
/// the address the browser goes to from the authorization endpoint of the provider's configuration, with the
/// code flow, a state value, a nonce and a PKCE challenge. The state value, the nonce and the PKCE verifier are
/// 32 bytes each from the system's random generator, written as base64url text. It redeems the code the browser
/// brings back at the token endpoint of the configuration, and hands on the identity of an ID token that passed
/// the checks of <see cref="GoogleTokenCheck"/>. Every failure of a redemption is one outcome with no detail and
/// one warning that names the type of the exception or the status code; a call its caller cancelled is not a
/// failure. The client keeps nothing between two calls: the caller holds the three values until the browser
/// returns.
/// </summary>
internal sealed class GoogleIdentityProvider : IIdentityProvider
{
    /// <summary>Initializes a new instance of the <see cref="GoogleIdentityProvider"/> class.</summary>
    /// <param name="options">The settings of the client, which hold the client id and the client secret.</param>
    /// <param name="cache">The cache that holds the configuration of the provider.</param>
    /// <param name="tokenCheck">The check of the ID token of a token answer.</param>
    /// <param name="clientFactory">The client factory of the host, which makes the named client.</param>
    /// <param name="logger">The logger that gets the warning of a failed redemption.</param>
    public GoogleIdentityProvider(
            IOptions<GoogleOptions> options,
            ProviderConfigurationCache cache,
            GoogleTokenCheck tokenCheck,
            IHttpClientFactory clientFactory,
            ILogger<GoogleIdentityProvider> logger)
    {
        _options = options;
        _cache = cache;
        _tokenCheck = tokenCheck;
        _clientFactory = clientFactory;
        _logger = logger;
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
    public async Task<IdentityOutcomeDto> RedeemAsync(
            IdentityRedemptionDto redemption,
            CancellationToken cancellationToken)
    {
        try
        {
            OpenIdConnectConfiguration? configuration = await _cache.GetAsync(cancellationToken: cancellationToken);
            if (configuration is null)
            {
                return Failed();
            }

            string? answer = await ExchangeAsync(
                    configuration: configuration,
                    redemption: redemption,
                    cancellationToken: cancellationToken);
            if (answer is null)
            {
                return Failed();
            }

            using var tokens = JsonDocument.Parse(json: answer);
            ExternalIdentityDto identity = await _tokenCheck.CheckAsync(
                    configuration: configuration,
                    idToken: TextOf(tokens: tokens, name: OpenIdConnectParameterNames.IdToken),
                    accessToken: TextOf(tokens: tokens, name: OpenIdConnectParameterNames.AccessToken),
                    nonce: redemption.Nonce,
                    cancellationToken: cancellationToken);
            return new IdentityOutcomeDto(succeeded: true, identity: identity);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            GoogleLog.RedeemFailed(logger: _logger, exception: exception);
            return Failed();
        }
    }

    private const string Scope = "openid email";
    private const string ChallengeParameter = "code_challenge";
    private const string ChallengeMethodParameter = "code_challenge_method";
    private const string ChallengeMethod = "S256";
    private const string VerifierParameter = "code_verifier";
    private const string CodeGrant = "authorization_code";
    private const int RandomBytes = 32;

    private const string TokenMissing = "The answer of the token endpoint lacks a token.";

    private readonly IOptions<GoogleOptions> _options;
    private readonly ProviderConfigurationCache _cache;
    private readonly GoogleTokenCheck _tokenCheck;
    private readonly IHttpClientFactory _clientFactory;
    private readonly ILogger<GoogleIdentityProvider> _logger;

    private static IdentityOutcomeDto Failed()
    {
        return new IdentityOutcomeDto(succeeded: false, identity: null);
    }

    private static string NewRandomText()
    {
        return Base64Url.EncodeToString(source: RandomNumberGenerator.GetBytes(count: RandomBytes));
    }

    private static string ChallengeOf(string codeVerifier)
    {
        return Base64Url.EncodeToString(source: SHA256.HashData(source: Encoding.ASCII.GetBytes(s: codeVerifier)));
    }

    /// <summary>Reads one text member of the JSON answer of the token endpoint.</summary>
    private static string TextOf(JsonDocument tokens, string name)
    {
        string? text = tokens.RootElement.TryGetProperty(propertyName: name, value: out JsonElement member)
                && member.ValueKind == JsonValueKind.String
                ? member.GetString()
                : null;
        return string.IsNullOrEmpty(value: text)
                ? throw new OpenIdConnectProtocolException(message: TokenMissing)
                : text;
    }

    /// <summary>
    /// Posts the form of the token request to the token endpoint of the provider: the code with the redirect
    /// address and the PKCE verifier of its start, and the client with its secret in the body. The answer is the
    /// body of a success, or nothing when the provider refused the code, which is logged with the status code.
    /// </summary>
    private async Task<string?> ExchangeAsync(
            OpenIdConnectConfiguration configuration,
            IdentityRedemptionDto redemption,
            CancellationToken cancellationToken)
    {
        GoogleOptions options = _options.Value;
        KeyValuePair<string, string>[] fields =
        [
            new(key: OpenIdConnectParameterNames.GrantType, value: CodeGrant),
            new(key: OpenIdConnectParameterNames.Code, value: redemption.Code),
            new(key: OpenIdConnectParameterNames.RedirectUri, value: redemption.RedirectAddress),
            new(key: OpenIdConnectParameterNames.ClientId, value: options.ClientId),
            new(key: OpenIdConnectParameterNames.ClientSecret, value: options.ClientSecret),
            new(key: VerifierParameter, value: redemption.CodeVerifier),
        ];
        using HttpClient client = _clientFactory.CreateClient(name: GoogleRegistration.HttpClientName);
        using var form = new FormUrlEncodedContent(nameValueCollection: fields);
        using HttpResponseMessage response = await client.PostAsync(
                requestUri: configuration.TokenEndpoint,
                content: form,
                cancellationToken: cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            GoogleLog.ExchangeRefused(logger: _logger, statusCode: (int)response.StatusCode);
            return null;
        }

        return await response.Content.ReadAsStringAsync(cancellationToken: cancellationToken);
    }
}
