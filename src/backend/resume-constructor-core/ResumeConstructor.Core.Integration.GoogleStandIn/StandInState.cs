using System;
using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;

namespace ResumeConstructor.Core.Integration.GoogleStandIn;

/// <summary>
/// What the stand-in keeps in memory, one for the whole host: the RSA key that signs its ID tokens, the id of
/// that key, the codes it gave out, the switches a test turns on to make it misbehave, and how many discovery
/// documents and keys documents it served. The key is made when the state is first used and lives as long as
/// the host, so every start has a new key; a test can change it, as a provider changes its key. A second key,
/// which the keys route never serves, is made only when a test asks for a token that is signed by it. A code is
/// kept with what its token needs and is removed when it is read, so it is answered once, and it is good for 60
/// seconds on the clock of the host. Codes that nobody read are dropped when a new one is made after their
/// lifetime. Nothing is written to a disk, and two hosts of one process share nothing.
/// </summary>
internal sealed class StandInState : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="StandInState"/> class with a new signing key.</summary>
    public StandInState()
    {
        _published = NewKey();
        _unpublished = new Lazy<SigningKey>(valueFactory: NewKey);
    }

    /// <summary>Releases every key the state made.</summary>
    public void Dispose()
    {
        foreach (SigningKey key in _keys.Values)
        {
            key.Dispose();
        }
    }

    /// <summary>
    /// Gets the misbehaviours a test can ask of the stand-in, every one off at first. A test takes the state
    /// from the services of its host to reach them; no route sets one.
    /// </summary>
    internal StandInSwitches Switches { get; } = new();

    /// <summary>
    /// Gets the id of the signing key, a random value made with the key. It is another id after every change of
    /// the key.
    /// </summary>
    internal string KeyId
    {
        get { return _published.KeyId; }
    }

    /// <summary>
    /// Gets the id of the second key of the state, which the keys route never serves. The key is made when its
    /// id is first read, so a host whose tests never ask for it makes one key only.
    /// </summary>
    internal string UnpublishedKeyId
    {
        get { return _unpublished.Value.KeyId; }
    }

    /// <summary>Gets how many discovery documents the stand-in served so far.</summary>
    internal int ConfigurationsServed
    {
        get { return Volatile.Read(location: ref _configurationsServed); }
    }

    /// <summary>Gets how many keys documents the stand-in served so far.</summary>
    internal int KeySetsServed
    {
        get { return Volatile.Read(location: ref _keySetsServed); }
    }

    /// <summary>
    /// Reads the public half of the signing key with its id, the one key the keys route serves. The three
    /// values are of one key, also when the key changes while they are read.
    /// </summary>
    /// <param name="keyId">The id of the key.</param>
    /// <param name="modulus">The modulus of the public half of the key, as big-endian bytes.</param>
    /// <param name="exponent">The exponent of the public half of the key, as big-endian bytes.</param>
    internal void ReadPublishedKey(
            out string keyId,
            out ReadOnlyMemory<byte> modulus,
            out ReadOnlyMemory<byte> exponent)
    {
        SigningKey key = _published;
        keyId = key.KeyId;
        modulus = key.Modulus;
        exponent = key.Exponent;
    }

    /// <summary>
    /// Changes the signing key, as a provider does from time to time: a new key with a new id signs the tokens
    /// from now on, and the keys route serves the new key only. A test calls it; no route does.
    /// </summary>
    internal void RollKey()
    {
        _published = NewKey();
    }

    /// <summary>Counts one discovery document that the stand-in served.</summary>
    internal void CountAConfiguration()
    {
        Interlocked.Increment(location: ref _configurationsServed);
    }

    /// <summary>Counts one keys document that the stand-in served.</summary>
    internal void CountAKeySet()
    {
        Interlocked.Increment(location: ref _keySetsServed);
    }

    /// <summary>
    /// Signs data with one key of the state, named by its id: RSA with PKCS#1 v1.5 padding over SHA-256. The
    /// caller reads the id first and writes it into what it signs, so a token is always signed by the key its
    /// header names.
    /// </summary>
    /// <param name="data">The bytes to sign.</param>
    /// <param name="keyId">The id of the key to sign with, one the state gave out.</param>
    /// <returns>The signature.</returns>
    /// <exception cref="InvalidOperationException">The state made no key with this id.</exception>
    internal byte[] Sign(byte[] data, string keyId)
    {
        return _keys.TryGetValue(key: keyId, value: out SigningKey? key)
                ? key.Sign(data: data)
                : throw new InvalidOperationException(message: UnknownKey);
    }

    /// <summary>Makes a new code and keeps it with what the token of the code needs.</summary>
    /// <param name="claims">The claims about the person that the ID token of the code will hold.</param>
    /// <param name="challenge">The PKCE challenge of the request that asked for the code.</param>
    /// <param name="redirectAddress">The redirect address the code is sent to.</param>
    /// <param name="issuedAt">The time the code is made, from the clock of the host.</param>
    /// <returns>The code: 32 random bytes as base64url text.</returns>
    internal string Issue(JsonObject claims, string challenge, string redirectAddress, DateTimeOffset issuedAt)
    {
        foreach (KeyValuePair<string, Grant> kept in _grants)
        {
            if (issuedAt - kept.Value.IssuedAt > _codeLifetime)
            {
                _grants.TryRemove(key: kept.Key, value: out _);
            }
        }

        string code = NewRandomText(byteCount: CodeBytes);
        _grants[code] = new Grant(
                claims: claims,
                challenge: challenge,
                redirectAddress: redirectAddress,
                issuedAt: issuedAt);
        return code;
    }

    /// <summary>
    /// Takes a code out of the state, so that no later call finds it, and then says whether the code is good
    /// for this request. The code is removed before anything is checked, so a request that is refused spends
    /// its code too.
    /// </summary>
    /// <param name="code">The code a client sent.</param>
    /// <param name="redirectAddress">The redirect address the client sent with the code.</param>
    /// <param name="challenge">The S256 challenge of the PKCE verifier the client sent with the code.</param>
    /// <param name="now">The time of the request, from the clock of the host.</param>
    /// <returns>
    /// The claims the code stands for; or nothing when the state holds no such code, the code is older than its
    /// lifetime, it was given for another redirect address, or the challenge is not the one it was given for.
    /// </returns>
    internal JsonObject? Redeem(string code, string redirectAddress, string challenge, DateTimeOffset now)
    {
        if (!_grants.TryRemove(key: code, value: out Grant? grant))
        {
            return null;
        }

        bool isGood = now - grant.IssuedAt <= _codeLifetime
                && string.Equals(a: redirectAddress, b: grant.RedirectAddress, comparisonType: StringComparison.Ordinal)
                && CryptographicOperations.FixedTimeEquals(
                        left: Encoding.ASCII.GetBytes(s: challenge),
                        right: Encoding.ASCII.GetBytes(s: grant.Challenge));
        return isGood ? grant.Claims : null;
    }

    private const int KeyBits = 2048;
    private const int KeyIdBytes = 16;
    private const int CodeBytes = 32;

    private const string UnknownKey = "The state of the Google stand-in made no key with this id.";

    private static readonly TimeSpan _codeLifetime = TimeSpan.FromSeconds(seconds: 60);

    private readonly ConcurrentDictionary<string, SigningKey> _keys = new(comparer: StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Grant> _grants = new(comparer: StringComparer.Ordinal);
    private readonly Lazy<SigningKey> _unpublished;

    private volatile SigningKey _published;
    private int _configurationsServed;
    private int _keySetsServed;

    private static string NewRandomText(int byteCount)
    {
        return Base64Url.EncodeToString(source: RandomNumberGenerator.GetBytes(count: byteCount));
    }

    /// <summary>Makes a key with a new id and keeps it, so that it can sign and is released with the state.</summary>
    private SigningKey NewKey()
    {
        var key = new SigningKey();
        _keys[key.KeyId] = key;
        return key;
    }

    /// <summary>
    /// One RSA key of the stand-in with its random id and the public half that a keys document holds. One
    /// signature is made at a time.
    /// </summary>
    private sealed class SigningKey : IDisposable
    {
        public void Dispose()
        {
            _key.Dispose();
        }

        internal SigningKey()
        {
            _key = RSA.Create(keySizeInBits: KeyBits);
            RSAParameters parameters = _key.ExportParameters(includePrivateParameters: false);
            Modulus = parameters.Modulus ?? [];
            Exponent = parameters.Exponent ?? [];
            KeyId = NewRandomText(byteCount: KeyIdBytes);
        }

        internal string KeyId { get; }

        internal ReadOnlyMemory<byte> Modulus { get; }

        internal ReadOnlyMemory<byte> Exponent { get; }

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

        private readonly RSA _key;
        private readonly Lock _signing = new();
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
