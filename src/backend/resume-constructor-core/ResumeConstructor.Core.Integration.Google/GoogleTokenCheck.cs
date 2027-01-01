using System;
using System.IdentityModel.Tokens.Jwt;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ResumeConstructor.Core.Integration.Abstractions.Identity;

namespace ResumeConstructor.Core.Integration.Google;

/// <summary>
/// The check of an ID token of the identity provider. The token library does every check; this class only says
/// what to check and reads three claims of a token that passed. The library validates the signature against the
/// signing keys of the provider's configuration with <c>RS256</c> and no other algorithm, the issuer, the client
/// id as the audience, and the lifetime, which is counted on the clock of the host with an allowed skew of two
/// minutes. It then checks the nonce of the sign-in and the hash of the access token. For a token whose key id
/// the configuration does not hold, the configuration is loaded once more, within the bound of the cache, and
/// the token is validated once more. A token that fails a check ends in an exception of the library, whose
/// message can hold parts of the token: the caller logs its type only.
/// </summary>
internal sealed class GoogleTokenCheck
{
    /// <summary>Initializes a new instance of the <see cref="GoogleTokenCheck"/> class.</summary>
    /// <param name="options">The settings of the client, which hold the client id.</param>
    /// <param name="cache">The cache that loads the configuration again for an unknown key id.</param>
    /// <param name="timeProvider">The clock the lifetime of a token is counted on.</param>
    public GoogleTokenCheck(
            IOptions<GoogleOptions> options,
            ProviderConfigurationCache cache,
            TimeProvider timeProvider)
    {
        _options = options;
        _cache = cache;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Validates the ID token of a token answer and reads the identity of the person from it: the subject, the
    /// e-mail address, and whether the provider states that the address is verified. The flag is read as a
    /// truth value: it is true for the JSON value <c>true</c> and for the text <c>true</c> in any letter case,
    /// and false for anything else, also when the claim is missing.
    /// </summary>
    /// <param name="configuration">The configuration of the provider the token is checked against.</param>
    /// <param name="idToken">The ID token of the token answer.</param>
    /// <param name="accessToken">The access token of the token answer, which the ID token names by a hash.</param>
    /// <param name="nonce">The nonce the sign-in was started with.</param>
    /// <param name="cancellationToken">A token that cancels a reload of the configuration.</param>
    /// <returns>The identity the token states.</returns>
    /// <exception cref="SecurityTokenException">The token did not pass a check of the library.</exception>
    /// <exception cref="OpenIdConnectProtocolException">
    /// The nonce or the hash of the access token does not fit, the token lacks its subject or its e-mail
    /// address, or the subject is longer than 255 characters.
    /// </exception>
    internal async Task<ExternalIdentityDto> CheckAsync(
            OpenIdConnectConfiguration configuration,
            string idToken,
            string accessToken,
            string nonce,
            CancellationToken cancellationToken)
    {
        TokenValidationResult result = await _handler.ValidateTokenAsync(
                token: idToken,
                validationParameters: ParametersFor(configuration: configuration));
        if (!result.IsValid && result.Exception is SecurityTokenSignatureKeyNotFoundException)
        {
            OpenIdConnectConfiguration? reloaded = await _cache.GetAfterUnknownKeyAsync(
                    cancellationToken: cancellationToken);
            if (reloaded is not null && !ReferenceEquals(objA: reloaded, objB: configuration))
            {
                result = await _handler.ValidateTokenAsync(
                        token: idToken,
                        validationParameters: ParametersFor(configuration: reloaded));
            }
        }

        if (!result.IsValid || result.SecurityToken is not JsonWebToken token)
        {
            throw result.Exception ?? new SecurityTokenValidationException(message: NotValidated);
        }

        _protocolValidator.ValidateTokenResponse(validationContext: new OpenIdConnectProtocolValidationContext
        {
            ClientId = _options.Value.ClientId,
            Nonce = nonce,
            ProtocolMessage = new OpenIdConnectMessage { IdToken = idToken, AccessToken = accessToken },
            ValidatedIdToken = new JwtSecurityToken(jwtEncodedString: idToken),
        });
        return IdentityOf(token: token);
    }

    private const int MaxSubjectLength = 255;
    private const string SchemeEnd = "://";
    private const string SubjectClaim = "sub";
    private const string EmailClaim = "email";
    private const string EmailVerifiedClaim = "email_verified";

    private const string NotValidated = "The ID token was not validated.";
    private const string SubjectRefused = "The ID token holds no subject, or one that is longer than 255 characters.";
    private const string EmailMissing = "The ID token holds no e-mail address.";

    private static readonly TimeSpan _allowedSkew = TimeSpan.FromMinutes(minutes: 2);

    private static readonly JsonWebTokenHandler _handler = new() { MapInboundClaims = false };

    private static readonly OpenIdConnectProtocolValidator _protocolValidator = new()
    {
        RequireNonce = true,
        RequireTimeStampInNonce = false,
        RequireSub = true,
    };

    private readonly IOptions<GoogleOptions> _options;
    private readonly ProviderConfigurationCache _cache;
    private readonly TimeProvider _timeProvider;

    private static ExternalIdentityDto IdentityOf(JsonWebToken token)
    {
        if (!token.TryGetPayloadValue(key: SubjectClaim, value: out string? subject)
                || string.IsNullOrWhiteSpace(value: subject)
                || subject.Length > MaxSubjectLength)
        {
            throw new OpenIdConnectProtocolException(message: SubjectRefused);
        }

        if (!token.TryGetPayloadValue(key: EmailClaim, value: out string? email)
                || string.IsNullOrWhiteSpace(value: email))
        {
            throw new OpenIdConnectProtocolException(message: EmailMissing);
        }

        bool emailVerified = token.TryGetPayloadValue(key: EmailVerifiedClaim, value: out bool flag) && flag;
        return new ExternalIdentityDto(subject: subject, email: email, emailVerified: emailVerified);
    }

    /// <summary>
    /// The issuer of the configuration and the same value without its scheme: Google documents both forms of
    /// its issuer.
    /// </summary>
    private static string[] IssuersOf(OpenIdConnectConfiguration configuration)
    {
        string issuer = configuration.Issuer;
        int schemeEnd = issuer.IndexOf(value: SchemeEnd, comparisonType: StringComparison.Ordinal);
        return schemeEnd < 0 ? [issuer] : [issuer, issuer[(schemeEnd + SchemeEnd.Length)..]];
    }

    private TokenValidationParameters ParametersFor(OpenIdConnectConfiguration configuration)
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = IssuersOf(configuration: configuration),
            ValidateAudience = true,
            ValidAudience = _options.Value.ClientId,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = configuration.SigningKeys,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            LifetimeValidator = IsInItsLifetime,
        };
    }

    /// <summary>
    /// Says whether a token is inside its lifetime on the clock of the host, with the allowed skew on both
    /// sides. A token with no start time has started; a token with no expiry is refused. The start time is
    /// never moved back, because the library passes the least time there is when a token names none.
    /// </summary>
    private bool IsInItsLifetime(
            DateTime? notBefore,
            DateTime? expires,
            SecurityToken securityToken,
            TokenValidationParameters validationParameters)
    {
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        bool hasStarted = notBefore is null || now + _allowedSkew >= notBefore.Value;
        bool hasNotExpired = expires is not null && now - _allowedSkew < expires.Value;
        return hasStarted && hasNotExpired;
    }
}
