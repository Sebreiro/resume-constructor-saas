# ResumeConstructor.Core.IntegrationTests

## Responsibility

The integration tests of the backend, an xUnit v3 test executable. They run the real host in process and prove the
HTTP behaviour: the health endpoint, the service status endpoint, the JSON contract, the error responses and the
request log. Their run also measures the coverage gate of the product assemblies.

## Allowed dependencies

- `ResumeConstructor.Core.CompositionRoot`
- `ResumeConstructor.Core.API`
- `ResumeConstructor.Core.API.Abstractions`
- `ResumeConstructor.Core.DAL`: the shared factory closes the pooled connections of the database driver, whose
  connection type arrives with this project
- `ResumeConstructor.Core.DAL.Abstractions`: a test replaces a port of the data access layer, such as
  `IDatabaseStatusReader`, in its test host

As a test project it may reference implementation projects. Another product project joins this list in the change
that first references it.

## Rules

- Every in-process host is a `ResumeApiFactory` from `Infrastructure/`. Constructing a plain
  `WebApplicationFactory` and using a `TestServer` directly are banned (`RS0030`), and an architecture test
  allows no other factory class.
- Tests sit in feature folders. A test folder has the name of the production folder it tests, in whichever
  product project that folder is: `Health/`, `Json/` and `ServiceStatus/` exist today. `Http/` holds the tests of
  the pipeline as a whole, and `Infrastructure/` holds what the tests share: the factory, the captured log and the
  test-only route that throws.
- Test methods are named `Method_State_Expected`, in exactly three parts.
- Assertions use Shouldly; `Xunit.Assert` is banned.
- Settings reach a host only through `UseSetting`. A test never changes the environment variables of the test
  process.
- Never enable xUnit's `ParallelMode.All`.
- Its run must cover at least 90% of the lines and 80% of the branches of the product assemblies.
- Every rule in [code style](../../../docs/code-style.md) and [testing](../../../docs/testing.md) applies.
