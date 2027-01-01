# ResumeConstructor.Core.Integration.GoogleStandIn

## Responsibility

The identity provider of local runs and tests: a small OpenID Connect provider inside the backend host, which
stands in for Google where there is no Google client. It serves a discovery document, its public keys, an
authorize page and a token endpoint under `/dev/google-stand-in/`, signs its ID tokens with a key it makes in
memory, and keeps its codes in memory. It calls nothing over a network and needs nothing installed.
`GoogleStandInRegistration.AddGoogleStandIn` adds its services, and `GoogleStandInRegistration.MapGoogleStandIn`
maps its routes.

## Allowed dependencies

- `ResumeConstructor.Core.Integration.Abstractions`

The stand-in never references API, API.Abstractions, Application, DAL or CompositionRoot. It uses the framework
reference `Microsoft.AspNetCore.App` for the types of the routes, of the service collection, of the options and
of the host environment, and adds no package: the tokens are signed with the cryptography of the base library.

## Rules

- It is an implementation project: its only public type is `GoogleStandInRegistration`, and everything else is
  `internal`. Only CompositionRoot and the test projects may reference it.
- It is for local runs and tests. The routes exist only on a host whose environment is Development and whose
  setting `Google:Provider` is `StandIn`, the constant `GoogleStandInRegistration.ProviderName`: on every other
  host `MapGoogleStandIn` maps nothing, so the paths are unknown paths there. The services are added on every
  host and do nothing until a route uses them.
- The routes are under `GoogleStandInRegistration.BasePath`, `/dev/google-stand-in`, outside `/api`: the rules
  of `/api` (the request header, JSON bodies) do not apply to them. Every route is mapped with
  `ExcludeFromDescription`, so none is part of the published OpenAPI document.

  | Route | What it answers |
  |-------|-----------------|
  | `GET /dev/google-stand-in/.well-known/openid-configuration` | The discovery document, or 503 while a test made it unavailable |
  | `GET /dev/google-stand-in/keys` | The key set with the one public key, or 503 while a test made it unavailable |
  | `GET /dev/google-stand-in/authorize` | The page, a refusal, or a redirect to the registered redirect address |
  | `POST /dev/google-stand-in/token` | The tokens of a code, or an error, for a form body |

- The settings are read by `GoogleStandInOptions` from two sections: `Google` (`Provider`, `Authority`,
  `ClientId`, `ClientSecret`) and `App` (`PublicAddress`). `GoogleStandInOptionsValidator` checks them when the
  host starts, and only on a host that uses the stand-in: there a missing or blank `Google:Authority`,
  `Google:ClientId`, `Google:ClientSecret` or `App:PublicAddress` stops the start, and the error names the
  setting and never a value. The client values of a local run are not secret: they guard nothing real.
- The issuer, the token endpoint and the address of the keys are built from `Google:Authority`, the address the
  backend reaches the stand-in at. The authorize address is built from `App:PublicAddress`, where the browser
  is. A slash at the end of either setting is dropped.
- The stand-in knows one client, the one of the settings, and one redirect address:
  `<App:PublicAddress>/api/account/google/callback`. It builds that address from its own settings and from
  nothing of a request, and it redirects nowhere else.
- The authorize route refuses a request before it shows the page and whatever the action is. It answers 400 with
  a short plain text and never redirects when the `client_id` is not the configured one, the `redirect_uri` is
  not exactly the registered redirect address, the `response_type` is not `code`, or the `code_challenge` or
  the `code_challenge_method` `S256` is missing.
- The page is a plain HTML form sent with `GET`, with no script and no style sheet. Its fields are `email`,
  `verified` (a checkbox with the value `true`, ticked at first), `sub` (optional) and `action` (`continue` or
  `cancel`, the two buttons). The parameters of the request travel through the form as hidden fields. Every
  value written into the page is HTML-encoded.
- The page is in English and is a developer page, not a screen of the product. It is the one exception to the
  rule that every text a person reads comes from the translation files of the web app, and to the rule that the
  server sends no sentence.
- The action continue keeps a code and redirects with `code` and `state`. Without an address it shows the page
  again with the status 400 and one line that asks for an address, and keeps no code. The action cancel
  redirects with `error=access_denied` and `state`, and keeps no code. The `state` is left out of a redirect
  when the request had none.
- A code is 32 random bytes as base64url text, kept in memory with what its token needs: the claims, the
  challenge, the redirect address and the time it was made. It is good for 60 seconds. The token endpoint
  removes it before it checks anything else, so a code is answered once and a request that is refused spends its
  code too. A code that nobody read is dropped when a new one is made after its lifetime.
- The address is kept as it was typed, without the blanks around it. The subject is the one the form names, or
  else the first 21 hexadecimal characters of the SHA-256 of the address in upper case (invariant culture). So
  one address is always the same account, whatever its letter case and after a restart too.
- The token endpoint reads a form body with `HttpRequest.ReadFormAsync` and answers JSON with `id_token`,
  `access_token` (a random value that opens nothing), `token_type` `Bearer` and `expires_in`. Its answers carry
  `Cache-Control: no-store`.
- The token endpoint takes the client id and the client secret from the form (`client_secret_post`) and compares
  each with `CryptographicOperations.FixedTimeEquals`. An error is JSON with the one member `error`, and the
  refusals are checked in this order:

  | Request | Answer |
  |---------|--------|
  | The body is not a form | 400 `invalid_request` |
  | The `client_id` or the `client_secret` is not the configured one | 401 `invalid_client` |
  | The `grant_type` is not `authorization_code` | 400 `unsupported_grant_type` |
  | The code is unknown, used or older than 60 seconds; the `redirect_uri` is not the one of the code; or the S256 hash of the `code_verifier` is not the challenge of the code | 400 `invalid_grant` |
- An ID token is signed by hand as `RS256`: the header and the payload as JSON, each as base64url text, and
  `RSA.SignData` with PKCS#1 v1.5 padding and SHA-256 over both. The payload holds `iss` (the authority), `aud`
  (the client id), `iat`, `exp` (five minutes later), `sub`, `email`, `email_verified` as a JSON boolean,
  `nonce` when the request had one, and `at_hash`, the left half of the SHA-256 of the access token.
- The signing key is a 2048-bit RSA key with a random key id. `StandInState`, one for the whole host, makes it
  when the state is first used and never stores it, so every start of a host has a new key and two hosts of one
  process share no key and no code.
- `StandInState.RollKey()` changes the signing key, as a provider does from time to time: a new key with a new
  id signs the tokens from then on, and the keys route serves the new key only. The state keeps every key it
  made until the host ends, and a token is always signed by the key its header names. Only a test calls
  `RollKey()`; no route does.
- The state counts what the two document routes serve: `ConfigurationsServed` for the discovery document and
  `KeySetsServed` for the key set. An answer of 503 is not counted. A test reads the counters to prove that a
  client asked, or did not ask.
- `StandInState.Switches`, a `StandInSwitches`, holds the misbehaviours a test can ask for. Every switch is off
  at first, and a switch stays as a test set it until the test sets it back.

  | Switch | What the stand-in does while it is on |
  |--------|----------------------------------------|
  | `WrongNonce` | The ID token holds a nonce that no request asked for |
  | `WrongAudience` | The ID token is for another client: its `aud` is not the configured client id |
  | `WrongIssuer` | The ID token names another issuer: its `iss` is not the authority |
  | `Expired` | The lifetime of the ID token ended an hour before it was made |
  | `SignWithUnpublishedKey` | The ID token is signed by a second key, whose id the keys route never serves |
  | `VerifiedAsString` | The claim `email_verified` is the JSON string `"true"` or `"false"`, not a JSON boolean |
  | `OmitSubject` | The ID token has no `sub` |
  | `OmitEmail` | The ID token has no `email` |
  | `DiscoveryUnavailable` | The discovery route and the keys route answer 503 with the JSON error `temporarily_unavailable` |

  The token endpoint reads the switches for each token it makes, and the two document routes read
  `DiscoveryUnavailable` for each request. The second key is made only when a token is first signed by it.
- Every time, the issue time and the age of a code and the two times of a token, comes from the `TimeProvider`
  of the host.
- The tests are in the folder `Google/` of the integration tests. `StandInProviderTests` and
  `StandInTokenTests` prove the stand-in itself and reach it over HTTP only. `ClientRefusalTests` and
  `KeyRolloverTests` prove the client of the identity provider against a stand-in that misbehaves: they take
  `StandInState` from the services of their host to set a switch, to change the key and to read the counters.
  The [testing document](../../../docs/testing.md#answers-of-external-providers) describes that harness.
- No query value, no form field and no header changes how the stand-in signs or what it claims beyond the
  address, the verified flag and the subject. A switch is set in the process only, through the state: no route
  reads a switch from a request, and no route sets one. So a person at the page of a local run cannot make the
  stand-in misbehave. `ClientRefusalTests` prove it for the name of every switch.
- The stand-in writes no log message of its own. The request log of the host writes the method, the path
  without the query, the status and the duration of each request, so no code, state value, nonce or token
  reaches a log. `GoogleSecretLogTests` prove it for whole flows.
- The authorize route writes its redirect on the response itself, the status 302 and the `Location` header, and
  returns the empty result. It never returns the redirect result of the framework, `TypedResults.Redirect`:
  that result writes its destination to the log at `Information`, and the destination holds the code and the
  state value. A new route of the stand-in that redirects follows the same rule.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
