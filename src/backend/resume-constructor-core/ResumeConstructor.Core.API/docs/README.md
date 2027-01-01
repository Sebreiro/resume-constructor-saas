# ResumeConstructor.Core.API

## Responsibility

The HTTP layer: middleware, endpoints, the JSON contract and the published contract. `ApiRegistration.AddApi`
registers health checks, ProblemDetails, the shared JSON settings, request logging, the generator of the OpenAPI
document, the limits per client address, the [session](#session) and the
[cookies of a sign-in with Google](#cookies-of-a-sign-in-with-google), and `ApiRegistration.UseApi` adds the
middleware in the [pipeline order](#pipeline-order) and maps the endpoints. Endpoints answer with
the DTOs of `API.Abstractions`, and a product endpoint reaches its use case through a port of
`Application.Abstractions`. Today the endpoints are the health endpoint, the service status endpoint, the ten
[account routes](#account-routes) (sign-up, the verification of an address, the request for a new verification
e-mail, sign-in, sign-out, the session, the request for a reset e-mail, the reset of a password, the language
of the account and the start of a sign-in with Google) and, in the Development environment only, the OpenAPI
document.

## Folders

| Folder | What it holds |
|--------|---------------|
| `Account/` | The account routes under `/api/account/`: `AccountEndpoints` maps them, each of the ten routes is one class (`SignUpEndpoint`, `VerifyEmailEndpoint`, `ResendVerificationEndpoint`, `SignInEndpoint`, `SignOutEndpoint`, `SessionEndpoint`, `ForgotPasswordEndpoint`, `ResetPasswordEndpoint`, `LanguageEndpoint`, `GoogleStartEndpoint`), `FieldErrorMapping` maps the field errors of a use case to the contract, and the cookies of a sign-in with Google have their helper (`GoogleCookies`), the payload of the flow cookie (`GoogleFlowState`) and their settings with their check (`GoogleFlowOptions`, `GoogleFlowOptionsValidator`) |
| `Health/` | The writer of the health answer |
| `Json/` | The shared JSON settings and the enum converter |
| `OpenApi/` | The shape of the published OpenAPI document |
| `Problems/` | `ProblemResults`, the one way an endpoint writes an error answer: with a code, with field errors, or the one answer `503` without a code |
| `Protection/` | The request header check, the limit policies per client address with their settings, the answer of a request over a limit, and the greatest size of a request body |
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
- No answer is a redirect: a request that needs a session and has none answers `401`.
- The [published contract](../../../docs/code-architecture.md#published-contract) section of the code
  architecture states these rules in full and names what enforces each.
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
11. The endpoints.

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
  and which `SessionStampTests` in `IntegrationTests/Session/` prove.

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
sends the browser back to. The service stores nothing between them. What it has to keep rests in a cookie of
that browser, and `GoogleCookies` in `Account/` is the one class that writes, reads and deletes such a cookie.
`AddApi` registers one instance of it for the host.

- **The flow cookie** holds `GoogleFlowState`: the state value, the nonce and the PKCE verifier of the sign-in,
  its purpose (`GooglePurpose`), the id of the account for a purpose that has one and nothing for a sign-in, the
  return path the app gave, and the time the sign-in was started.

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
- **The return path** is kept as the app gave it when it has at most 512 characters
  (`GoogleStartEndpoint.MaxReturnToLength`), and is not kept when it is longer. The service never reads it and
  never sends the browser to it: it gives it back to the app, which decides by its own list of paths.
- **The settings**, `GoogleFlowOptions`, are bound from two sections: `Google:FlowLifetime` and
  `Google:SignUpLifetime` from the section `Google`, and `App:PublicAddress` from the section `App`.
  `GoogleFlowOptionsValidator` refuses a host whose `Google:FlowLifetime` or `Google:SignUpLifetime` is not
  greater than zero, and names the setting. `Google:SignUpLifetime` is the lifetime of the cookie of a sign-up
  with Google that waits for the acceptance of the documents; the change that adds that sign-up adds the cookie
  to `GoogleCookies`.
- **No value of a cookie reaches a log**: neither `GoogleCookies` nor the start route writes a log line, and
  request logging writes no header and no body.

`GoogleStartEndpoint` sets the flow cookie: `POST /api/account/google/start` (`ApiRoutes.AccountGoogleStart`,
the operation `googleStart`) asks `IGoogleSignInService` of `Application.Abstractions` for the address of the
identity provider, sets the cookie and answers `200` with that address, which the app moves the browser to. The
answer carries `Cache-Control: no-store`. A caller who is signed in may start a sign-in too. Every other outcome
is a problem body and sets no cookie:

| Outcome | Status | Code |
|---------|--------|------|
| A body whose `purpose` is missing or is no value of the contract | `400` | none: the body [cannot be bound](#errors) |
| A request without the request header | `400` | `RequestHeaderMissing` |
| A client address over the limit of starts | `429` | `RateLimited`, with a `Retry-After` header |
| The identity provider cannot be reached | `503` | none: `ProblemResults.Unavailable` |

The redirect address the route gives the identity provider is `App:PublicAddress`, without a slash at its end,
followed by `ApiRoutes.AccountGoogleCallback` (`GoogleStartEndpoint.RedirectAddressOf`). It is never built from
the `Host` header or the scheme of a request, so a request with a forged header cannot make the provider send a
code to another site. `GoogleStartTests` in `IntegrationTests/Google/` prove this part.

## Account routes

`AccountEndpoints.MapAccount` maps ten routes under `/api/account/`, all with the tag `account`. Each is one
class of `Account/` with its operation name, and each reaches its use case through a port of
`Application.Abstractions`. An answer that is not `200` or `204` is a problem body with the code of the table;
the one answer without a code is the `503` of `googleStart`.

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
| `POST /api/account/google/start` | `googleStart` | `200` with the address of the identity provider and the [flow cookie](#cookies-of-a-sign-in-with-google); `400` without a code for a body whose `purpose` cannot be read; `429` `RateLimited`; `503` without a code when the identity provider cannot be reached |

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

Every route but `getSession` is also under the [request header check](#request-protection), so it can answer
`400` with the code `RequestHeaderMissing`, and every route declares `500` as a problem body. The published
document does not name the `429` of `verifyEmail` and `resetPassword` yet: the rate limiter gives that answer
before the route, and the two routes get it into the document with the next change of the contract. A request
whose body is over the [greatest size](#request-protection) answers `413` on every route. `ResetPasswordTests`
in `IntegrationTests/Account/` prove the row of `resetPassword`, and the test class of each other route, in the
same folder, proves its row.

## Request protection

`Protection/` holds what stands between a request and an endpoint. The
[request protection](../../../docs/code-architecture.md#request-protection) section of the code architecture
states the rules in full and names what enforces each.

- `RequestHeaderMiddleware` refuses a request under `/api` whose method is not `GET`, `HEAD` or `OPTIONS`
  unless it carries the header `ApiHeaders.Request` with the value `ApiHeaders.RequestValue`. The answer is
  `400` with the code `RequestHeaderMissing`. The check reads the path and the method only, and compares the
  path without regard to letter case, as routing does.
- `RateLimitOptions` holds the numbers of the seven limits from the section `RateLimits`, each a
  `RateLimitEntryOptions` with `PermitLimit` and `Window`, and the lockout time from the setting
  `Account:LockoutDuration`. `RateLimitOptionsValidator` checks them when the host starts.
- `ClientAddressLimitPolicy` is the base of a limit per client address, a fixed window with no queue. It counts
  an IPv4 client by its whole address, also in the IPv6-mapped form, and an IPv6 client by the first 64 bits of
  its address, the network one subscriber holds.
  `SignUpLimitPolicy`, `ResendVerificationLimitPolicy`, `ForgotPasswordLimitPolicy`, `VerifyEmailLimitPolicy`
  and `ResetPasswordLimitPolicy` derive from it as it is, and `SignInLimitPolicy` counts in a sliding window of
  `SignInLimitPolicy.Segments` segments. `VerifyEmailLimitPolicy` takes the numbers of
  `RateLimits:ResendVerification` and `ResetPasswordLimitPolicy` those of `RateLimits:ForgotPassword`: the route
  that uses a link has the numbers of the route that sends it, and a count of its own. A route takes a limit
  with `RequireRateLimiting(policyName: SignInLimitPolicy.Name)`.
- `GoogleStartLimitPolicy`, `GoogleCallbackLimitPolicy` and `GoogleSignUpLimitPolicy` are the three limits of
  the Google sign-in, each a fixed window per client address: the route that starts a sign-in with the numbers
  of `RateLimits:GoogleStart`, the callback the identity provider sends the browser back to with those of
  `RateLimits:GoogleCallback`, and the sign-up with Google with those of `RateLimits:GoogleSignUp`. Each call of
  the first two can reach the identity provider, so one client address gets a bound. The three policies are
  registered with their settings and checked when the host starts. The start route takes
  `GoogleStartLimitPolicy`. No route takes the other two yet: the callback and the sign-up with Google take
  them in the changes that add those routes.
- `RateLimitRejection` writes the answer of a request over a limit: `429` as a problem body, which gets the code
  `RateLimited` by its status, with a `Retry-After` header in whole seconds. The header holds the time the
  limiter names; the limiter of a sliding window names none, so the header then holds the window of the limit.
  Each policy passes its window, so the answer does not depend on the kind of limiter.
- `RequestBodyLimitMiddleware` refuses a request whose body has more than
  `RequestBodyLimitMiddleware.MaxBodyBytes` bytes, 16384, with `413`, which the status-code pages turn into a
  problem body without a code. A request that says a greater length is refused before anything of its body is
  read; the body of a request that says no length is read up to one byte over the limit. No request of the
  product needs more; a route that does gets a bound of its own when it is added.

Seven of the [account routes](#account-routes) take a limit policy: the sign-up route, the sign-in route, the
route that sends the verification e-mail again, the route that sends the e-mail with a reset link, the two
routes that use a link, `verifyEmail` and `resetPassword`, and the route that starts a sign-in with Google. A
token cannot be guessed, so the limit of the two routes that use a link does not stand against guessing: it
bounds the work one client address can ask for, since each use of a link reads the account and checks the
token, and a reset also hashes a password. The limit of the start bounds the calls one client address can make
the service send to the identity provider.

## Request logging

Each request writes one log line with the method, the path, the status code and the duration, and no headers or
bodies. The status code is the one the client gets: `500` for an unhandled exception in an endpoint and `404` for
an unknown path, `400` for a request the request header check refuses, `429` for a request over a limit and
`413` for a request whose body is too large. The
health endpoint writes no request line, and neither does a request that fails inside routing.

## Health endpoint

`GET /health` (`ApiRoutes.Health`) reports the registered health checks. `HealthResponseWriter` maps the report
into `HealthResponseDto`, so only the statuses and the durations reach a client: no description, exception, data
or tag. The answer is never cached. The layer that owns a dependency registers its check; today the one check is
`database`, which DAL registers.

```json
{"status":"Healthy","totalDurationMs":1.2,"checks":{"database":{"status":"Healthy","durationMs":1.1}}}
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
file path, version or migration name reaches a client.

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
