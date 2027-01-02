# 0004 Error codes and request protection

Status: Accepted, 2026-12-30

## Context

[Record 0003](0003-one-address-and-the-api-contract.md) fixed what an error answer of the backend looks like: a
problem body (`ProblemDetails`) with a trace id, with no exception text and no sentence meant for a user. That was
enough while the one route of the product had nothing a user could do wrong.

Accounts change that. A sign-up form has to show which field failed and why. A sign-in screen has to tell a wrong
password from an address that is not verified yet, and both from too many tries. The interface has two languages,
so the web app holds every text, and the backend cannot send one. A trace id alone tells a screen that something
failed, and not what.

Both sides need one answer to "how does a screen learn what went wrong", because the shape is part of the
published contract, the generated client and every form of the web app.

Accounts also bring the first routes that change something for a signed-in user, so both sides need one answer to
"how is such a route protected from a request another site makes".

## Decision

### Error codes

An error answer stays a problem body with a trace id, and gets two members.

- `code` is why the request was refused: one value of the contract enum `ProblemCode`. A client decides what to
  show by this member, and never by the `title` or the `detail` of the answer.
- `errors` is a list of field errors, for a request whose values break rules. Each item has `field`, the name of
  the member of the request body as it is written in JSON; `code`, one value of the contract enum
  `FieldErrorCode`; and an optional `limit`, the least or the greatest length the rule allows, for a text that
  names it.

Neither member is always there: an answer has a `code` when the backend can say why, and `errors` only with the
code `ValidationFailed`.

| Problem code | What it means |
|--------------|---------------|
| `ValidationFailed` | A value of the request breaks a rule; `errors` names each field and its rule |
| `InvalidCredentials` | The e-mail address or the password of a sign-in is wrong; the answer does not say which |
| `NotSignedIn` | The call needs a session, and the caller has none or it has ended |
| `EmailNotVerified` | The password of a sign-in is right, and the address of the account is not verified yet |
| `DocumentsChanged` | The request names a version of the terms of service or of the privacy policy that is not the current one |
| `LinkInvalid` | The link of an e-mail is used up, too old or broken; the answer does not say which |
| `RateLimited` | The caller sent too many requests, or tried too often, and has to wait |
| `RequestHeaderMissing` | A request that changes something came without the request header that every call of the web app carries |
| `LastSignInMethod` | The password or the Google link cannot be removed, because it is the last way to sign in to the account |
| `PasswordAlreadySet` | A password cannot be added, because the account already has one |
| `GoogleAlreadyConnected` | A Google account cannot be connected, because the account already has a Google link |
| `GoogleSignUpExpired` | A Google sign-up cannot be finished, because the pending sign-up is missing or too old |

The last four codes were added with Google sign-in, as values are only added. The backend record
[0007 Google sign-in through an identity port](../../../src/backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md)
records that decision.

| Field error code | What it means |
|------------------|---------------|
| `Required` | The field is empty, or a box that has to be ticked is not ticked |
| `InvalidEmail` | The field is not an e-mail address |
| `TooShort` | The field is shorter than the least length, which `limit` holds |
| `TooLong` | The field is longer than the greatest length, which `limit` holds |
| `Invalid` | The field holds a value that is not allowed, for a reason no other code names |

The rules that go with the shape:

- The backend sends no sentence for a user. An answer that an endpoint writes has no `detail`. The web app holds
  the text of every code, in every language, in its translation files.
- An endpoint writes such an answer in one way, through the helper `ProblemResults` of the HTTP layer.
- An answer that the framework writes, and not an endpoint, gets a code by its status for two statuses only: `401`
  gets `NotSignedIn` and `429` gets `RateLimited`. An answer for `404`, `415` or `500` has no code.
- A JSON body that cannot be bound answers `400` as a problem body in every environment.
- A code that the web app does not know is shown as a failed request, with the trace id. The web app reads a
  problem body through the schema of its committed copy of the contract. When the body does not fit that schema,
  the web app reads it again without `code` and `errors`, so the trace id is kept and nothing of the unknown part
  is shown.
- Both enums follow the rule of every contract enum: `Unknown = 0` is never sent, every value pins its name, and
  values are only added.

Enforced by the backend tests `ProblemDocumentTests`, for the published document, and `ProblemCodeTests`, for the
answers, and by the tests of the web app's request module for the reading of a problem body. Detail: the backend's
code architecture, under [Published contract](../../../src/backend/docs/code-architecture.md#published-contract)
and [Errors](../../../src/backend/docs/code-architecture.md#errors).

This part amends one sentence of record 0003, "An error is a problem body (`ProblemDetails`) with a trace id",
and the sentences of that record that name what an answer holds. Everything else in record 0003 stands.

### Request protection

The session of a signed-in user is one cookie, and a browser sends a cookie by itself with every request to the
service, also with a request that a page of another site starts. A route that changes something therefore has to
tell a call of the web app from such a request. These rules do that together.

- **The request header.** Every request under `/api` whose method is not `GET`, `HEAD` or `OPTIONS` carries one
  fixed header with one fixed value, `X-RC-Request: 1`. The backend holds the name and the value as contract
  constants (`ApiHeaders`), and the web app adds the header to every call in its one transport. A request without
  the header, or with another value, answers `400` with the code `RequestHeaderMissing`, before any endpoint runs
  and also for a path that has no route. A plain HTML form cannot set a custom header. A script of another origin
  can send one only after the browser has asked the service for consent, and the service gives none to any other
  origin.
- **Reading requests change nothing.** A `GET`, a `HEAD` and an `OPTIONS` need no header, so no route with one of
  these methods changes anything.
  Amended by the backend's record
  [0007 Google sign-in through an identity port](../../../src/backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md):
  the callback of Google sign-in is the one exception. It is a `GET` that signs an account in, because the
  identity provider sends the browser to it, and it is protected by a state value that must equal the one in a
  cookie of that browser.
- **JSON only.** A route reads its body as JSON. A body that a plain HTML form can send answers `415`.
- **The cookie is `SameSite=Lax`.** The browser then leaves the cookie out of a request of another site, except
  when the user follows a link to the service. The cookie is built with the session, after this part was
  written; the rule is fixed here so that the session follows it.
- **No anti-forgery token.** The web app and the service share one address
  ([record 0003](0003-one-address-and-the-api-contract.md)), so the header, the JSON-only rule and the cookie
  setting are enough, and no token has to be fetched, stored and sent with every form.

Six routes cost something for each call or let a caller guess: sign-up, send-again and forgot-password send an
e-mail, sign-in checks a password, and the two routes that use a link from an e-mail check a token. Each of the
six has a limit of its own; a route that uses a link takes the numbers of the route that sends that link. Google
sign-in added four limited routes later, and the callback among them answers a request over its limit with a
redirect; the [request protection](../../../src/backend/docs/code-architecture.md#request-protection) rules of
the backend list every limit.

- A limit counts the requests of one client address, whether they succeed or not: a number of requests in a
  window, both from the settings of the service. The client address is the address of the connection; an IPv6
  client counts by its /64 network, because one client holds a whole network of such addresses. A service
  behind a reverse proxy sees the address of the proxy, so there every client shares one limit until the service
  reads the forwarded address; that is accepted for the local run and comes with the proxy.
  Amended with the library: a limit on what a signed-in account stores counts the requests of that account, from
  every client address together, and is taken after the session is known. The changes of the library have the one
  such limit. The [request protection](../../../src/backend/docs/code-architecture.md#request-protection) rules
  of the backend say what it counts.
- A request over a limit answers `429` with the code `RateLimited` and a `Retry-After` header in whole seconds,
  which is never longer than the window.
- Sign-up, send-again and forgot-password count in a fixed window. Sign-in counts in a sliding window of ten
  segments, so a spent try comes back nine tenths of the window after it at the earliest, never all tries at
  once.
- A locked account answers a sign-in exactly as a wrong password does: the same status, body and headers, after
  the same hashing work. Only an account that exists can be locked, so a different answer would tell any client
  that the address has an account. The user of a locked account is therefore not told to wait.
- The sign-in limit holds a client address longer than an account stays locked: when the sign-in window, less one
  segment, is not longer than the lockout time, the service does not start and names both settings.
- The request header is checked before a limit counts, so a request of another site, which cannot carry the
  header, uses up no try of the visitor's address.
- A request body over 24576 bytes answers `413` as problem details without a code. The bound was raised with the
  sections of the library, because the longest item their rules allow did not fit into the earlier one. The backend's
  record
  [0010 Library kinds, parents, levels and dates](../../../src/backend/docs/decisions/0010-library-kinds-parents-levels-and-dates.md)
  says which item that is.
- A limit cannot be switched off by a setting: a service whose number of requests or window is not greater than
  zero does not start and names the setting. A test gives its own service other numbers.

Enforced by the backend tests `RequestHeaderTests`, which read the mapped routes so that a new route is covered
without a change of the test, and `RateLimitTests`. Detail: the backend's code architecture, under
[Request protection](../../../src/backend/docs/code-architecture.md#request-protection).

## Consequences

- Both sides change together through the committed copy of the contract. A new code is a new value of a contract
  enum, so the backend test that compares the copy with the served document fails until the copy is written again,
  and the generated client then names the code.
- A new code needs a text in every language of the web app before a screen can show it. Until then the screen
  shows the text of a failed request.
- The web app's rule on request failures (F-14 of the
  [frontend code rules](../../../src/frontend/user-app/docs/rules.md)) changes with the client code that carries
  the codes to a screen, and the text of that rule links this record.
- The first eight problem codes were in the contract from the start, before every route that sends them, so the
  copy did not change for a new code with every route of the accounts. The four codes of Google sign-in were
  added later, as new values.
- A client that decides by `title` or `detail` breaks without notice, because neither is part of the contract.
- The shape is carried by every later endpoint and every later form. Renaming a member or a code later touches
  the backend, the copy, the generated client and the translation files at once.
- Every caller of a changing route sends the request header: the web app, a test and a script alike. A call
  without it fails with `400` and `RequestHeaderMissing`, whatever its body.
- A new route that changes something needs no code for the header check. A new route that reads never changes
  anything, because nothing asks it for the header.
  Amended by the backend's record
  [0007 Google sign-in through an identity port](../../../src/backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md):
  the callback of Google sign-in is the one reading route that changes something, and a reviewer of a new `GET`
  route checks that it is not a second one.
- A new route that sends an e-mail or checks a secret takes a limit, and a reviewer checks that it does.
- `Retry-After` is the longest wait, not the exact one: a client that waits that long is let in, and one that
  comes back earlier may be let in too.
- Behind a reverse proxy the limits count the proxy as one client until the service reads the forwarded address.
- An anti-forgery token, should one be needed later, touches every changing route and the web app's transport.
