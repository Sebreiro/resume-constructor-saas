# ResumeConstructor.Core.IntegrationTests

## Responsibility

The integration tests of the backend, an xUnit v3 test executable. They run the real host in process and prove the
HTTP behaviour: the health endpoint, the JSON contract and the error responses. Their run also measures the
coverage gate of the product assemblies.

## Allowed dependencies

- `ResumeConstructor.Core.CompositionRoot`
- `ResumeConstructor.Core.API`
- `ResumeConstructor.Core.API.Abstractions`
- any other product project, once it exists

As a test project it may reference implementation projects.

## Rules

- Every in-process host is a `ResumeApiFactory` from `Infrastructure/`. Constructing another
  `WebApplicationFactory` or a `TestServer` is banned (`RS0030`).
- Tests sit in feature folders that match the production folders: `Health/`, `Json/`, `Http/`.
- Test methods are named `Method_State_Expected`, in exactly three parts.
- Assertions use Shouldly; `Xunit.Assert` is banned.
- Settings reach a host only through `UseSetting`. A test never changes the environment variables of the test
  process.
- Never enable xUnit's `ParallelMode.All`.
- Its run must cover at least 90% of the lines and 80% of the branches of the product assemblies.
- Every rule in [code style](../../../docs/code-style.md) and [testing](../../../docs/testing.md) applies.
