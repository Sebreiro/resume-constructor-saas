# Backend — Agent Guide

The backend is one .NET 10 solution, `resume-constructor-core/ResumeConstructor.Core.slnx`, with an ASP.NET Core
host. Its code rules are strict: a violation fails the build or the architecture tests. Open only the docs the
task needs. The [root guide](../../AGENTS.md) has the repository-wide rules.

## Projects

Each project's `docs/README.md` states its responsibility, its allowed dependencies and its rules. Product projects
sit in `resume-constructor-core/`, reusable packages in `resume-constructor-core/packages/`.

| Project | Responsibility |
|---------|----------------|
| [ResumeConstructor.Core.CompositionRoot](resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md) | The only host: configuration, logging and each layer's registration, in order |
| [ResumeConstructor.Core.API](resume-constructor-core/ResumeConstructor.Core.API/docs/README.md) | The HTTP layer: middleware, endpoints, the JSON contract and the health endpoint |
| [ResumeConstructor.Core.API.Abstractions](resume-constructor-core/ResumeConstructor.Core.API.Abstractions/docs/README.md) | The HTTP contract: request and response DTOs, their enums and the route constants |
| [ResumeConstructor.Core.Application](resume-constructor-core/ResumeConstructor.Core.Application/docs/README.md) | The application layer: the use cases, which reach stored data through the ports of the data access layer |
| [ResumeConstructor.Core.Application.Abstractions](resume-constructor-core/ResumeConstructor.Core.Application.Abstractions/docs/README.md) | The ports of the application layer: the interfaces of the use cases, with their DTOs and enums |
| [ResumeConstructor.Core.DAL](resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md) | The data access layer: the EF Core context, the migrations and the implementations of its ports |
| [ResumeConstructor.Core.DAL.Abstractions](resume-constructor-core/ResumeConstructor.Core.DAL.Abstractions/docs/README.md) | The ports of the data access layer: the interfaces through which stored data is read and written |
| [ResumeConstructor.Core.Domain](resume-constructor-core/ResumeConstructor.Core.Domain/docs/README.md) | The domain: the rules of the values the product stores, on the base class library only |
| [ResumeConstructor.Core.Integration.Abstractions](resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/docs/README.md) | The ports of the integrations: the interfaces through which the application layer reaches a service outside the product; today the mail port and the identity port |
| [ResumeConstructor.Core.Integration.Google](resume-constructor-core/ResumeConstructor.Core.Integration.Google/docs/README.md) | The client of the identity provider: an OpenID Connect client that asks Google, or its stand-in, who a person is |
| [ResumeConstructor.Core.Integration.GoogleStandIn](resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/docs/README.md) | The identity provider of local runs and tests: a small OpenID Connect provider inside the host that stands in for Google and calls nothing over a network |
| [ResumeConstructor.Core.Integration.MailCatcher](resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/docs/README.md) | The mail adapter of local runs and tests: it writes each e-mail as one file into a folder and sends nothing over a network |
| [ResumeConstructor.Core.IntegrationTests](resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md) | Integration tests that run the real host in process |
| [ResumeConstructor.Core.ArchitectureTests](resume-constructor-core/ResumeConstructor.Core.ArchitectureTests/docs/README.md) | Tests of the docs tree, the project references, the contract types, the source files and the CI workflows |
| [Sebreiro.CodeRules.Analyzers](resume-constructor-core/packages/Sebreiro.CodeRules.Analyzers/docs/README.md) | The reusable Roslyn analyzers with the custom `SCR` code rules |
| [Sebreiro.CodeRules.Analyzers.Tests](resume-constructor-core/packages/Sebreiro.CodeRules.Analyzers.Tests/docs/README.md) | In-memory tests of every analyzer rule |

## Dependency rules

- CompositionRoot is the only host and the only production project that references implementation projects.
- Transitive project references are disabled: a project uses only the projects it references directly.
- Consumers reference only `.Abstractions` projects and the domain.
- No production code outside CompositionRoot resolves services from `IServiceProvider`; test projects may.
- Only DAL references an EF Core package and names the database provider.
- Data access goes through EF Core queries and committed migrations. Raw SQL through EF Core and `EnsureCreated`
  are a build error, and so are lifting a query filter and the bulk writes of EF Core.
- Packages under `packages/` are product-agnostic: nothing in them names `ResumeConstructor`.

## Code rules

- [Code style](docs/code-style.md): build settings, formatting, naming, members, named arguments, size limits,
  banned APIs and how to record an exemption.
- [Code architecture](docs/code-architecture.md): the layer graph, the dependency rules, the type rules, the JSON
  contract, the published contract, enums, time and health checks.
- [User data](docs/user-data.md): the steps for a new kind of library item, and what a table, a use case, a port, a job
  and a test need so that the data of one account stays with it.
- [Testing](docs/testing.md): the three test projects, how an integration test is written, the database tests,
  the account tests and the coverage gate.
- [Build policy files](resume-constructor-core/build/README.md): the banned-API lists and where each applies.

## Decision records

- [0001 Layer graph](docs/decisions/0001-layer-graph.md): the host, the abstractions and the allowed references.
- [0002 Tests are integration tests](docs/decisions/0002-tests-are-integration-tests.md): behaviour is tested
  through the real host, not through isolated classes.
- [0003 Database tests run on SQLite](docs/decisions/0003-database-tests-run-on-sqlite.md): each test host gets
  its own SQLite file, with no container; the gaps are accepted until the tests move to PostgreSQL in Phase 33.
- [0004 Scaffolded migrations are generated code](docs/decisions/0004-scaffolded-migrations-are-generated-code.md):
  generated code is allowed only in the migrations folder of DAL, as the files EF Core scaffolds.
- [0005 Accounts on Identity inside DAL](docs/decisions/0005-accounts-on-identity-inside-dal.md): ASP.NET Core
  Identity stays inside DAL behind ports, and the account entity is the one exemption of the entity rule.
- [0006 E-mail through a stored queue and a mail port](docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md):
  every e-mail is a row of a stored queue first and leaves through the mail port; a row holds no token and no link.
- [0007 Google sign-in through an identity port](docs/decisions/0007-google-sign-in-through-an-identity-port.md):
  one port and one OpenID Connect adapter reach the identity provider, a stand-in serves local runs and tests,
  and a stored link decides which account a sign-in opens.
- [0008 User data belongs to one account](docs/decisions/0008-user-data-belongs-to-one-account.md): every row of
  user data names its account, the context filters and checks the owner, and the ways around both do not compile.
- [0009 Library items and the change log](docs/decisions/0009-library-items-and-the-change-log.md): every item is a row
  of one table with an id that never changes, and each save writes the record of its change in the same transaction.
- [0010 Library kinds, parents, levels and dates](docs/decisions/0010-library-kinds-parents-levels-and-dates.md): the
  nine later kinds of item, what stands under what, the levels of a language, what a missing date means, and the
  greatest size of a request body.

## Commands

Run from the repository root.

| Command | What it does |
|---------|--------------|
| `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode` | Restores exactly the packages of the committed lock files |
| `dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release` | Builds every project; any rule violation is an error |
| `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release` | Runs the three test projects |
| `dotnet run --project src/backend/resume-constructor-core/ResumeConstructor.Core.CompositionRoot` | Starts the API on `http://localhost:5080` in the Development environment and makes its database file at the first start; `GET /api/service-status` answers |

The [README](../../README.md#start-the-product) has the steps that start the whole product, the backend and the
web app, and says where the local database file is.
