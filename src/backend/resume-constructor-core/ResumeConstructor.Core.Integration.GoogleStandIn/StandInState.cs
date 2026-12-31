using System;
using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Threading;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// What the stand-in keeps in memory, one for the whole host: the RSA key that signs its ID tokens, the id of
/// that key, and the codes it gave out. The key is made when the state is first used and lives as long as the
/// host, so every start has a new key. A code is kept with what its token needs and is removed when it is read,
/// so it is answered once. Nothing is written to a disk, and two hosts of one process share nothing.
/// </summary>
internal sealed class StandInState : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="StandInState"/> class with a new signing key.</summary>
    public StandInState()
    {
        _key = RSA.Create(keySizeInBits: KeyBits);
        RSAParameters parameters = _key.ExportParameters(includePrivateParameters: false);
        Modulus = parameters.Modulus ?? [];
        Exponent = parameters.Exponent ?? [];
        KeyId = NewRandomText(byteCount: KeyIdBytes);
    }

    /// <summary>Releases the signing key.</summary>
    public void Dispose()
    {
        _key.Dispose();
    }

    /// <summary>Gets the id of the signing key, a random value made with the key.</summary>
    internal string KeyId { get; }

    /// <summary>Gets the modulus of the public half of the signing key, as big-endian bytes.</summary>
    internal ReadOnlyMemory<byte> Modulus { get; }

    /// <summary>Gets the exponent of the public half of the signing key, as big-endian bytes.</summary>
    internal ReadOnlyMemory<byte> Exponent { get; }

    /// <summary>Signs data with the key of the stand-in: RSA with PKCS#1 v1.5 padding over SHA-256.</summary>
    /// <param name="data">The bytes to sign.</param>
    /// <returns>The signature.</returns>
    internal byte[] Sign(byte[] data)
    {
        lock (_signing)
        {
            return _key.SignData(
                    data: data,
                    hashAlgorithm: HashAlgorithmName.SHA256,
                    padding: RSASignaturePadding.Pkcs1);
        }
    }

    /// <summary>Makes a new code and keeps it with what the token of the code needs.</summary>
    /// <param name="claims">The claims about the person that the ID token of the code will hold.</param>
    /// <param name="challenge">The PKCE challenge of the request that asked for the code.</param>
    /// <param name="redirectAddress">The redirect address the code is sent to.</param>
    /// <param name="issuedAt">The time the code is made, from the clock of the host.</param>
    /// <returns>The code: 32 random bytes as base64url text.</returns>
    internal string Issue(JsonObject claims, string challenge, string redirectAddress, DateTimeOffset issuedAt)
    {
        string code = NewRandomText(byteCount: CodeBytes);
        _grants[code] = new Grant(
                claims: claims,
                challenge: challenge,
                redirectAddress: redirectAddress,
                issuedAt: issuedAt);
        return code;
    }

    /// <summary>Takes a code out of the state, so that no later call finds it.</summary>
    /// <param name="code">The code a client sent.</param>
    /// <returns>The claims the code stands for, or nothing when the state holds no such code.</returns>
    internal JsonObject? Redeem(string code)
    {
        return _grants.TryRemove(key: code, value: out Grant? grant) ? grant.Claims : null;
    }

    private const int KeyBits = 2048;
    private const int KeyIdBytes = 16;
    private const int CodeBytes = 32;

    private readonly RSA _key;
    private readonly Lock _signing = new();
    private readonly ConcurrentDictionary<string, Grant> _grants = new(comparer: StringComparer.Ordinal);

    private static string NewRandomText(int byteCount)
    {
        return Base64Url.EncodeToString(source: RandomNumberGenerator.GetBytes(count: byteCount));
    }

    private sealed class Grant
    {
        internal Grant(JsonObject claims, string challenge, string redirectAddress, DateTimeOffset issuedAt)
        {
            Claims = claims;
            Challenge = challenge;
            RedirectAddress = redirectAddress;
            IssuedAt = issuedAt;
        }

        internal JsonObject Claims { get; }

        internal string Challenge { get; }

        internal string RedirectAddress { get; }

        internal DateTimeOffset IssuedAt { get; }
    }
}
