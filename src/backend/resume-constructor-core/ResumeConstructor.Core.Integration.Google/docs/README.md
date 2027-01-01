# ResumeConstructor.Core.Integration.Google

## Responsibility

The client of the identity provider. `GoogleIdentityProvider` implements the identity port `IIdentityProvider` of
[Integration.Abstractions](../../ResumeConstructor.Core.Integration.Abstractions/docs/README.md) as an OpenID
Connect client: it reads the provider's discovery document and keys, builds the address the browser goes to,
exchanges the code the browser brings back at the token endpoint, and hands on the subject, the e-mail address
and the verified flag of an ID token that passed every check. The same client talks to Google and to the
[stand-in](../../ResumeConstructor.Core.Integration.GoogleStandIn/docs/README.md) of local runs and tests; only
the settings differ. `GoogleRegistration.AddGoogle` registers the client as the identity port, one for the whole
host, with its settings and their start rules, its cache of the provider's configuration, its named HTTP
client, its warm-up and its health check.
[0007 Google sign-in through an identity port](../../../docs/decisions/0007-google-sign-in-through-an-identity-port.md)
records why it is built this way.

## Allowed dependencies

- `ResumeConstructor.Core.Integration.Abstractions`

The client never references API, API.Abstractions, Application, DAL, CompositionRoot or the stand-in. It uses the
framework reference `Microsoft.AspNetCore.App` for the types of the service collection, of the options, of the
logger and of the HTTP client factory, and it adds one package:

| Package | Version | Why |
|---------|---------|-----|
| `Microsoft.IdentityModel.Protocols.OpenIdConnect` | `[8.23.0]` | It reads the discovery document and the key set, and it validates an ID token: signature, issuer, audience, lifetime, nonce and `at_hash`. A check written by hand is where such a client fails |
| `Microsoft.Bcl.Cryptography` | `[10.0.16]` | A package the first one brings. It is pinned centrally as a transitive package, because the version the first one asks for, 10.0.2, has the known advisory `NU1903` |

Both versions are pinned exactly in
[`Directory.Packages.props`](../../Directory.Packages.props). The transitive pin was 23 days old when it was
taken, younger than the age the repository asks of a new version: it is the only version without the advisory,
so the advisory decided. A new version of either package is taken on purpose, with the lock files.

## Rules

- It is an implementation project: its only public type is `GoogleRegistration`, and everything else is
  `internal`. Only CompositionRoot and the test projects may reference it.
- The ready-made authentication handlers of ASP.NET Core (`AddGoogle` and `AddOpenIdConnect` of the
  authentication builder) are not used. They sit in the HTTP layer with sign-in schemes and pages of their own,
  outside the port.
- No check of a token is written by hand: no signature check, no key handling and no token parsing. The library
  validates the ID token with `JsonWebTokenHandler.ValidateTokenAsync` and checks the nonce and `at_hash` with
  `OpenIdConnectProtocolValidator`. The only hash the project computes is the PKCE challenge of a sign-in it
  starts.
- The settings are read by `GoogleOptions` from the section `Google`: `Provider`, `Authority`, `ClientId` and
  `ClientSecret`. The discovery document is read at `<Google:Authority>/.well-known/openid-configuration`; a
  slash at the end of the authority is dropped.
- `GoogleOptionsValidator` checks the settings when the host starts. A host with a wrong or missing setting does
  not start, and the error names the full key of every setting that is wrong and holds no value of a setting:
  - `Google:Provider` is `Google` or `StandIn`, in exactly that spelling;
  - `StandIn` is refused outside the Development environment, so no other environment runs on the stand-in;
  - `Google:ClientId` and `Google:ClientSecret` are given, in every environment and for either provider. The
    settings file of the Development environment holds the two fixed values of the stand-in; the values of
    Google come from the environment of the host and are never committed;
  - outside the Development environment `Google:Authority` is an absolute `https` address;
  - in the Development environment `Google:Authority` is given and may be a plain address, because the stand-in
    is reached at the host's own address.
- `GoogleWarmUp`, a hosted service, loads the provider's configuration once right after the host started, when
  the server listens, so a host whose provider is its own stand-in can reach it. The load is bounded to five
  seconds on the `TimeProvider` of the host. It never fails the start: a host that cannot reach its provider
  starts, writes one warning and loads the configuration when a sign-in first needs it. A host that is stopped
  during the load writes nothing. On a host whose provider is its own stand-in the load is two requests to the
  host itself, for the discovery document and for the keys, so the request log of such a host starts with their
  two lines.
- `GoogleHealthCheck` is registered by hand under the name `google` with the tag `non-critical`. It reads
  `IsLoaded` of the cache and asks the provider nothing: `Healthy` when a configuration is held, `Degraded` when
  none was loaded yet. Its result has no description, no exception and no data.
- Every call to the provider goes through one named `HttpClient` of the client factory of the host, under the
  name `GoogleRegistration.HttpClientName`, with a timeout of ten seconds. The project constructs no
  `HttpClient` itself, so a test host can give that name the handler of its in-process server, and no test
  leaves the process. The [testing document](../../../docs/testing.md#answers-of-external-providers) describes
  that method of the test host, the one exemption of the ban on the test server.
- `FactoryDocumentRetriever` reads a document of the provider with that client. When the authority is an
  `https` address it refuses every address that is not `https`, so a discovery document cannot point the client
  at a plain address.
- `ProviderConfigurationCache`, one for the whole host, keeps the provider's configuration (the endpoints, the
  issuer and the signing keys) and the time it was loaded, on the `TimeProvider` of the host:
  - the configuration is loaded by the warm-up at the start of the host, or when it is first needed after a
    start that could not load it, and again when it is older than twelve hours;
  - for a token whose key id the configuration does not hold it is loaded once more, and only when the last
    load, or the last try of one, is older than thirty seconds, so a stream of forged tokens cannot make the
    host call the provider for each one; the token is then validated once more, against the new keys;
  - a load that fails keeps the old configuration, or nothing when none was ever loaded, and is tried again
    after thirty seconds at the earliest. Inside that time a start of a sign-in on a host without a
    configuration is answered at once, without a call, so the visitors of a host whose provider does not answer
    wait for one load together and not for one each. A load that its caller cancels, as the warm-up does after
    its five seconds, is no failed load, and the next sign-in tries again at once;
  - one load runs at a time;
  - `IsLoaded` says whether a configuration is held, and makes no call.
- `StartAsync` builds the address from the authorization endpoint of the configuration with the code flow:
  `response_type=code`, the client id, the redirect address the caller gave, `scope=openid email`, the state
  value, the nonce, `code_challenge` with `code_challenge_method=S256`, and `prompt=select_account`. Every value
  is escaped. It answers `null` when no configuration could be loaded.
- The state value, the nonce and the PKCE verifier are 32 bytes each from `RandomNumberGenerator`, written as
  base64url text of 43 characters. The challenge is the base64url text of the SHA-256 of the verifier.
- `RedeemAsync` posts a form to the token endpoint of the configuration (`grant_type=authorization_code`, the
  code, the redirect address, the client id, the client secret and the verifier; the secret travels in the body)
  and reads `id_token` and `access_token` of the JSON answer.
- `GoogleTokenCheck` accepts an ID token only when the library found all of this:
  - a signature of one of the signing keys of the configuration, with `RS256` and no other algorithm;
  - the issuer of the configuration, or the same value without its scheme, because Google documents both forms;
  - the client id as the audience;
  - an expiry, and a lifetime that holds on the `TimeProvider` of the host with an allowed skew of two minutes;
    a token with no start time is accepted;
  - the nonce of the sign-in, and an `at_hash` that fits the access token. The time stamp inside a nonce is not
    asked for: the caller bounds the age of a sign-in.
- The identity that leaves the project holds the subject, the e-mail address and the verified flag, and nothing
  else of a token. A token without `sub` or without `email`, or with a subject longer than 255 characters, is a
  failed sign-in. The verified flag is read with the truth-value reader of the library: it is true for the JSON
  value `true` and for the text `true` in any letter case; anything else, also a missing claim, is "not
  verified".
- Every failure is the one failed outcome with no detail: a refused exchange, a timeout, an answer that is not
  JSON, a token that does not pass a check. A request that its caller cancelled is not a failure: the
  cancellation is passed on.
- The log messages are source-generated in `GoogleLog`, each with a fixed event id. The project has the event
  ids from `6000` to `6999`:

  | Event id | Level | What it says |
  |----------|-------|--------------|
  | `6000` | Warning | The configuration of the provider could not be loaded; names the type of the exception |
  | `6001` | Warning | A code could not be redeemed; names the type of the exception |
  | `6002` | Warning | The token endpoint refused a code; names the status code |
  | `6003` | Warning | The load at the start of the host did not end in its bound; names the type of the exception |

  No message holds a code, a token, a state value, a nonce, a verifier, a subject, an e-mail address, the client
  secret or the text of an exception: a message of the library can hold parts of a token.

  A provider that cannot be reached at the start is the warning `6000` of the cache, once; the warning `6003`
  is written only for a load the cache did not end itself.
- Every time comes from the `TimeProvider` of the host.
- The tests are in the folder `Google/` of the integration tests: `IdentityProviderTests` for the port,
  `ClientRefusalTests` for every token the client refuses, `KeyRolloverTests` for the cache,
  `GoogleStartRuleTests` for the start rules, `GoogleHealthTests` for the warm-up and the health check, and
  `GoogleSecretLogTests` for a log without a secret. They run on a test host and reach the stand-in in process.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
