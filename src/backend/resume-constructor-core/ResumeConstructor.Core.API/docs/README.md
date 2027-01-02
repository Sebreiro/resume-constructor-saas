# ResumeConstructor.Core.API

## Responsibility

The HTTP layer: middleware, endpoints, the JSON contract and the published contract. `ApiRegistration.AddApi`
registers health checks, ProblemDetails, the shared JSON settings, request logging, the generator of the OpenAPI
document, the [limits](#request-protection) per client address and per account, the [session](#session) and the
[cookies of a sign-in with Google](#cookies-of-a-sign-in-with-google), and `ApiRegistration.UseApi` adds the
middleware in the [pipeline order](#pipeline-order) and maps the endpoints. Endpoints answer with
the DTOs of `API.Abstractions`, and a product endpoint reaches its use case through a port of
`Application.Abstractions`. Today the endpoints are the health endpoint, the service status endpoint, the
seventeen [account routes](#account-routes) (sign-up, the verification of an address, the request for a new
verification e-mail, sign-in, sign-out, the session, the request for a reset e-mail, the reset of a password,
the language of the account, the start of a sign-in with Google or of a connect, the callback of both, the
question whose sign-up with Google is pending, the sign-up with Google, the question which ways to sign in the
account has, the two routes that add and remove the password of the account, and the route that disconnects
Google), the [library routes](#library-routes) (the whole library, the save of the profile, and the changes of the
contacts, the jobs, the roles, the bullets, the summaries, the education entries, the spoken languages, the projects,
the certifications, the skill groups, the skills, the custom sections and their items), the eight
[resume routes](#resume-routes) and, in the Development environment only, the OpenAPI document.

## Folders

| Folder | What it holds |
|--------|---------------|
| `Account/` | The account routes under `/api/account/`: `AccountEndpoints` maps them, each of the seventeen routes is one class (`SignUpEndpoint`, `VerifyEmailEndpoint`, `ResendVerificationEndpoint`, `SignInEndpoint`, `SignOutEndpoint`, `SessionEndpoint`, `ForgotPasswordEndpoint`, `ResetPasswordEndpoint`, `LanguageEndpoint`, `GoogleStartEndpoint`, `GoogleCallbackEndpoint`, `GooglePendingSignUpEndpoint`, `GoogleSignUpEndpoint`, `SignInMethodsEndpoint`, `SetPasswordEndpoint`, `RemovePasswordEndpoint`, `GoogleUnlinkEndpoint`), `FieldErrorMapping` maps the field errors of a use case to the contract, `WayInAnswers` maps the outcome of a change of the ways to sign in to its answer, `GoogleCallbackLog` holds the error line of a callback that failed, and the cookies of a sign-in with Google have their helper (`GoogleCookies`), the payloads of the flow cookie and of the cookie of a pending sign-up (`GoogleFlowState`, `GooglePendingSignUp`), the builder of the addresses a sign-in sends the browser to (`GoogleRedirects`) and their settings with their check (`GoogleFlowOptions`, `GoogleFlowOptionsValidator`) |
| `Health/` | The writer of the health answer |
| `Json/` | The shared JSON settings and the enum converter |
| `Library/` | The library routes under `/api/library`: `LibraryEndpoints` maps them in one group, with the routes that change something in a group of their own inside it, `GetLibraryEndpoint` and `SaveProfileEndpoint` hold one route each, `ContactEndpoints`, `JobEndpoints`, `RoleEndpoints`, `BulletEndpoints`, `SummaryEndpoints`, `EducationEndpoints`, `SpokenLanguageEndpoints`, `ProjectEndpoints`, `CertificationEndpoints`, `SkillGroupEndpoints`, `SkillEndpoints`, `CustomSectionEndpoints` and `CustomItemEndpoints` the four routes of their kind, which `KindRoutes` maps for each of them, `LibraryAnswers` maps the outcome of a use case to its answer, and `LibraryResponses` maps between the types of the contract and those of the use cases, with `FlatItemResponses` and `GroupedItemResponses` for the sections beside the contacts and the jobs and `LanguageLevelNames` for the level of a spoken language |
| `OpenApi/` | The shape of the published OpenAPI document |
| `Problems/` | `ProblemResults`, the one way an endpoint writes an error answer: with a code, with field errors, or the one answer `503` without a code |
| `Protection/` | The request header check, the limit policies per client address and the limit of content changes per account with their settings, the answer of a request over a limit, the filter that keeps an answer out of every cache (`NoStoreAnswers`), and the greatest size of a request body |
| `Resumes/` | The resume routes under `/api/resumes`: `ResumesEndpoints` maps them in one group, with the routes that change something in a group of their own inside it, and holds the list and the creation, `ResumeEndpoints` holds the read, the rename and the deletion of one resume, `ResumeOrderEndpoints` its ticks and its two orders, and `ResumeResponses` maps between the types of the contract and those of the use cases |
| `ServiceStatus/` | The service status endpoint |
| `Session/` | The session: the names of the scheme, the cookie and the claims with the maker of the principal (`SessionAuthentication`), the settings with their check (`SessionOptions`, `SessionOptionsValidator`), the attributes of the cookie (`SessionCookieSetup`) and the events that answer `401` and `403` in place of a redirect and check the security stamp at an interval (`SessionCookieEvents`) |

## Allowed dependencies

- `ResumeConstructor.Core.API.Abstractions`
- `ResumeConstructor.Core.Application.Abstractions`

API never references Application, DAL or Domain. Its one package is `Microsoft.AspNetCore.OpenApi`, the built-in
generator of the OpenAPI document, pinned exactly.

## Rules

- It is an implementation project: its only public type is `ApiRegistration`, and everything else is `internal`.
  Only CompositionRoot and the test projects reference it.
- Route templates come from the constants of `ApiRoutes` in `API.Abstractions`, never from string literals in the
  endpoint mapping.
- The JSON contract is set once, in `JsonContract.Configure`. A number is read and written only as a JSON number.
- The published contract is shaped once, in `OpenApiContract.Configure`, and served at `/openapi/v1.json` in the
  Development environment only. It describes only the product routes under `/api/`, never the health endpoint.
  It names no server address, holds no text taken from the code and never offers `Unknown`.
- A product route is mapped with an operation name and one tag, and an error answer with `ProblemDetails`.
- An endpoint writes an error answer only through `ProblemResults` in `Problems/`: `Problem` for a status with a
  code of `ProblemCode`, `Validation` for `400` with the code `ValidationFailed` and the field errors, and
  `Unavailable` for the one [answer without a code](#errors), `503`. The answer has no detail. A review item of
  the [errors](../../../docs/code-architecture.md#errors) section of the code architecture.
- A response carries codes and values, never a sentence for a person to read.
- Authentication is one plain cookie scheme, registered here. API names no type of ASP.NET Core Identity, uses
  no sign-in manager and no cookie scheme of Identity: a use case of `Application.Abstractions` confirms the
  password, and API makes the principal itself.
  [0005 Accounts on Identity inside DAL](../../../docs/decisions/0005-accounts-on-identity-inside-dal.md) records
  the decision.
- No answer to a call of the app is a redirect: a request that needs a session and has none answers `401`. The
  callback of Google sign-in, which the app never calls, is the one route that answers with a redirect, and it
  always does.
- The [published contract](../../../docs/code-architecture.md#published-contract) section of the code
  architecture states these rules in full and names what enforces each.
- Its log messages are source-generated, each with a fixed event id from `4000` to `4999`. `4000`, an error,
  says that a callback of a trip to Google failed and names the type of the exception only.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.

## Errors

An unhandled exception becomes a `500` ProblemDetails body (RFC 9457), and an empty error response, such as a `404`
for an unknown path, gets a ProblemDetails body too. No exception text reaches a client. `UseApi` adds the exception
handler and the status-code pages first and then calls `UseRouting()` itself, so the handler also catches an
exception from routing. Request logging comes after routing, and a second exception handler comes after request
logging, so the handler that answers a failed endpoint runs before the request line is written.

A problem body may carry the member `code`, a value of `ProblemCode`, and the member `errors`, a list of
`FieldErrorResponseDto`. An endpoint puts them there through `ProblemResults`. `AddApi` gives a problem body
that has no code one by its status, for two statuses only: `NotSignedIn` for `401` and `RateLimited` for `429`.
`AddApi` also sets the route handlers not to throw for a request body that cannot be bound, so such a request
answers `400` as a problem body in the Development environment too.

Some error answers carry no code, and the app shows its general failure text for each of them:

- A request body that cannot be bound answers `400` without a code and without field errors, before the route
  runs: a body that is not JSON, a body without a member the contract requires, and an enum member with a value
  the contract does not name. So the start of a sign-in with Google answers this `400` for a body whose
  `purpose` is missing, is `Unknown` or is any other name or a number.
- `ProblemResults.Unavailable` answers `503`, the one answer of an endpoint without a code and the one `503` of
  the product routes: a service outside the product did not answer. Nothing in the request was wrong, and the
  same request may succeed later, so a client has nothing to decide by a code. Today only the start of a sign-in
  with Google gives it, when the identity provider cannot be reached.
- A `404` for an unknown path, a `413` for a body over the greatest size and a `500` carry none either.

```json
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"Bad Request","status":400,"code":"ValidationFailed","errors":[{"field":"password","code":"TooShort","limit":12},{"field":"email","code":"Required"}],"traceId":"00-…"}
```

## Pipeline order

`UseApi` adds the middleware in this order, and a change of the order changes what the tests in
`IntegrationTests/Http/` and `IntegrationTests/Protection/` prove:

1. `UseExceptionHandler`: the outermost step, so it also answers an exception from routing with a `500` problem
   body.
2. `UseStatusCodePages`: gives an empty error answer, such as a `404` for an unknown path, a problem body.
3. `UseRouting`: called explicitly, so the two steps above wrap it; every later step knows the matched route.
4. `UseHttpLogging`: after routing, so it sees the logging metadata of the route, and before every step that can
   refuse a request, so a refused request writes its request log line.
5. `UseExceptionHandler`: a second handler inside request logging, so the request log line of a failed endpoint
   says `500`.
6. `UseMiddleware<RequestHeaderMiddleware>`: the request header check, before every endpoint; it needs no
   endpoint, so it also refuses a path without a route. It stands before the rate limiter, so a request it
   refuses takes no permit of a limit: a page of another site cannot send the header, so it cannot use up the
   permits of a visitor's address.
7. `UseRateLimiter`: after routing, which it needs to find the limit policy of the matched route.
8. `UseMiddleware<RequestBodyLimitMiddleware>`: the greatest size of a request body, before every endpoint, so
   no route reads a larger body. It stands after the header check and the rate limiter, so no body of a request
   they refuse is read.
9. `UseAuthentication`: reads the session cookie and sets the user of the request. It stands after the header
   check, the rate limiter and the body limit, so a request they refuse never has its cookie read.
10. `UseAuthorization`: answers a request to a route that needs a session and has none; it needs the user that
    authentication set.
11. The endpoints. An endpoint filter runs here, so `ContentChangeLimit` knows the account of the session: it
    counts the changes of one account, which the rate limiter of step 7 could not tell apart.

Request logging follows routing and precedes every step that can refuse a request: the request header check,
the rate limiter, the body limit and authorization. So a request refused for the missing header, for a limit,
for the size of its body or for a missing session writes its request log line with the status the client gets.

## Session

A session is one cookie of plain ASP.NET Core cookie authentication. `AddApi` registers one scheme,
`SessionAuthentication.Scheme`, as the default scheme and the scheme of challenges, and `Session/` holds
everything else. [0005 Accounts on Identity inside DAL](../../../docs/decisions/0005-accounts-on-identity-inside-dal.md)
records why the session is built this way.

- **The principal** holds two claims and nothing else: the id of the account
  (`SessionAuthentication.AccountIdClaim`) and the security stamp the account had when it signed in
  (`SessionAuthentication.StampClaim`). It holds no address, no name and no role.
  `SessionAuthentication.CreatePrincipal` makes it.
- **The cookie** is set by `SessionCookieSetup` from `SessionOptions`, the section `Session` of the settings:

  | Attribute | Value | From |
  |-----------|-------|------|
  | Name | `rc_session` | `SessionAuthentication.CookieName` |
  | `HttpOnly` | always, so no script reads the cookie | fixed |
  | `SameSite` | `Lax`, so no cross-site form post carries the cookie | fixed |
  | Path | `/` | fixed |
  | `Secure` | always, or only on an answer to a request over HTTPS | `Session:CookieSecure` (`Always` or `SameAsRequest`) |
  | Expiry | the lifetime after the last renewal; a request in the second half of the lifetime renews the cookie | `Session:Lifetime` |

  The cookie is always persistent: it has an expiry, so it outlives the browser session. Its value is protected
  by the Data Protection keys that DAL stores.
- **The lifetime slides**: a request in the second half of `Session:Lifetime` gets the cookie again with a full
  lifetime from then, and a session that is not used for the lifetime ends, which `SessionLifetimeTests` in
  `IntegrationTests/Session/` prove on a test clock.
- **The settings** are checked when the host starts: `SessionOptionsValidator` refuses a host whose
  `Session:Lifetime` or `Session:StampCheckInterval` is not greater than zero, and names the setting.
- **The start refusal**: `SessionOptionsValidator` also refuses a host outside the Development environment whose
  `Session:CookieSecure` is not `Always`, and names the setting, so no such host issues a cookie without
  `Secure`, which `SessionStartupTests` in `IntegrationTests/Hosting/` prove.
- **The events**, `SessionCookieEvents`, answer a request that needs a session and has none with `401`, and a
  request that is not allowed with `403`, and set no `Location` header. `LanguageTests` in
  `IntegrationTests/Account/` reach the `401` through the language route, the first route that needs a session.
  No route refuses a signed-in caller yet, so no test reaches the `403`.
- **The stamp check**: once the cookie is as old as `Session:StampCheckInterval`, `SessionCookieEvents` compares
  the stamp of the session with the stored one through `ISessionService.IsStampCurrentAsync`, issues the cookie
  again for a current stamp, and ends the session and deletes the cookie for an outdated stamp or a missing
  account, which leaves the sessions of other browsers a window of at most one interval after a password reset
  and which `SessionStampTests` in `IntegrationTests/Session/` prove. In that window such a session changes no
  way in: the routes that do so read the stamp with `SessionAuthentication.TryGetSession` and pass it to the use
  case, and a stamp that is outdated when the change would be stored ends the session with `401` `NotSignedIn`,
  which `OutdatedSessionTests` in `IntegrationTests/Session/` prove.
- **A change of a way in**: adding or removing the password of an account, and connecting or disconnecting
  Google, gives the account a new security stamp, which outdates every session of the account, the session of
  the request included. So the route that made the change issues the cookie of this browser again:
  `WayInAnswers` signs the principal of the new stamp in with the session scheme, persistent, as
  `SignInEndpoint` does, and [the callback](#the-callback) does the same for a connect. The browser that made
  the change stays signed in. Every other session of the account ends at its next stamp check, at most one
  interval later. An answer that changes nothing sets no cookie and ends no session. `WayInStampTests` in
  `IntegrationTests/Session/`, and `GoogleConnectTests` and `GoogleUnlinkTests` in `IntegrationTests/Google/`,
  prove it on a test clock. See [the ways to sign in](#the-ways-to-sign-in).

`SignInEndpoint` issues the cookie: `POST /api/account/sign-in` (`ApiRoutes.AccountSignIn`, the operation
`signIn`) asks `ISignInService` of `Application.Abstractions` and, for a sign-in that is accepted, signs the
principal in with the session scheme and answers `204`. Every other outcome is a problem body and sets no cookie:

| Outcome | Status | Code |
|---------|--------|------|
| An empty address or password | `400` | `ValidationFailed`, with a field error `Required` per empty field |
| An address without an account, a wrong password, or a locked account with any password | `401` | `InvalidCredentials` |
| The right password of an account whose address is not verified | `403` | `EmailNotVerified` |

A locked account is answered exactly as an address without an account: the same status, body and headers, with
no `Retry-After` header, after the same single hash, whichever client asks. So no answer of the route tells that
an address has an account or that an account is locked. The `429` of the route comes only from the sign-in
limit of the client address.

An address of more than 254 characters and a password longer than `Account:PasswordMaxLength` get that same
answer, and no password is hashed for them: sign-up and the reset of a password refuse such values, so no
account has them.

## Cookies of a sign-in with Google

A sign-in with Google takes two requests of one browser: the start, and the callback the identity provider
sends the browser back to. A connect, by which a signed-in user links a Google account to the account of the
session, takes the same two requests. The service stores nothing between them. What it has to keep rests in a cookie of
that browser, and `GoogleCookies` in `Account/` is the one class that writes, reads and deletes such a cookie.
`AddApi` registers one instance of it for the host.

- **The flow cookie** holds `GoogleFlowState`: the state value, the nonce and the PKCE verifier of the sign-in,
  its purpose (`GooglePurpose`: `SignIn` or `Connect`), the id of the account of the session for a connect and
  nothing for a sign-in, the return path the app gave for a sign-in and none for a connect, and the time the
  sign-in was started.

  | Attribute | Value | From |
  |-----------|-------|------|
  | Name | `rc_google_flow` | `GoogleCookies.FlowCookieName` |
  | `HttpOnly` | always, so no script reads the cookie | fixed |
  | `SameSite` | `Lax`, so the browser sends the cookie when the identity provider sends it back to the callback | fixed |
  | Path | `/api/account/google`, so only the routes of the sign-in with Google get the cookie | `GoogleCookies.CookiePath` |
  | `Secure` | as the session cookie: always, or only on an answer to a request over HTTPS | `Session:CookieSecure` |
  | Max age | the time a sign-in at Google may take | `Google:FlowLifetime` |

- **The value is protected**: the payload is JSON that Data Protection encrypts and signs, with the keys that
  DAL stores and with a purpose of the cookie's own, `GoogleCookies.FlowPurpose`. So a browser can neither read
  the state value, the nonce and the verifier nor change them, and no other protected value of the service
  reads as a flow cookie.
- **The lifetime is counted by the service**: the time the sign-in was started is inside the payload, and
  `GoogleCookies.TakeFlow` compares it with the clock of the service. The max age only asks the browser to drop
  the cookie. A cookie that was issued `Google:FlowLifetime` ago or earlier reads as none.
- **The cookie is used once**: `TakeFlow` deletes the cookie on the answer before it reads it, whatever the
  request carries. A request without the cookie, a value that was changed or made by a client and a cookie that
  is too old all read as none, and no read throws. A second start of the same browser replaces the cookie, so
  the earlier sign-in of that browser has ended.
- **A callback with a wrong state ends the trip that is running**, because the cookie is deleted before the
  state values are compared. So a visitor who starts in two tabs and finishes the first one gets `failed` in
  both, and a link on another site to the callback with any state ends a sign-in or a connect that is under way.
  This is accepted: nothing is opened and nothing is linked, and the visitor starts again.
- **The return path** is kept as the app gave it when it has at most 512 characters
  (`GoogleStartEndpoint.MaxReturnToLength`) and takes at most 2000 bytes in the payload
  (`GoogleStartEndpoint.MaxReturnToBytes`), and is not kept otherwise. The second limit is for a path with many
  characters outside ASCII, `&` or `+`, which JSON writes as six bytes each: without it the flow cookie could be
  larger than the 4096 bytes a browser keeps, and the sign-in would fail. The service never reads it and never
  sends the browser to it: it gives it back to the app, which decides by its own list of paths.
- **The cookie of a pending sign-up**, `rc_google_sign_up` (`GoogleCookies.PendingSignUpCookieName`), holds
  `GooglePendingSignUp`: the subject and the address of the Google account, and the time the callback started
  the sign-up. The callback sets it when a sign-in with a Google account that no account is linked to starts a
  sign-up, and it waits for the acceptance of the documents. It has the attributes of the flow cookie, with the
  max age `Google:SignUpLifetime`, and is protected with a purpose of its own,
  `GoogleCookies.PendingSignUpPurpose`, so neither cookie reads as the other. `ReadPendingSignUp` reads it and
  leaves it in place; a cookie that is missing, changed or was issued `Google:SignUpLifetime` ago or earlier
  reads as none. Every callback whose state matched deletes it before anything else, so a browser holds only
  the sign-up of its last sign-in at Google. The two routes of
  [the sign-up with Google](#the-sign-up-with-google) read it: the question whose sign-up is pending leaves it
  as it is, and the sign-up deletes it (`DeletePendingSignUp`) when it makes the account and when the sign-up
  can no longer be finished.
- **An answer names a cookie once**: a cookie that is set replaces what the same answer said of it before. So
  the callback, which deletes the cookie of a pending sign-up and may then start a sign-up, sends one
  `Set-Cookie` for it.
- **The settings**, `GoogleFlowOptions`, are bound from two sections: `Google:FlowLifetime` and
  `Google:SignUpLifetime` from the section `Google`, and `App:PublicAddress` from the section `App`.
  `GoogleFlowOptionsValidator` refuses a host whose `Google:FlowLifetime` or `Google:SignUpLifetime` is not
  greater than zero, and names the setting.
- **No value of a cookie reaches a log**: `GoogleCookies` writes no log line. The one line of the routes is the
  error `4000` of a callback that failed with an exception, which names the type of the exception and nothing
  else. Request logging writes no header, no body and no query of an address.

`GoogleStartEndpoint` sets the flow cookie: `POST /api/account/google/start` (`ApiRoutes.AccountGoogleStart`,
the operation `googleStart`) asks `IGoogleSignInService` of `Application.Abstractions` for the address of the
identity provider, sets the cookie and answers `200` with that address, which the app moves the browser to. The
answer carries `Cache-Control: no-store`. A caller who is signed in may start a sign-in too. Every other outcome
is a problem body and sets no flow cookie:

| Outcome | Status | Code |
|---------|--------|------|
| A body whose `purpose` is missing or is no value of the contract | `400` | none: the body [cannot be bound](#errors) |
| A request without the request header | `400` | `RequestHeaderMissing` |
| The purpose `Connect` without a session | `401` | `NotSignedIn` |
| The purpose `Connect` with a session whose account is gone, or whose security stamp is outdated, as after a password reset | `401` | `NotSignedIn`; the session is ended and its cookie deleted |
| The purpose `Connect` for an account that has a Google link | `409` | `GoogleAlreadyConnected` |
| A client address over the limit of starts | `429` | `RateLimited`, with a `Retry-After` header |
| The identity provider cannot be reached | `503` | none: `ProblemResults.Unavailable` |

The purpose `Connect` starts a connect. The route does not require authorization, because a sign-in starts
without a session; for a connect the handler reads the account from the session and from nowhere else, asks
`ISessionService.IsStampCurrentAsync` whether the session is still current, and asks
`IGoogleConnectService.CheckAsync` of `Application.Abstractions` before the identity provider is asked. The flow
cookie of a connect holds the id of that account, which the callback compares with its own session, and no
return path, whatever the body holds: a connect ends on the account page. `GoogleConnectTests` in
`IntegrationTests/Google/` prove the rows of a connect.

The redirect address the route gives the identity provider is `App:PublicAddress`, without a slash at its end,
followed by `ApiRoutes.AccountGoogleCallback` (`GoogleStartEndpoint.RedirectAddressOf`). It is never built from
the `Host` header or the scheme of a request, so a request with a forged header cannot make the provider send a
code to another site. `GoogleStartTests` in `IntegrationTests/Google/` prove this part.

### The callback

`GoogleCallbackEndpoint` finishes a sign-in and a connect: `GET /api/account/google/callback`
(`ApiRoutes.AccountGoogleCallback`) is the address the identity provider sends the browser back to. It is the
one `GET` of the product that changes something, it is no request of the app, and it is left out of the
[published contract](#published-contract). It never answers with a problem body or a page: every answer is a
`302` to a page of the app, with `Cache-Control: no-store` and no body. It works in this order, and a step that
ends the sign-in or the connect runs none of the later ones:

1. The limit of callbacks per client address, `GoogleCallbackLimitPolicy`.
2. `GoogleCookies.TakeFlow` reads the flow cookie and deletes it.
3. The state value of the address is compared with the one of the flow cookie, over their bytes in fixed time
   (`CryptographicOperations.FixedTimeEquals`). Without a readable flow cookie, and with another state, the
   result is `failed`. Up to here the callback read nothing else of the request and changed nothing else.
4. The cookie of a pending sign-up is deleted.
5. A flow cookie whose purpose is neither `SignIn` nor `Connect` ends as `failed`.
6. An `error` value of the provider ends the sign-in or the connect without a call to the provider:
   `access_denied` as `cancelled`, every other value as `failed`, also when a code comes with it.
7. A missing code ends as `failed`.
8. For a sign-in, `IGoogleSignInService.CompleteAsync` redeems the code and applies the
   [linking rule](../../../docs/code-architecture.md#the-linking-rule).
9. For a connect, the session of this browser must be the account the flow cookie names. Without a session, and
   with the session of another account, the connect ends as `failed` before the provider is called: the code is
   not redeemed and nothing is linked. Otherwise `IGoogleConnectService.ConnectAsync` redeems the code and links
   the Google account to the account of the session, by its subject. The security stamp of the session is
   compared when the link is stored, so a password reset between the start and that moment ends the connect as
   `failed`, and the browser gets no new session. The linking rule is not applied: no address is compared, and
   what Google says about the address is not asked.

An exception in the steps 4 to 9, as from a database that cannot be written, ends the sign-in or the connect as
`failed` too, since a browser that came from Google would show a problem body as a page with no way on. The
callback writes one line at `Error` (`GoogleCallbackLog`, event id `4000`) with the type of the exception and
nothing else of it. The exception can come after a change was stored; the page the browser is sent to reads the
stored state again. Only a fault before the handler, as in the check of the session cookie that every route
shares, still ends as the [problem body](#errors) of any route. `GoogleCallbackErrorTests` in
`IntegrationTests/Google/` prove it for a sign-in and a connect.

The callback reads the values `state`, `error` and `code` of its address and nothing else; any other value is
ignored. The account a connect links is never a value of the request.

A sign-in ends on one of these pages:

| Outcome | The browser is sent to | Cookies of the answer |
|---------|------------------------|-----------------------|
| An account stores a link to the Google account | `/sign-in`, with no result | The session cookie is set, as a sign-in with a password sets it |
| A sign-up with Google starts | `/sign-up/google` | The cookie of a pending sign-up is set |
| The person cancelled at Google | `/sign-in?google=cancelled` | None is set |
| Google does not call the address verified, and no account is linked | `/sign-in?google=email-not-verified` | None is set |
| An account whose address is verified holds the address, and is not linked to this Google account | `/sign-in?google=account-exists` | None is set |
| Anything else: no flow cookie or one that cannot be read, another state, an error of the provider, no code, a code the provider does not redeem, a linked account whose address is not verified, an error in the work of the callback | `/sign-in?google=failed` | None is set |
| The client address is over the limit of callbacks | `/sign-in?google=failed` | None is set; the flow cookie is deleted and nothing of the request is read |

A connect always ends on the account page, from the moment its flow cookie is read:

| Outcome of a connect | The browser is sent to | Cookies of the answer |
|----------------------|------------------------|-----------------------|
| The Google account is linked to the account of the session now | `/account?google=connected` | The session cookie is set again, with the new security stamp |
| The account got the link to this same Google account since the start, as from a second tab | `/account?google=connected` | None is set, and nothing is changed |
| Another account is linked to the Google account | `/account?google=google-in-use` | None is set |
| The person cancelled at Google | `/account?google=cancelled` | None is set |
| Anything else: another state, an error of the provider, no code, no session, the session of another account, a code the provider does not redeem, an account that is linked to another Google account by now, an account that is gone, a session whose security stamp is outdated, an error in the work of the callback | `/account?google=failed` | None is set |
| The client address is over the limit of callbacks | `/sign-in?google=failed`, as for a sign-in: the limit reads nothing of the request, so it does not know the purpose | None is set; the flow cookie is deleted |

No connect sets the cookie of a pending sign-up, makes an account or signs another account in, and no connect
sends an e-mail.

Every answer that took the flow cookie deletes it. The result is one value of the address, `google`
(`GoogleResultCodes.QueryName`), with a code of `GoogleResultCodes` of the contract; the app turns it into a
text. An address of the sign-in page also holds the return path of the start as the value `returnTo`, before
the result, whenever the flow cookie could be read, also after a refusal. An address of the account page holds
the result alone. `GoogleRedirects` builds every
address from `App:PublicAddress` and a fixed path, and escapes the return path as one value of the query.
Nothing of a request is part of an address: not the `Host` header, not the scheme and not a value of the
query, so the callback cannot be made to send a browser to another site. The return path is given back to the
app and never read: the app decides by its own list of paths whether it follows it.

The redirect is written on the response itself (`HttpResponse.Redirect`) and the handler returns the empty
result. The redirect result of the framework is not used, because it writes its destination to the log, and a
destination holds the return path, a text a browser gave. `GoogleSignInFlowTests`,
`GoogleCallbackRefusalTests`, `LinkingRuleTests` and `GoogleConnectTests` in `IntegrationTests/Google/` prove
this part.

## Account routes

`AccountEndpoints.MapAccount` maps seventeen routes under `/api/account/`. Each is one class of `Account/` and
reaches its use case through a port of `Application.Abstractions`, but the question whose sign-up with Google
is pending, which only reads a cookie. Sixteen are part of the published contract,
with the tag `account` and an operation name each; [the callback](#the-callback) of a sign-in with Google is
not, and has neither. An answer that is not `200` or `204` is a problem body with the code of the table; the
one answer without a code is the `503` of `googleStart`, and the callback answers with a redirect only.

| Route | Operation | Answers |
|-------|-----------|---------|
| `POST /api/account/sign-up` | `signUp` | `204`; `400` `ValidationFailed` with field errors; `409` `DocumentsChanged`; `429` `RateLimited` |
| `POST /api/account/verify-email` | `verifyEmail` | `204`; `400` `LinkInvalid`; `429` `RateLimited` |
| `POST /api/account/resend-verification` | `resendVerification` | `204`, the same for every address shaped like one; `400` `ValidationFailed` with a field error on `email`; `429` `RateLimited` |
| `POST /api/account/sign-in` | `signIn` | `204` with the session cookie; `400` `ValidationFailed` with field errors; `401` `InvalidCredentials`; `403` `EmailNotVerified`; `429` `RateLimited` |
| `POST /api/account/sign-out` | `signOut` | `204`, which deletes the session cookie of the browser that calls it, also for a caller who is not signed in |
| `GET /api/account/session` | `getSession` | `200` with the state `SignedIn` or `SignedOut` |
| `POST /api/account/forgot-password` | `forgotPassword` | `204`, the same for every address shaped like one; `400` `ValidationFailed` with a field error on `email`; `429` `RateLimited` |
| `POST /api/account/reset-password` | `resetPassword` | `204`, which deletes the session cookie of the browser that did the reset, whether it was signed in or not; `400` `ValidationFailed` with a field error on `newPassword`, which leaves the link usable; `400` `LinkInvalid` for every link that cannot be used; `429` `RateLimited`. No answer signs anybody in |
| `PUT /api/account/language` | `setLanguage` | `204`; `400` `ValidationFailed` with a field error on `language`; `401` `NotSignedIn` |
| `POST /api/account/google/start` | `googleStart` | `200` with the address of the identity provider and the [flow cookie](#cookies-of-a-sign-in-with-google); `400` without a code for a body whose `purpose` cannot be read; for the purpose `Connect` also `401` `NotSignedIn` and `409` `GoogleAlreadyConnected`; `429` `RateLimited`; `503` without a code when the identity provider cannot be reached |
| `GET /api/account/google/callback` | none: the route is not in the published contract | `302` to a page of the app, always: see [the callback](#the-callback) |
| `GET /api/account/google/pending-sign-up` | `getGooglePendingSignUp` | `200` with the state `Pending` and the address Google reported, or with the state `None`: see [the sign-up with Google](#the-sign-up-with-google) |
| `POST /api/account/google/sign-up` | `googleSignUp` | `204` with the session cookie; `400` `ValidationFailed` with field errors; `409` `DocumentsChanged`; `409` `GoogleSignUpExpired`; `429` `RateLimited`: see [the sign-up with Google](#the-sign-up-with-google) |
| `GET /api/account/sign-in-methods` | `getSignInMethods` | `200` with `hasPassword` and `hasGoogle`; `401` `NotSignedIn`: see [the ways to sign in](#the-ways-to-sign-in) |
| `POST /api/account/set-password` | `setPassword` | `204` with the session cookie, issued again; `400` `ValidationFailed` with a field error on `newPassword`; `401` `NotSignedIn`; `409` `PasswordAlreadySet`; `429` `RateLimited`: see [the ways to sign in](#the-ways-to-sign-in) |
| `POST /api/account/remove-password` | `removePassword` | `204` with the session cookie, issued again, or `204` without a cookie for an account that has no password; `401` `NotSignedIn`; `409` `LastSignInMethod`: see [the ways to sign in](#the-ways-to-sign-in) |
| `POST /api/account/google/unlink` | `googleUnlink` | `204` with the session cookie, issued again, or `204` without a cookie for an account that has no Google link; `401` `NotSignedIn`; `409` `LastSignInMethod`: see [the ways to sign in](#the-ways-to-sign-in) |

Every other session of an account whose password was reset ends at its first call after the stamp check
interval, as the [session](#session) section says of the stamp check.

The answer `204` of `signUp` is the same for a new address and for one that has an account, so it does not
tell which it was. What the call causes differs. An account whose address is verified is not changed, and its
owner gets the e-mail "you already have an account", which names the password and Google as the ways in. An
account whose address is not verified starts its sign-up again: its password is removed and the password of
the call is not stored, every verification link sent before answers `LinkInvalid`, its consents and its
language are those of the call, and the verification e-mail is sent again, at most once in
`Account:MailInterval`. Inside that interval the earlier link ends and no new e-mail is sent, and
`resendVerification` sends a link after it. So an account that two sign-ups touched has no password when its
address is verified. The answer `204` of `verifyEmail` is the same for every account; for an account that has
no password and no link of Google the call also sends the reset-password e-mail, and the reader of the mailbox
sets the password through `resetPassword`. `signIn` answers `401` `InvalidCredentials` for an account that has
no password, as for an address without an account. `SignUpKnownAddressTests`, `SignUpTwiceTests` and
`PasswordlessSignInTests` prove this.

Every route that is not a `GET` is also under the [request header check](#request-protection), so it can
answer `400` with the code `RequestHeaderMissing`, and every route of the published contract declares `500` as
a problem body. Every limited route of the published contract declares its `429`, except `verifyEmail` and
`resetPassword`: the rate limiter gives them that answer too, and the published document does not name it. A
request whose body is over the [greatest size](#request-protection) answers `413` on every route.
`ResetPasswordTests` in `IntegrationTests/Account/` prove the row of `resetPassword`, and the test class of each
other route proves its row, in the same folder or, for a Google route, in `IntegrationTests/Google/`.

### The sign-up with Google

A sign-in at Google with a Google account that no account is linked to ends on the page of the app that
finishes a sign-up, with the [cookie of a pending sign-up](#cookies-of-a-sign-in-with-google) in the browser.
Two routes serve that page. Who signs up is what the cookie holds and nothing else: no body names an address
or a Google account, and `GoogleSignUpRequestDto` has no member for either.

`GooglePendingSignUpEndpoint`, `GET /api/account/google/pending-sign-up`
(`ApiRoutes.AccountGooglePendingSignUp`, the operation `getGooglePendingSignUp`), tells the page whose sign-up
is pending, because no script can read the cookie. It needs no session, takes no limit, asks no use case and
no stored data, and always answers `200` with `Cache-Control: no-store`. It never sets, renews or deletes the
cookie, and its answer never holds the subject of the Google account.

| The browser carries | Answer |
|---------------------|--------|
| A cookie of a pending sign-up that can be read and is younger than `Google:SignUpLifetime` | `200` with the state `Pending` and `email`, the address Google reported |
| No such cookie, one that cannot be read, or one that is too old | `200` with the state `None` and no other member; the three cases answer alike |

`GoogleSignUpEndpoint`, `POST /api/account/google/sign-up` (`ApiRoutes.AccountGoogleSignUp`, the operation
`googleSignUp`), finishes the sign-up. Its body, `GoogleSignUpRequestDto`, holds the acceptance of the two
documents, their version names and the language of the app. The route takes the limit
`GoogleSignUpLimitPolicy`, reads the cookie, and passes what the cookie and the body hold to
`IGoogleSignUpService` of `Application.Abstractions`. Its outcomes, in the order they are decided:

| Outcome | Answer | The cookie of a pending sign-up | What is stored |
|---------|--------|---------------------------------|----------------|
| The client address is over the limit | `429` `RateLimited` with `Retry-After` | Kept | Nothing |
| No cookie of a pending sign-up, one that cannot be read, or one that is too old, whatever the body holds | `409` `GoogleSignUpExpired` | Deleted | Nothing |
| The subject of the cookie is empty or longer than 255 characters, or its address is not an address the product accepts | `409` `GoogleSignUpExpired` | Deleted | Nothing |
| The body does not carry the acceptance, or its language code is not shaped like one | `400` `ValidationFailed` with a field error on `acceptsDocuments` (`Required`) or on `language` (`Invalid`), every broken rule at once | Kept, so the visitor corrects the form and sends it again | Nothing |
| The body names another version of the terms of service or of the privacy policy than the current one | `409` `DocumentsChanged` | Kept | Nothing |
| An account whose address is verified holds the address by now, or an account is linked to the Google account by now | `409` `GoogleSignUpExpired` | Deleted | Nothing, and no account is changed |
| Anything else | `204` with the session cookie, persistent, as a sign-in with a password sets it | Deleted | The account, with a verified address and no password, its two consents, the language of the body and its link to the Google account |

An account that holds the address without a verified address is deleted whole when the new account is made,
in the same step: whoever signed up with a password for an address of somebody else keeps nothing, so that
password and every verification link sent for it stop working. Nothing is deleted before the visitor accepts.
The address of the new account is the address of the cookie without the blanks around it, in the letter case
Google sent. No e-mail is sent. No refusal sets a session cookie, and no answer is a redirect. A caller who is
signed in already is not refused: the new session replaces the old one. After `GoogleSignUpExpired` the
visitor starts again with a sign-in at Google, which tells what holds now. `GoogleSignUpTests` and
`UnverifiedReplacementTests` in `IntegrationTests/Google/` prove this part.

### The ways to sign in

An account has up to two ways in: a password, and a link to a Google account. The link of a reset e-mail is not
one. Four routes serve the part "Ways to sign in" of the account page. Each requires a session, reads the
account from the session and from nowhere else, and asks `ISignInMethodsService` of `Application.Abstractions`.
Connecting Google is not one of the four: it is a trip to Google, which begins at the start route with the
purpose `Connect` and ends at [the callback](#the-callback). No body names an account or an address. A request
without a session answers `401` `NotSignedIn` and sets no cookie. A session whose account is gone is ended: the
answer is `401` `NotSignedIn` and deletes the session cookie. The three changes answer a session whose security
stamp is outdated in the same way and store nothing, unless a row below refuses the change first. No answer is a
redirect, and no route sends an e-mail.

`SignInMethodsEndpoint`, `GET /api/account/sign-in-methods` (`ApiRoutes.AccountSignInMethods`, the operation
`getSignInMethods`), answers `200` with `SignInMethodsResponseDto`: `hasPassword` and `hasGoogle`, and nothing
else, so no password hash and nothing of the Google account. The session answer does not hold the two values,
so it keeps the members it had. Every answer carries `Cache-Control: no-store`. The route takes no limit.

`SetPasswordEndpoint`, `POST /api/account/set-password` (`ApiRoutes.AccountSetPassword`, the operation
`setPassword`), gives a password to an account that has none. Its body, `SetPasswordRequestDto`, holds
`newPassword` alone: the route asks for no present password, because it serves only an account without one.
It takes `ResetPasswordLimitPolicy`, the limit of `resetPassword`, per client address, because it hashes one
password as that route does.

| Outcome | Answer | The session cookie | What is stored |
|---------|--------|--------------------|----------------|
| The client address is over the limit | `429` `RateLimited` with `Retry-After` | Not set | Nothing |
| The password is empty, shorter than `Account:PasswordMinLength` or longer than `Account:PasswordMaxLength` | `400` `ValidationFailed` with one field error on `newPassword`: `Required`, `TooShort` or `TooLong`, with the limit | Not set | Nothing |
| The account has a password | `409` `PasswordAlreadySet` | Not set | Nothing: the password the account has is kept |
| Anything else | `204` with no body | Set again, with the new security stamp | The password, as it was typed, and a new security stamp |

`RemovePasswordEndpoint`, `POST /api/account/remove-password` (`ApiRoutes.AccountRemovePassword`, the
operation `removePassword`), removes the password of the account. The request has no body, and the route
takes no limit: it checks no secret, hashes no password and sends no e-mail.

| Outcome | Answer | The session cookie | What is stored |
|---------|--------|--------------------|----------------|
| The account has no password | `204` with no body | Not set | Nothing: the account keeps its security stamp, and no session ends |
| The account has a password and no Google link | `409` `LastSignInMethod` | Not set | Nothing: the password still signs in |
| Anything else | `204` with no body | Set again, with the new security stamp | The account without a password, and a new security stamp |

After a removal, a sign-in with the removed password is answered exactly as a wrong password is. A removed
password can be added again, with any value the length rule allows.

`GoogleUnlinkEndpoint`, `POST /api/account/google/unlink` (`ApiRoutes.AccountGoogleUnlink`, the operation
`googleUnlink`), removes the link of the account to its Google account. The request has no body, and the route
takes no limit: it checks no secret, calls no identity provider and sends no e-mail.

| Outcome | Answer | The session cookie | What is stored |
|---------|--------|--------------------|----------------|
| The account has no Google link | `204` with no body | Not set | Nothing: the account keeps its security stamp, and no session ends |
| The account has a Google link and no password | `409` `LastSignInMethod` | Not set | Nothing: the Google account still opens the account |
| Anything else | `204` with no body | Set again, with the new security stamp | The account without a Google link, and a new security stamp |

After a disconnect the Google account is linked to no account. A sign-in with it follows the
[linking rule](../../../docs/code-architecture.md#the-linking-rule) as for any Google account without a link,
so it does not open the account it was linked to, and it can be connected again, to this account or to another.
The removal of the password and the disconnect, sent at the same moment, leave one way in: one is answered
`204` and the other `409` `LastSignInMethod`.

`WayInAnswers` makes the answer of the three changes from the outcome of the use case, so the three routes
answer alike. An answer that made a change sets the session cookie again, as the [session](#session) section
says of a change of a way in: the browser that made the change stays signed in, and every other session of the
account ends at its next stamp check. `SignInMethodsTests` and `PasswordWayInTests` in
`IntegrationTests/Account/`, `GoogleUnlinkTests` in `IntegrationTests/Google/`, and `WayInStampTests` and
`OutdatedSessionTests` in `IntegrationTests/Session/` prove this part.

## Library routes

`LibraryEndpoints.MapLibrary` maps the routes under `/api/library` in one group. The group gives each route the tag
`library`, the need of a session, the header `Cache-Control: no-store`, and the declared answers `401` and `500`.
The read and the save of the profile are one class each, and the four routes of one kind of item share a class. Each
route reaches its use case through a port of `Application.Abstractions`.

The four routes of a kind come from one declaration, `KindRoutes`: the addresses of the list, of an item and of the
order, the four operation names and the four handlers. It maps them and gives them their declared answers `400`, `404`
and `409`, so no class of a kind declares an answer itself. The handlers keep their types, which the published contract
is made from.

| Route | Operation | Answers |
|-------|-----------|---------|
| `GET /api/library` | `getLibrary` | `200` with the id of the library, the profile and every kind of item: the contacts, the jobs with their roles and bullets, the summaries, the education entries, the skill groups with their skills, the spoken languages, the projects, the certifications and the custom sections with their items, each list in its order; a user who saved nothing gets empty lists and no profile; `401` `NotSignedIn` |
| `PUT /api/library/profile` | `saveProfile` | `200` with the stored profile and its version; `400` `ValidationFailed` with field errors on `fullName` and `location`; `401` `NotSignedIn`; `404` `NotFound` for a library that is not the one of the session; `409` `ItemChanged` for a version that is not the stored one; `429` `RateLimited` |
| `POST /api/library/contacts` | `addContact` | `200` with the stored contact, which stands last; `400` `ValidationFailed` with field errors on `value` and `label`; `401` `NotSignedIn`; `404` `NotFound` for a library that is not the one of the session; `409` `ListFull` or `LibraryFull`; `429` `RateLimited` |
| `PUT /api/library/contacts/{contactId}` | `editContact` | `200` with the stored contact; `400` `ValidationFailed` with the same field errors; `401` `NotSignedIn`; `404` `NotFound`; `409` `ItemChanged`; `429` `RateLimited` |
| `DELETE /api/library/contacts/{contactId}?version=` | `deleteContact` | `204`; `400` without a code when `version` is missing or is no number; `401` `NotSignedIn`; `404` `NotFound`; `409` `ItemChanged`; `429` `RateLimited` |
| `PUT /api/library/contacts/order` | `orderContacts` | `204`; `400` `ValidationFailed` with a field error on `ids`; `401` `NotSignedIn`; `404` `NotFound` for an id that is not in the list; `409` `OrderChanged` for a list that leaves out an item; `429` `RateLimited` |
| `POST /api/library/jobs` | `addJob` | `200` with the stored job and its first role, which are made in one save; `400` `ValidationFailed` with field errors on `company`, `description`, `role.title`, `role.start`, `role.end` and `role.location`; the rest as `addContact` |
| `PUT /api/library/jobs/{jobId}` | `editJob` | `200` with the stored job, its roles and their bullets, which an edit leaves as they are; `400` `ValidationFailed` with field errors on `company` and `description`; the rest as `editContact` |
| `DELETE /api/library/jobs/{jobId}?version=` | `deleteJob` | `204`; the roles of the job and their bullets go with it; the rest as `deleteContact` |
| `PUT /api/library/jobs/order` | `orderJobs` | as `orderContacts` |
| `POST /api/library/jobs/{jobId}/roles` | `addRole` | `200` with the stored role, which stands last and has no bullet; `400` `ValidationFailed` with field errors on `title`, `start`, `end` and `location`; `401` `NotSignedIn`; `404` `NotFound` for a job that is not in the library; `409` `ListFull` or `LibraryFull`; `429` `RateLimited` |
| `PUT /api/library/roles/{roleId}` | `editRole` | `200` with the stored role and its bullets, which an edit leaves as they are; `400` `ValidationFailed` with the field errors of `addRole`; the rest as `editContact` |
| `DELETE /api/library/roles/{roleId}?version=` | `deleteRole` | `204`; the bullets of the role go with it; `409` `LastRole` for the only role of its job, which stays; the rest as `deleteContact` |
| `PUT /api/library/jobs/{jobId}/roles/order` | `orderRoles` | as `orderContacts`, and `404` `NotFound` for a job that is not in the library |
| `POST /api/library/roles/{roleId}/bullets` | `addBullet` | `200` with the stored bullet, which stands last; `400` `ValidationFailed` with a field error on `runs` or `runs.link`; `404` `NotFound` for a role that is not in the library; the rest as `addRole` |
| `PUT /api/library/bullets/{bulletId}` | `editBullet` | `200` with the stored bullet; `400` `ValidationFailed` with the field errors of `addBullet`; the rest as `editContact` |
| `DELETE /api/library/bullets/{bulletId}?version=` | `deleteBullet` | as `deleteContact` |
| `PUT /api/library/roles/{roleId}/bullets/order` | `orderBullets` | as `orderContacts`, and `404` `NotFound` for a role that is not in the library |
| `POST /api/library/summaries` | `addSummary` | `200` with the stored summary, which stands last; `400` `ValidationFailed` with field errors on `runs`, `runs.link` and `label`; the rest as `addContact` |
| `PUT /api/library/summaries/{summaryId}` | `editSummary` | `200` with the stored summary; `400` `ValidationFailed` with the field errors of `addSummary`; the rest as `editContact` |
| `DELETE /api/library/summaries/{summaryId}?version=` | `deleteSummary` | as `deleteContact` |
| `PUT /api/library/summaries/order` | `orderSummaries` | as `orderContacts` |
| `POST /api/library/education` | `addEducation` | `200` with the stored education entry, which stands last; `400` `ValidationFailed` with field errors on `qualification`, `institution`, `location`, `start`, `end`, `runs` and `runs.link`; the rest as `addContact` |
| `PUT /api/library/education/{educationId}` | `editEducation` | `200` with the stored education entry; `400` `ValidationFailed` with the field errors of `addEducation`; the rest as `editContact` |
| `DELETE /api/library/education/{educationId}?version=` | `deleteEducation` | as `deleteContact` |
| `PUT /api/library/education/order` | `orderEducation` | as `orderContacts` |
| `POST /api/library/spoken-languages` | `addSpokenLanguage` | `200` with the stored spoken language, which stands last; `400` `ValidationFailed` with field errors on `name` and `level`; the rest as `addContact` |
| `PUT /api/library/spoken-languages/{spokenLanguageId}` | `editSpokenLanguage` | `200` with the stored spoken language; `400` `ValidationFailed` with the field errors of `addSpokenLanguage`; the rest as `editContact` |
| `DELETE /api/library/spoken-languages/{spokenLanguageId}?version=` | `deleteSpokenLanguage` | as `deleteContact` |
| `PUT /api/library/spoken-languages/order` | `orderSpokenLanguages` | as `orderContacts` |
| `POST /api/library/projects` | `addProject` | `200` with the stored project, which stands last; `400` `ValidationFailed` with field errors on `name`, `link`, `start`, `end`, `runs` and `runs.link`; the rest as `addContact` |
| `PUT /api/library/projects/{projectId}` | `editProject` | `200` with the stored project; `400` `ValidationFailed` with the field errors of `addProject`; the rest as `editContact` |
| `DELETE /api/library/projects/{projectId}?version=` | `deleteProject` | as `deleteContact` |
| `PUT /api/library/projects/order` | `orderProjects` | as `orderContacts` |
| `POST /api/library/certifications` | `addCertification` | `200` with the stored certification, which stands last; `400` `ValidationFailed` with field errors on `name`, `issuer`, `issued`, `expires` and `link`; the rest as `addContact` |
| `PUT /api/library/certifications/{certificationId}` | `editCertification` | `200` with the stored certification; `400` `ValidationFailed` with the field errors of `addCertification`; the rest as `editContact` |
| `DELETE /api/library/certifications/{certificationId}?version=` | `deleteCertification` | as `deleteContact` |
| `PUT /api/library/certifications/order` | `orderCertifications` | as `orderContacts` |
| `POST /api/library/skill-groups` | `addSkillGroup` | `200` with the stored skill group, which stands last and has no skill; `400` `ValidationFailed` with a field error on `name`; the rest as `addContact` |
| `PUT /api/library/skill-groups/{skillGroupId}` | `editSkillGroup` | `200` with the stored skill group and its skills, which an edit leaves as they are; `400` `ValidationFailed` with a field error on `name`; the rest as `editContact` |
| `DELETE /api/library/skill-groups/{skillGroupId}?version=` | `deleteSkillGroup` | `204`; the skills of the group go with it; the rest as `deleteContact` |
| `PUT /api/library/skill-groups/order` | `orderSkillGroups` | as `orderContacts` |
| `POST /api/library/skill-groups/{skillGroupId}/skills` | `addSkill` | `200` with the stored skill, which stands last; `400` `ValidationFailed` with a field error on `name`; `404` `NotFound` for a skill group that is not in the library; the rest as `addRole` |
| `PUT /api/library/skills/{skillId}` | `editSkill` | `200` with the stored skill; `400` `ValidationFailed` with a field error on `name`; the rest as `editContact` |
| `DELETE /api/library/skills/{skillId}?version=` | `deleteSkill` | as `deleteContact`; the last skill of a group too, and the empty group stays |
| `PUT /api/library/skill-groups/{skillGroupId}/skills/order` | `orderSkills` | as `orderContacts`, and `404` `NotFound` for a skill group that is not in the library |
| `POST /api/library/custom-sections` | `addCustomSection` | `200` with the stored custom section, which stands last and has no item; `400` `ValidationFailed` with a field error on `title`; the rest as `addContact` |
| `PUT /api/library/custom-sections/{customSectionId}` | `editCustomSection` | `200` with the stored custom section and its items, which an edit leaves as they are; `400` `ValidationFailed` with a field error on `title`; the rest as `editContact` |
| `DELETE /api/library/custom-sections/{customSectionId}?version=` | `deleteCustomSection` | `204`; the items of the section go with it; the rest as `deleteContact` |
| `PUT /api/library/custom-sections/order` | `orderCustomSections` | as `orderContacts` |
| `POST /api/library/custom-sections/{customSectionId}/items` | `addCustomItem` | `200` with the stored item, which stands last; `400` `ValidationFailed` with field errors on `title`, `subtitle`, `start`, `end`, `runs` and `runs.link`; `404` `NotFound` for a custom section that is not in the library; the rest as `addRole` |
| `PUT /api/library/custom-items/{customItemId}` | `editCustomItem` | `200` with the stored item; `400` `ValidationFailed` with the field errors of `addCustomItem`; the rest as `editContact` |
| `DELETE /api/library/custom-items/{customItemId}?version=` | `deleteCustomItem` | as `deleteContact`; the last item of a section too, and the empty section stays |
| `PUT /api/library/custom-sections/{customSectionId}/items/order` | `orderCustomItems` | as `orderContacts`, and `404` `NotFound` for a custom section that is not in the library |

**An item in a request.** An edit sends every own value of the item and the `version` the user saw. Values that the
item already has answer `200` with the same version, and nothing is stored. A deletion carries the version in the query
of its address. An order carries none: it names every item of the list once, and the order the list already has is a
success that stores nothing. An id in the address that is no id is an unknown path, so it answers `404` without a code.

**The moment an item was made.** Every item in an answer has `createdAt`, the time of its add in UTC by the clock of
the service. An edit answers the same moment beside the next version, and no request sends one. A reader of the library
tells by it whether an item is newer than something else. The profile is no item and has none. `CreationMomentTests`
in `IntegrationTests/Library/` prove it for every list a user can add to.

**An item under another one** (a role, a bullet, a skill, an item of a custom section) is added and ordered under its
parent and is edited and deleted under its own id, so an edit cannot move it. A parent that is not in the library,
whatever else its id names, answers `404` `NotFound`. A deletion of the parent deletes everything under it. Only a job
keeps one item at least, its last role: a role without bullets, a skill group without skills and a custom section
without items are stored and answered with an empty list.

**Two equal items** stay two. A library can hold two skills with one name in one group, two groups with one name, and
two items with one title in one custom section, each with its own id and place.

**A value that may be missing** is left out of the answer. An edit that leaves it out removes it, and so does one that
sends blanks only.

**A date** is `YYYY-MM` or `YYYY`, from 1900 to 2100, and is answered as it was sent. Only the start of a role is
required. A missing date means what its kind says:

| Kind | Dates | A missing end |
|------|-------|---------------|
| Role | `start`, `end` | The person still holds the role |
| Education entry | `start`, `end` | The person still studies there, when there is a start |
| Project | `start`, `end` | The project still goes on, when there is a start |
| Certification | `issued`, `expires` | No end is known |
| Item of a custom section | `start`, `end` | It still goes on, when there is a start |

An end alone is allowed where the start may be missing. An end before the start has the field error `Invalid` on the
end, `end` or `expires`. A date that is none has it on its own field.

**The level of a spoken language** is one of `A1` to `C2` or `Native`. A missing level has the field error `Invalid` on
`level`. A word that is no level, `Unknown` included, cannot be read.

**A formatted text** is the member `runs` of a bullet, a summary, an education entry, a project and an item of a custom
section: a list of runs. A bullet and a summary must have one, so an empty list has the field error `Required` on
`runs`. For the other three an empty list is no text, and the answer has no `runs`. The answer holds the stored form,
which can differ from what was sent: neighbours with the same marks are one run, an empty run is gone, and every stretch
of white space, a line break too, is one blank. The signs themselves come back as they were typed, because no part of
the text is read as markup. The limits count the stored form: a field error `TooLong` on `runs` names the limit that was
passed, 2000 characters, 80 runs or 4000 characters together with the addresses. The greatest item of every kind fits
into the [limit of a body](#request-protection). A run that is `null` has the field error `Invalid` on `runs`, and a run
without `text` or `bold` cannot be read.

**A link in a formatted text** is an address that starts with `https://`, `http://` or `mailto:`, and a mail address
names one person. Everything else has the field error `Invalid` on `runs.link`.

**A link of an item** is the address of a web page: it starts with `https://` or `http://`. A contact has it in `value`,
and a project and a certification have it in `link`. Everything else, such as `javascript:`, `data:` and `mailto:`, is
refused with the field error `Invalid` on that field.

**Whose library it is** comes from the session alone. `GET /api/library` takes no id. The `libraryId` in the body of a
save is only compared with the library of the session. So a form that was opened for one account saves nothing after
another user signed in on the same browser.

**The routes that change something** stand in a group of their own inside the first one. That group has the limit
[`ContentChangeLimit`](#request-protection) and declares its `429`. No endpoint class names the limit, so a new route is
added to that group and has it. The read stands outside and has no limit.

**The order of the checks.** The first one that refuses gives the answer, and nothing is stored:

1. The [request header](#request-protection): `400` `RequestHeaderMissing`. A `GET` needs none.
2. The session: `401` `NotSignedIn`.
3. A body that can be read as the JSON of the route: `400` without a code, or `415` for another media type. A body
   without `libraryId`, a job without a `role`, a contact with a `type` and a language with a `level` the contract does
   not name, a run without `text` or `bold`, a number in place of a text and half of a surrogate pair end here.
4. The limit: `429` `RateLimited`.
5. The rules of the values: `400` `ValidationFailed` with every broken rule. A name that is missing ends here, as a
   blank one does, and so does an order that names an id twice, none, or more than 200.
6. The library of the body: `404` `NotFound`.
7. The account still exists: `401` `NotSignedIn`, and the answer ends the session.
8. The items the request names, in the address and in an order: `404` `NotFound`.
9. The version: `409` `ItemChanged`; the list of an order: `409` `OrderChanged`; the room for a new item: `409`
   `ListFull` or `LibraryFull`; the last role of a job: `409` `LastRole`.

An empty body, the JSON value `null` and a deletion without a version pass the third step and are refused after the
limit, with `400` without a code.
The rules come before the library and the items, so wrong values get one answer, whoever owns what the request names.

**One mapping of the refusals.** `LibraryAnswers` turns the outcome of every library use case into its answer, so all
routes refuse alike. Something that does not exist, that is deleted or that belongs to another account has the one
outcome `NotFound` and so one answer, which differs in its `traceId` only. Only an account that is gone ends the
session. An outcome that the mapping does not know throws, which answers `500` and ends no session.

**No cache keeps an answer.** A filter of the group, `NoStoreAnswers`, sets `Cache-Control: no-store` before the limit
and the endpoint run, so every answer from the fourth step on carries it. An answer of an earlier step, and the `500`
of an unhandled exception, are not written by the group; they hold no data of a user.

A session whose principal names no account passes the limit without a count, and the endpoint answers `401`
`NotSignedIn` and ends it.

**No log holds what a user wrote.** The line of a request holds its address with the ids of the items, and never its
body.

`LibraryReadTests`, `ProfileTests`, `ContactTests`, `JobTests`, `RoleTests`, `BulletTests`, `SummaryTests`,
`EducationTests`, `SpokenLanguageTests`, `ProjectTests`, `CertificationTests`, `SkillTests`, `CustomSectionTests`,
`LibraryOrderTests` and `LibrarySecretLogTests` in `IntegrationTests/Library/`, and `ContentChangeLimitTests` and
`WrongUserTests` in `IntegrationTests/Protection/`, prove this part.

## Resume routes

`ResumesEndpoints.MapResumes` maps the routes under `/api/resumes` in one group, in the form of the
[library routes](#library-routes): the group gives each route the tag `resumes`, the need of a session, the header
`Cache-Control: no-store`, and the declared answers `401` and `500`. The routes that change something stand in a group
inside it, which has the limit [`ContentChangeLimit`](#request-protection) and declares `400`, `404`, `409` and `429`.
Each route reaches its use case through `IResumeService`, and `LibraryAnswers` turns the outcome into the answer, so a
resume is refused as an item of the library is.

| Route | Operation | Answers |
|-------|-----------|---------|
| `GET /api/resumes` | `listResumes` | `200` with the id of the library and the resumes, each with its name, version and moment, the newest first; `401` `NotSignedIn` |
| `POST /api/resumes` | `createResume` | `200` with the whole new resume, which has the version 1, the revision 1 and no row; `400` `ValidationFailed` with a field error on `name`; `401` `NotSignedIn`; `404` `NotFound` for a library that is not the one of the session; `409` `ListFull`; `429` `RateLimited` |
| `GET /api/resumes/{resumeId}` | `getResume` | `200` with the whole resume; `401` `NotSignedIn`; `404` `NotFound` |
| `PUT /api/resumes/{resumeId}` | `renameResume` | `200` with the whole resume; `400` `ValidationFailed` with a field error on `name`; `401` `NotSignedIn`; `404` `NotFound`; `409` `ItemChanged` for a version that is not the stored one; `429` `RateLimited` |
| `DELETE /api/resumes/{resumeId}?version=` | `deleteResume` | `204`; `400` without a code when `version` is missing or is no number; the rest as `renameResume` |
| `PUT /api/resumes/{resumeId}/items/shown` | `showResumeItems` | `200` with the whole resume; `400` `ValidationFailed` with a field error on `itemIds`; `401` `NotSignedIn`; `404` `NotFound` for a resume or an item that is not there; `429` `RateLimited` |
| `PUT /api/resumes/{resumeId}/items/order` | `orderResumeItems` | as `showResumeItems`, and `409` `OrderChanged` for a list that leaves out an item |
| `PUT /api/resumes/{resumeId}/sections/order` | `orderResumeSections` | as `orderResumeItems`, with the field error on `sections` |

**A resume holds what was said about it, and no content.** An answer names items of the library by their ids. A row of
`items` says whether the item is in (`isShown`), which place it has (`position`), or both, and leaves out what it does
not say. An item without a row was never spoken of in this resume. A row of `sections` has the place of one fixed
section; the place of a custom section is in its row of `items`, because a custom section is an item. Nothing is
worked out or sorted here: the reader of the answer puts the library and the rows together.

**Version and revision.** `version` belongs to the resume itself. A rename and a deletion send the one the user saw, and
only a rename raises it. Ticks and orders send none and raise none, so a rename that began before a tick is not refused.
`revision` grows with every stored change of the resume. A change that changes nothing stores nothing and raises
neither.

**An order of the sections** names every section once, a fixed one by its name in `section` and a custom one by its id
in `itemId`. The places go to the use case as they came. A place that is `null`, names nothing or names two sections is
refused with the field error `Invalid` on `sections`; it is never left out of the order.

**One count for the library and the resumes.** The limit counts the changes of an account, whatever they change. Ticks
in a resume and edits in the library use up one number together.

**What is not there** has one answer. A resume of another account, a deleted one and one that never existed answer the
same `404` `NotFound`, which differs in its `traceId` only, and so does an item of another account in a list or in a
place.

`ResumeTests` in `IntegrationTests/Resumes/`, `ChangeLogRouteTests` in `IntegrationTests/Library/`, and
`ContentChangeLimitTests` and `WrongUserTests` in `IntegrationTests/Protection/` prove this part.

## Request protection

`Protection/` holds what stands between a request and an endpoint. The
[request protection](../../../docs/code-architecture.md#request-protection) section of the code architecture
states the rules in full and names what enforces each.

- `RequestHeaderMiddleware` refuses a request under `/api` whose method is not `GET`, `HEAD` or `OPTIONS`
  unless it carries the header `ApiHeaders.Request` with the value `ApiHeaders.RequestValue`. The answer is
  `400` with the code `RequestHeaderMissing`. The check reads the path and the method only, and compares the
  path without regard to letter case, as routing does.
- `RateLimitOptions` holds the numbers of the limits from the section `RateLimits`, and the lockout time from the
  setting `Account:LockoutDuration`. The section has eight entries, seven for the limits per client address and
  one for the limit per account, each a `RateLimitEntryOptions` with `PermitLimit` and `Window`.
  `RateLimitOptionsValidator` checks them when the host starts.
- `ClientAddressLimitPolicy` is the base of a limit per client address, a fixed window with no queue. It counts
  an IPv4 client by its whole address, also in the IPv6-mapped form, and an IPv6 client by the first 64 bits of
  its address, the network one subscriber holds.
  `SignUpLimitPolicy`, `ResendVerificationLimitPolicy`, `ForgotPasswordLimitPolicy`, `VerifyEmailLimitPolicy`
  and `ResetPasswordLimitPolicy` derive from it as it is, and `SignInLimitPolicy` counts in a sliding window of
  `SignInLimitPolicy.Segments` segments. `VerifyEmailLimitPolicy` takes the numbers of
  `RateLimits:ResendVerification` and `ResetPasswordLimitPolicy` those of `RateLimits:ForgotPassword`: the route
  that uses a link has the numbers of the route that sends it, and a count of its own. A route takes a limit
  with `RequireRateLimiting(policyName: SignInLimitPolicy.Name)`. Two routes that take the same policy count
  together: `setPassword` takes `ResetPasswordLimitPolicy` too, so one client address has one count for the two
  routes that set a password.
- `GoogleStartLimitPolicy`, `GoogleCallbackLimitPolicy` and `GoogleSignUpLimitPolicy` are the three limits of
  the Google sign-in, each a fixed window per client address: the route that starts a sign-in with the numbers
  of `RateLimits:GoogleStart`, the callback the identity provider sends the browser back to with those of
  `RateLimits:GoogleCallback`, and the sign-up with Google with those of `RateLimits:GoogleSignUp`. Each call of
  the first two can reach the identity provider, so one client address gets a bound. The three policies are
  registered with their settings and checked when the host starts. The start route takes
  `GoogleStartLimitPolicy`, the callback takes `GoogleCallbackLimitPolicy` and the sign-up with Google takes
  `GoogleSignUpLimitPolicy`.
- `GoogleCallbackLimitPolicy` answers a request over its limit in its own way, by overriding
  `ClientAddressLimitPolicy.Reject`. The caller of the callback is a browser that shows whatever the answer
  is, so the answer is not `429`: the browser is sent to the sign-in page with the result `failed`, and the
  flow cookie is deleted (`GoogleCookies.DeleteFlow`). The policy reads nothing of the request. Every other
  policy keeps the answer of `RateLimitRejection`.
- `ContentChangeLimit` is the limit of content changes, an endpoint filter that counts the changes of one account to
  everything the user wrote or chose, with the numbers of `RateLimits:ContentChange`. The group of the
  [library routes](#library-routes) that change something takes it with `AddEndpointFilter<ContentChangeLimit>()`, and
  so do the group of the [resume routes](#resume-routes) that change something and the group of every later route of
  this kind, so all of them share one count. It reads the account through
  `SessionAuthentication.TryGetAccountId`. A request whose principal names no account passes without a count, and the
  endpoint ends its session. The framework makes the filter anew for each request, so the filter keeps no state: the
  count is `ContentChangeCount`, one instance for the host, a fixed window for each account with no queue. The count
  lives in the memory of the host, as that of every other limit does.
- `RateLimitRejection` writes the answer of a request over a limit: `429` as a problem body, which gets the code
  `RateLimited` by its status, with a `Retry-After` header in whole seconds. The header holds the time the
  limiter names; the limiter of a sliding window names none, so the header then holds the window of the limit.
  Each policy passes its window, so the answer does not depend on the kind of limiter. `ContentChangeLimit` writes
  its answer through it too, so a change over the limit is answered as a request over any other limit.
- `RequestBodyLimitMiddleware` refuses a request whose body has more than
  `RequestBodyLimitMiddleware.MaxBodyBytes` bytes, 24576, with `413`, which the status-code pages turn into a
  problem body without a code. A request that says a greater length is refused before anything of its body is
  read; the body of a request that says no length is read up to one byte over the limit. No request of the
  product needs more; a route that does gets a bound of its own when it is added.

Ten of the [account routes](#account-routes) take a limit policy: the sign-up route, the sign-in route, the
route that sends the verification e-mail again, the route that sends the e-mail with a reset link, the two
routes that use a link, `verifyEmail` and `resetPassword`, the route that starts a sign-in with Google or a
connect, the callback of both, the sign-up with Google and the route that adds a password, `setPassword`. A
token cannot be guessed, so the limit of the two routes that use a link does not stand against guessing: it
bounds the work one client address can ask for, since each use of a link reads the account and checks the
token, and a reset also hashes a password. The limits of the start and of the callback bound the calls one
client address can make the service send to the identity provider.

## Request logging

Each request writes one log line with the method, the path, the status code and the duration, and no headers or
bodies. The status code is the one the client gets: `500` for an unhandled exception in an endpoint and `404` for
an unknown path, `400` for a request the request header check refuses, `429` for a request over a limit and
`413` for a request whose body is too large. The
health endpoint writes no request line, and neither does a request that fails inside routing.

## Health endpoint

`GET /health` (`ApiRoutes.Health`) reports the registered health checks. `HealthResponseWriter` maps the report
into `HealthResponseDto`, so only the statuses and the durations reach a client: no description, exception, data
or tag. The answer is never cached. The project that owns a dependency registers its check. Today there are
three: `database` of DAL, which is critical, and `mail` of the mail catcher and `google` of the client of the
identity provider, which are not.

```json
{"status":"Healthy","totalDurationMs":1.2,"checks":{"database":{"status":"Healthy","durationMs":1.1},"mail":{"status":"Healthy","durationMs":0.2},"google":{"status":"Healthy","durationMs":0.1}}}
```

`HealthResponseWriter` is also the one place that decides the overall status and the status code. It reads the
status and the tags of each check; the options of the endpoint in `ApiRegistration` set no status code.

| A check that is | Overall status | HTTP status |
|-----------------|----------------|-------------|
| `Unhealthy` and tagged `critical` | `Unhealthy` | `503` |
| `Unhealthy` and tagged `non-critical` | `Degraded` | `200` |
| `Unhealthy` with neither tag, or with both | `Unhealthy` | `503` |
| `Degraded`, with any tag | `Degraded` | `200` |

With no such check the overall status is `Healthy` and the answer is `200`. The worst row wins. The entry of a
check always shows the check's own status.

## Service status endpoint

`GET /api/service-status` (`ApiRoutes.ServiceStatus`) tells whether the service can read its database.
`ServiceStatusEndpoint` asks `IServiceStatusService` of `Application.Abstractions` and maps the answer into
`ServiceStatusResponseDto`. The answer is `200` with one readiness code, `Ready` or `NotReady`, so no engine name,
file path, version or migration name reaches a client. `NotReady` means that the database does not open, lacks a
migration or was changed by a later build. It closes no other route.

```json
{"status":"Ready"}
```

In the published contract the route is the operation `getServiceStatus` under the tag `service-status`. It
answers `ServiceStatusResponseDto` for `200` and `ProblemDetails` for `500`.

## Published contract

`GET /openapi/v1.json` answers the OpenAPI 3.1 document of the product routes, in the Development environment
only; in any other environment the address is an unknown path and answers `404`. `OpenApiContract` in `OpenApi/`
shapes the document with transformers:

- the title is `Resume Constructor API`, and the list of servers is removed;
- an enum is the string names its members pin, without the zero member;
- `ProblemDetails` gets the member `traceId`, a string or null, the member `code`, a `ProblemCode`, and the
  member `errors`, a list of `FieldErrorResponseDto`; the two types are registered as components;
- a nullable member of a type named `*ResponseDto` is taken out of the required members of its schema, and a
  request DTO keeps its required list;
- the description of every schema is cleared.

The package also brings a source generator that copies XML comments into the document. The shared build file
[`Directory.Build.targets`](../../Directory.Build.targets) removes it from every project, so the comments of the
handlers and the DTOs stay out of the document and out of the assemblies. A route gets no summary and no
description in code.

Two kinds of mapped routes are left out of the document with `ExcludeFromDescription`:
[the callback](#the-callback) of a sign-in with Google, which the app never calls and whose answer is a
redirect, and the routes of the Google stand-in, which are no part of the product. `UnpublishedRouteTests`
prove it.

The tests in `IntegrationTests/OpenApi/` read the served document and prove each point, and one of them fails
when an assembly holds the code of that generator.

### The copy in the web app

The web app holds a committed copy of the document,
[`contract/api.json`](../../../../frontend/user-app/contract/api.json), and generates its client and its mocks
from `contract/`. Nobody types the copy by hand. One command writes it:

```sh
pnpm run contract:write
```

Run it in `src/frontend/user-app` while the backend runs in the Development environment. It reads
`/openapi/v1.json` from `http://localhost:5080`, the address of the launch profile, and writes the document
formatted by Prettier. A backend at another address is given as the command's one argument, for example
`pnpm run contract:write http://127.0.0.1:5090`. The command writes nothing when the address does not answer
`200` with an OpenAPI 3.1 document, and no build step writes the file.

A change of the HTTP contract is followed by that command and then by `pnpm run generate` in the web app, and
the new copy is committed with the change. Until it is, the test
`OpenApiDocument_CommittedCopy_EqualsTheServedDocument` fails: it compares the copy with the served document
as JSON values, so the layout of the copy does not matter, and its message names the command. A second test
checks the copy itself: only paths under `/api/`, no server address and no text of the health route.
