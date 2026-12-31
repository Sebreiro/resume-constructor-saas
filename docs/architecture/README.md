# Architecture

Resume Constructor is two deployable parts in one repository: a .NET backend that owns the data and the rules, and
a browser app that talks to it only over HTTP.

| Part | Shape | Docs |
|------|-------|------|
| Backend | One .NET solution with a layered project graph and a single ASP.NET Core host | [Backend index](../../src/backend/AGENTS.md), [code architecture](../../src/backend/docs/code-architecture.md) |
| Frontend | One static single-page app in TypeScript and React, built by Vite | [Frontend index](../../src/frontend/AGENTS.md), [app docs](../../src/frontend/user-app/docs/README.md) |

The contract between them is the HTTP API. Its DTOs, enums and routes live in the backend project
`ResumeConstructor.Core.API.Abstractions`. The backend publishes the contract as an OpenAPI document, and one
command of the frontend writes it into the committed copy in its own `contract/` folder, from which the frontend
generates its client. A backend test fails when the copy differs from the document the backend serves;
[record 0003](decisions/0003-one-address-and-the-api-contract.md) states the flow. Neither part imports code of
the other.

## Repository-wide docs

- [Repository layout](repository-layout.md): what each folder is for and where new things go.

## Decision records

A decision that affects more than one part of the repository is recorded here. A decision about one part lives in
that part's own `decisions/` folder: [backend](../../src/backend/AGENTS.md#decision-records),
[frontend](../../src/frontend/user-app/docs/README.md#decision-records).

- [0001 Inherited conventions](decisions/0001-inherited-conventions.md): which conventions come from the
  KingdomZombies and LangProj repositories, and what this repository does differently.
- [0002 Rules are enforced by tools](decisions/0002-rules-are-enforced-by-tools.md): a rule is a tool setting with
  a test, and an exemption is recorded where it applies.
- [0003 One address and the API contract](decisions/0003-one-address-and-the-api-contract.md): the product opens
  at one address, every product route is under `/api/`, the frontend's client is generated from the contract the
  backend publishes, and every text a user reads lives in the frontend's translation files.
- [0004 Error codes and request protection](decisions/0004-error-codes-and-request-protection.md): an error
  answer carries a code and a list of field errors beside its trace id, the frontend holds the text of every
  code, and a code it does not know is shown as a failed request. The part on request protection is written with
  the code that enforces it.
