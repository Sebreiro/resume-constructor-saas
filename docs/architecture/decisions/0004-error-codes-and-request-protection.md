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

This part is written together with the code that enforces it.

## Consequences

- Both sides change together through the committed copy of the contract. A new code is a new value of a contract
  enum, so the backend test that compares the copy with the served document fails until the copy is written again,
  and the generated client then names the code.
- A new code needs a text in every language of the web app before a screen can show it. Until then the screen
  shows the text of a failed request.
- The web app's rule on request failures (F-14 of the
  [frontend code rules](../../../src/frontend/user-app/docs/rules.md)) changes with the client code that carries
  the codes to a screen, and the text of that rule links this record.
- All eight problem codes are in the contract from the start, also the ones that no route sends yet, so the copy
  does not change for a new code with every route of the accounts.
- A client that decides by `title` or `detail` breaks without notice, because neither is part of the contract.
- The shape is carried by every later endpoint and every later form. Renaming a member or a code later touches
  the backend, the copy, the generated client and the translation files at once.
