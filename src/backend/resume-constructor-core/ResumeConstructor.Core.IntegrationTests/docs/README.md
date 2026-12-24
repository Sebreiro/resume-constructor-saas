# ResumeConstructor.Core.IntegrationTests

## Responsibility

The integration tests of the backend, an xUnit v3 test executable. They run the real host in process and prove the
HTTP behaviour: the health endpoint, the JSON contract, the error responses and the request log. Their run also
measures the coverage gate of the product assemblies.

## Allowed dependencies

- `ResumeConstructor.Core.CompositionRoot`
- `ResumeConstructor.Core.API`
- `ResumeConstructor.Core.API.Abstractions`
- any other product project, once it exists

As a test project it may reference implementation projects.

## Rules

- Every in-process host is a `ResumeApiFactory` from `Infrastructure/`. Constructing a plain
  `WebApplicationFactory` and using a `TestServer` directly are banned (`RS0030`), and an architecture test
  allows no other factory class.
- Tests sit in feature folders: `Health/` and `Json/` match the production folders, and `Http/` holds the tests
  of the pipeline as a whole. `Infrastructure/` holds what the tests share: the factory, the captured log and the
  test-only route that throws.
- Test methods are named `Method_State_Expected`, in exactly three parts.
- Assertions use Shouldly; `Xunit.Assert` is banned.
- Settings reach a host only through `UseSetting`. A test never changes the environment variables of the test
  process.
- Never enable xUnit's `ParallelMode.All`.
- Its run must cover at least 90% of the lines and 80% of the branches of the product assemblies.
- Every rule in [code style](../../../docs/code-style.md) and [testing](../../../docs/testing.md) applies.
