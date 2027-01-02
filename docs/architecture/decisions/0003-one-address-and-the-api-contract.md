# 0003 One address and the API contract

Status: Accepted, 2026-12-30

Amended by [0004 Error codes and request protection](0004-error-codes-and-request-protection.md): the sentence
"An error is a problem body (`ProblemDetails`) with a trace id" now reads with the members `code` and `errors`.

Amended by the backend's record
[0007 Google sign-in through an identity port](../../../src/backend/docs/decisions/0007-google-sign-in-through-an-identity-port.md):
the sentence "It forwards every request under `/api/` to the backend" now reads with a second path. The dev
server also forwards every request under `/dev/google-stand-in/`, in development only, for the local stand-in of
Google sign-in, whose page has to open on the app's own origin. Every route of the product stays under `/api/`.

## Context

The product is two programs, the backend and the web app, and they met for the first time when the first screen
asked the first route of the backend. That meeting needed four answers, and every later route, screen and text is
built on them:

- At which address a person opens the product, when two programs run.
- What a route of the backend looks like, and what its answers look like.
- How the web app learns the contract of the backend, when neither part imports code of the other.
- Where a text that a person reads is written, when the interface has two languages and more follow.

Each part's own docs hold the detail of its side. This record states what both sides agreed on, so that a change
on one side is not made without the other.

## Decision

The decision has four parts. Each is stated as rules, with what enforces them and with the doc that holds the
detail.

### One address

- A user and a developer open the product at one address. The page calls only its own origin: no code of the web
  app names the address of the backend.
- In development that address is the dev server of the web app, `http://localhost:5173`. It forwards every request
  under `/api/` to the backend, by default on `http://localhost:5080`; the target is one setting of the dev
  server, `BACKEND_URL`. The [README](../../../README.md#start-the-product) has the steps.
- The interface language is not part of the address: no path prefix and no query parameter.

Enforced by the browser tests of the web app: their fixture fails a test on a request to any origin but the app's
own, one test checks that the status answer came from the app's own origin, and the language test checks that the
address stays the same when the language changes. Detail: the web app's records
[0002](../../../src/frontend/user-app/docs/decisions/0002-dev-and-e2e-use-the-real-backend.md) and
[0003](../../../src/frontend/user-app/docs/decisions/0003-interface-translations.md).

### The shape of `/api`

- Every route of the product is under `/api/`, in lower-case kebab-case, with no version segment:
  `/api/<resource>`. The web app and the backend ship together, and "v1" in this repository means a version of the
  product.
- A response body is JSON, written with serialisation rules that are pinned in one place: camelCase names, null
  properties left out, a number only as a JSON number.
- An enumeration travels as its pinned name, never as a number. Its `Unknown` member is never sent and never
  accepted.
- An error is a problem body (`ProblemDetails`) with a trace id. It holds no exception text and no sentence meant
  for a user.
- The monitoring route `/health` is outside `/api` and outside the published contract, and the web app never calls
  it.

Enforced by the backend's integration tests of the JSON settings, of the published document and of the error
answers, and by `ContractTypeTests`; on the web app's side `pnpm run check:no-backend-calls` fails when a source
file names the monitoring route. Detail: the backend's code architecture, under
[JSON contract](../../../src/backend/docs/code-architecture.md#json-contract),
[Published contract](../../../src/backend/docs/code-architecture.md#published-contract),
[Errors](../../../src/backend/docs/code-architecture.md#errors) and
[Health checks](../../../src/backend/docs/code-architecture.md#health-checks).

### The contract flow

- The backend is the source of the contract. It publishes one OpenAPI document, at `/openapi/v1.json`, in the
  Development environment only.
- One command of the web app, `pnpm run contract:write`, writes that document into the committed copy
  `contract/api.json`, from a running backend. Nobody types the contract by hand.
- The client, the schemas and the mocks of the web app are generated from that copy by `pnpm run generate`, and
  they are committed.
- The build of neither part writes a file of the other.

Enforced by the backend test `OpenApiDocument_CommittedCopy_EqualsTheServedDocument`, which fails when the copy
differs from the document the backend serves, and by the web app's `pnpm run generate:check`, which fails when the
generated files are not what the copy gives. Detail: the
[published contract](../../../src/backend/docs/code-architecture.md#published-contract) of the backend, the
[frontend code rules](../../../src/frontend/user-app/docs/rules.md), and the steps under
[a changed HTTP contract](../../workflow/verification.md#a-changed-http-contract).

### Where each kind of text lives

- Every sentence a user reads lives in the translation files of the web app, in English and in Spanish.
- The backend sends codes and names, and no sentence for a user: an answer holds enumerations of the contract, or
  a problem body with a trace id. The web app turns them into text from its own files, and it never shows the
  title or the detail of a problem.
- Log messages and developer docs are in English.
- No e-mail exists yet. The texts of an e-mail will be the one kind of user text the backend holds, in
  translation files of its own.

Three checks of the web app guard the texts. A lint rule fails on screen text that is written in a component
(the rule "Screen text lives in the translation files"). A check, `pnpm run check:translations`, fails when a
text is missing in one language (the rule "Every language has every text"). A lint rule keeps the translation
library behind one module (the rule "Only the shared i18n module imports the translation library"). The
[frontend code rules](../../../src/frontend/user-app/docs/rules.md) hold the three rules. That no DTO of the
backend holds a sentence for a user is a review item of the backend's
[published contract](../../../src/backend/docs/code-architecture.md#published-contract).

### One fact about the backend layers

The first route passed every layer, and that settled how a layer gets the types of the service collection, of
hosted services and of health checks. `Application` and `DAL` take the ASP.NET Core shared framework through the
framework reference `Microsoft.AspNetCore.App` and add no package for those types. The docs of
[Application](../../../src/backend/resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md) and
of [DAL](../../../src/backend/resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md) say the same.
Nothing but review keeps it.

## Consequences

- A new interface language needs a new set of translation files in the web app, and nothing in the backend.
- If a public page later needs one address per language, every route and every link of the web app changes.
- Every change of the contract needs the committed copy and the generated client in the same pull request. A pull
  request that changes only the backend's side fails the backend test.
- The shape of `/api` is carried by every later route, by the published contract, by the generated client and by
  the forward of the dev server. Changing it later touches all of them, and it cannot be changed quietly once
  somebody outside holds such an address, as a payment callback or a link in an e-mail does.
- A developer runs two programs to see one page, and the page fails its first request when the backend is not
  running.
- The forward exists in the dev server, and in the server of the browser tests that takes it over. How the built web app and the backend share one address in
  production is decided with the production run.
- A message of the backend can reach a user only as a code that the web app has a text for. A new code needs a
  new text in every language before a screen can show it.
