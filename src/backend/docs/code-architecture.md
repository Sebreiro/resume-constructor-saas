# Backend code architecture

The backend is a layered solution with one host. This page states the target shape and the rules. Each rule names
what enforces it; the rules that no tool checks are listed once more under [Review checklist](#review-checklist).

## Layer graph

A project is created by the first feature that needs it, with its `docs/README.md`. Today the solution holds the
host, the HTTP layer and the HTTP contract.

| Project | May reference |
|---------|---------------|
| `ResumeConstructor.Core.CompositionRoot` | Every product project |
| `ResumeConstructor.Core.API` | `API.Abstractions`, `Application.Abstractions` |
| `ResumeConstructor.Core.API.Abstractions` | Nothing |
| `ResumeConstructor.Core.Application` | `Application.Abstractions`, `DAL.Abstractions`, `Integration.Abstractions`, `Domain` |
| `ResumeConstructor.Core.Application.Abstractions` | Nothing |
| `ResumeConstructor.Core.Domain` | Nothing |
| `ResumeConstructor.Core.DAL` | `DAL.Abstractions`, `Domain` |
| `ResumeConstructor.Core.DAL.Abstractions` | `Domain` |
| `ResumeConstructor.Core.Integration.Abstractions` | Nothing |
| `ResumeConstructor.Core.IntegrationTests` | CompositionRoot and any other product project |
| `ResumeConstructor.Core.ArchitectureTests` | Any product project it inspects |
| `packages/Sebreiro.*` | Other `Sebreiro.*` packages only |

Every project also gets the analyzers of `Sebreiro.CodeRules.Analyzers` through
[`Directory.Build.targets`](../resume-constructor-core/Directory.Build.targets). That edge loads the analyzers
into the compiler and adds no assembly reference, so no project lists it.

## Dependency rules

- A project references only what the Allowed dependencies section of its own `docs/README.md` names. A new
  reference is therefore always a visible change to a document. Enforced by `ProjectDocumentationTests`.
- Only CompositionRoot and the test projects reference an implementation project. Every other project depends on
  `.Abstractions` projects and on the domain. Enforced by `ProjectDocumentationTests`.
- Transitive project references are disabled, so a project cannot use a layer it does not reference. Enforced by
  `DisableTransitiveProjectReferences` in `Directory.Build.props`.
- Outside CompositionRoot no code resolves services from `IServiceProvider`, a scope or `ActivatorUtilities`;
  dependencies arrive through the constructor. Enforced by `RS0030` with
  [`BannedSymbols.Layers.txt`](../resume-constructor-core/build/BannedSymbols.Layers.txt).
- Every project file is listed in the solution file. Enforced by `ProjectDocumentationTests`.
- Packages under `packages/` name nothing of the product.

## Type rules

- An `.Abstractions` project holds interfaces, DTOs, enums and constants, and no behaviour.
- An implementation project has one public type, its registration class with one `AddXxx` extension method
  (`ApiRegistration.AddApi`). Everything else is `internal`.
- A DTO is a class named `*Dto`; a DTO of the HTTP contract is named `*RequestDto` or `*ResponseDto`. Its
  properties have private setters and its constructor sets every one. Enforced for the HTTP contract by
  `ContractTypeTests`.
- An entity has private setters and a constructor that takes every required value. The parameterless constructor an
  ORM needs is private and marked `[Obsolete]`.
- An options class has private setters and is bound with `BindNonPublicProperties`.
- Mapping between entities, application DTOs and HTTP DTOs is written by hand, with constructors. There is no
  mapping library.
- A domain enum never leaves the backend: the HTTP contract has its own enums.

## Folders and namespaces

- Inside a project, code is grouped by feature in PascalCase folders (`Health/`, `Json/`), and the namespace is
  the root namespace plus the folder path. Enforced by `IDE0130`.
- A project's own document is `docs/README.md` with the sections Responsibility, Allowed dependencies and Rules.
  Enforced by `ProjectDocumentationTests`.

## JSON contract

The HTTP JSON settings are set once, in `JsonContract.Configure`, and nowhere else. Enforced by the tests in
`IntegrationTests/Json/`.

- Property names are camelCase.
- An enum is written as its pinned name, and an incoming enum must equal a pinned name exactly: a number, another
  casing or `Unknown` is rejected.
- Null properties are left out of responses; unknown request properties are ignored.
- A missing required value, or a null for a non-nullable one, is rejected before app code runs.

## Enums

- An enum of the HTTP contract starts with `Unknown = 0`, which is never sent and never accepted, and every member
  pins its wire name with `[JsonStringEnumMemberName]`. Enforced by `ContractTypeTests`.
- Values are only added, never renamed or removed, so a client maps a value it does not know to its own fallback.

## Time

- Time is a `DateTimeOffset`, read from an injected `TimeProvider`. Enforced by `RS0030`.

## Errors

- An unhandled exception becomes a `500` ProblemDetails body (RFC 9457), and an empty error response gets a
  ProblemDetails body too. No exception text reaches a client, in any environment. Enforced by the tests in
  `IntegrationTests/Http/`.

## Health checks

- `GET /health` reports the registered health checks. Only the statuses and the durations reach a client.
  Enforced by the tests in `IntegrationTests/Health/`.
- Every external dependency gets a health check tagged `critical` or `non-critical`. The layer that owns the
  dependency registers it.

## Versions

- The version is one value, `VersionPrefix` in `Directory.Build.props`. Nothing else states a version.

## Review checklist

No tool checks these rules yet, so a reviewer does:

- an `.Abstractions` project holds no behaviour;
- an implementation project has exactly one public type, its registration class;
- entities, options classes and DTOs outside the HTTP contract follow the type rules;
- mapping is written by hand;
- a domain enum does not appear in the HTTP contract;
- every external dependency has a tagged health check;
- contract enum values are only added;
- a package under `packages/` names nothing of the product.

When one of these gets a check, it moves out of this list.
