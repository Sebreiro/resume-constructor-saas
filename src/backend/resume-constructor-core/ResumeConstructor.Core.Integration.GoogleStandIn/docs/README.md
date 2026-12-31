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
  | `GET /dev/google-stand-in/.well-known/openid-configuration` | The discovery document |
  | `GET /dev/google-stand-in/keys` | The key set with the one public key |
  | `GET /dev/google-stand-in/authorize` | The page, or a redirect to the registered redirect address |
  | `POST /dev/google-stand-in/token` | The tokens of a code, for a form body |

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
- The page is a plain HTML form sent with `GET`, with no script and no style sheet. Its fields are `email`,
  `verified` (a checkbox with the value `true`, ticked at first), `sub` (optional) and `action` (`continue` or
  `cancel`, the two buttons). The parameters of the request travel through the form as hidden fields. Every
  value written into the page is HTML-encoded.
- The page is in English and is a developer page, not a screen of the product. It is the one exception to the
  rule that every text a person reads comes from the translation files of the web app, and to the rule that the
  server sends no sentence.
- The action continue keeps a code and redirects with `code` and `state`. A code is 32 random bytes as base64url
  text, kept in memory with what its token needs. It is removed when the token endpoint reads it, so a code is
  answered once.
- The address is kept as it was typed, without the blanks around it. The subject is the one the form names, or
  else the first 21 hexadecimal characters of the SHA-256 of the address in upper case (invariant culture). So
  one address is always the same account, whatever its letter case and after a restart too.
- The token endpoint reads a form body with `HttpRequest.ReadFormAsync` and answers JSON with `id_token`,
  `access_token` (a random value that opens nothing), `token_type` `Bearer` and `expires_in`. Its answers carry
  `Cache-Control: no-store`.
- An ID token is signed by hand as `RS256`: the header and the payload as JSON, each as base64url text, and
  `RSA.SignData` with PKCS#1 v1.5 padding and SHA-256 over both. The payload holds `iss` (the authority), `aud`
  (the client id), `iat`, `exp` (five minutes later), `sub`, `email`, `email_verified` as a JSON boolean,
  `nonce` when the request had one, and `at_hash`, the left half of the SHA-256 of the access token.
- The signing key is a 2048-bit RSA key with a random key id. `StandInState`, one for the whole host, makes it
  when the state is first used and never stores it, so every start of a host has a new key and two hosts of one
  process share no key and no code.
- Every time, the issue time of a code and the two times of a token, comes from the `TimeProvider` of the host.
- No query value and no form field changes how the stand-in signs or what it claims beyond the address, the
  verified flag and the subject. No switch that makes the stand-in misbehave is reachable from the page or from
  any route.
- The stand-in writes no log message of its own. The request log of the host writes the method, the path
  without the query, the status and the duration of each request, so no code, state value, nonce or token
  reaches a log.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
