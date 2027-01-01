using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// Makes the ID tokens of the stand-in by hand: a header and a payload as JSON, each as base64url text, and a
/// signature over both with the key of the state, as <c>RS256</c>. The payload holds the issuer, the audience,
/// the issue time, the expiry time and the hash of the access token beside the claims about the person. The
/// token is for the local run only: no product code reads a token without checking it. A test can ask for a
/// token that breaks one rule, through the switches of the state: the signer reads them when it makes a token.
/// </summary>
internal sealed class StandInTokenSigner
{
    /// <summary>Initializes a new instance of the <see cref="StandInTokenSigner"/> class.</summary>
    /// <param name="options">The settings of the stand-in, which hold the issuer and the client id.</param>
    /// <param name="state">The state of the stand-in, which holds the signing key and its id.</param>
    public StandInTokenSigner(IOptions<GoogleStandInOptions> options, StandInState state)
    {
        _options = options;
        _state = state;
    }

    /// <summary>The lifetime of an ID token and of the access token beside it, in seconds: five minutes.</summary>
    internal const int LifetimeSeconds = 300;

    /// <summary>The name of the signing algorithm of the stand-in, as its documents and tokens write it.</summary>
    internal const string Algorithm = "RS256";

    /// <summary>
    /// Makes a signed ID token: the claims about the person and, beside them, <c>iss</c> (the authority of the
    /// stand-in), <c>aud</c> (the client id), <c>iat</c> and <c>exp</c> in seconds since the epoch, and
    /// <c>at_hash</c>, the left half of the SHA-256 of the access token.
    /// </summary>
    /// <remarks>
    /// A switch that is on changes the token, and only the tokens made while it is on: another nonce, another
    /// audience, another issuer, a lifetime that ended an hour before <paramref name="now"/>, the signature and
    /// the key id of the key that the keys route never serves, the verified flag as the JSON string
    /// <c>"true"</c> or <c>"false"</c>, no subject, no e-mail address.
    /// </remarks>
    /// <param name="claims">The claims about the person: the subject, the address, its flag and the nonce.</param>
    /// <param name="accessToken">The access token that is answered beside the ID token.</param>
    /// <param name="now">The current time, from the clock of the host.</param>
    /// <param name="switches">The misbehaviours of the stand-in, each read once for this token.</param>
    /// <returns>The token: header, payload and signature, joined by dots.</returns>
    internal string CreateIdToken(JsonObject claims, string accessToken, DateTimeOffset now, StandInSwitches switches)
    {
        long issuedAt = now.ToUnixTimeSeconds() - (switches.Expired ? ExpiredForSeconds + LifetimeSeconds : 0);
        var payload = new JsonObject
        {
            [IssuerClaim] = switches.WrongIssuer ? OtherIssuer : _options.Value.Issuer,
            [AudienceClaim] = switches.WrongAudience ? OtherAudience : _options.Value.ClientId,
            [IssuedAtClaim] = issuedAt,
            [ExpiryClaim] = issuedAt + LifetimeSeconds,
            [AccessTokenHashClaim] = LeftHalfOfTheHash(text: accessToken),
        };
        foreach (KeyValuePair<string, JsonNode?> claim in claims)
        {
            payload[claim.Key] = claim.Value?.DeepClone();
        }

        ChangeTheClaims(payload: payload, switches: switches);
        string keyId = switches.SignWithUnpublishedKey ? _state.UnpublishedKeyId : _state.KeyId;
        var header = new JsonObject
        {
            [AlgorithmMember] = Algorithm,
            [TypeMember] = TokenType,
            [KeyIdMember] = keyId,
        };
        string signed = Encode(json: header) + Dot + Encode(json: payload);
        byte[] signature = _state.Sign(data: Encoding.ASCII.GetBytes(s: signed), keyId: keyId);
        return signed + Dot + Base64Url.EncodeToString(source: signature);
    }

    private const string IssuerClaim = "iss";
    private const string AudienceClaim = "aud";
    private const string IssuedAtClaim = "iat";
    private const string ExpiryClaim = "exp";
    private const string AccessTokenHashClaim = "at_hash";
    private const string SubjectClaim = "sub";
    private const string EmailClaim = "email";
    private const string EmailVerifiedClaim = "email_verified";
    private const string NonceClaim = "nonce";
    private const string AlgorithmMember = "alg";
    private const string TypeMember = "typ";
    private const string KeyIdMember = "kid";
    private const string TokenType = "JWT";
    private const string Dot = ".";

    /// <summary>The issuer of a token whose issuer is wrong on request: no provider has this address.</summary>
    private const string OtherIssuer = "https://another-issuer.invalid";

    /// <summary>The audience of a token that is made for another client on request.</summary>
    private const string OtherAudience = "another-client-of-the-stand-in";

    /// <summary>The nonce of a token whose nonce is wrong on request: no request asks for this value.</summary>
    private const string OtherNonce = "a-nonce-no-request-asked-for";

    /// <summary>How long ago the lifetime of a token ended when it is expired on request: one hour.</summary>
    private const int ExpiredForSeconds = 3600;

    private readonly IOptions<GoogleStandInOptions> _options;
    private readonly StandInState _state;

    /// <summary>
    /// Changes the claims about the person as the switches say: another nonce, the verified flag as the text of
    /// its JSON value, no subject, no e-mail address.
    /// </summary>
    private static void ChangeTheClaims(JsonObject payload, StandInSwitches switches)
    {
        if (switches.WrongNonce)
        {
            payload[NonceClaim] = OtherNonce;
        }

        if (switches.VerifiedAsString && payload[EmailVerifiedClaim] is JsonNode flag)
        {
            payload[EmailVerifiedClaim] = flag.ToJsonString();
        }

        if (switches.OmitSubject)
        {
            payload.Remove(propertyName: SubjectClaim);
        }

        if (switches.OmitEmail)
        {
            payload.Remove(propertyName: EmailClaim);
        }
    }

    private static string Encode(JsonObject json)
    {
        return Base64Url.EncodeToString(source: Encoding.UTF8.GetBytes(s: json.ToJsonString()));
    }

    private static string LeftHalfOfTheHash(string text)
    {
        byte[] hash = SHA256.HashData(source: Encoding.ASCII.GetBytes(s: text));
        return Base64Url.EncodeToString(source: hash.AsSpan(start: 0, length: hash.Length / 2));
    }
}
