# Backend testing

The backend has three test projects. All of them are xUnit v3 executables that run on Microsoft.Testing.Platform,
and all of them follow the production code rules; [code style](code-style.md#tests) lists the few differences.

| Project | What it proves | How it runs |
|---------|----------------|-------------|
| `ResumeConstructor.Core.IntegrationTests` | The behaviour of the product | The real host in process |
| `ResumeConstructor.Core.ArchitectureTests` | The structure rules: docs, references, contract types, source files, workflows | Reads the working tree and the contract assembly |
| `Sebreiro.CodeRules.Analyzers.Tests` | Every analyzer rule | Compiles samples in memory |

## Behaviour is tested through the host

There is no project of isolated unit tests for product code. A behaviour is tested the way a client meets it:
through the real host, its middleware, its JSON settings and its registrations. The
[decision record](decisions/0002-tests-are-integration-tests.md) states why. A piece of pure logic that is hard
to reach through HTTP may be tested directly in the same project; `InternalsVisibleTo` already gives the
integration tests access to the internals of every product project.

## Writing an integration test

- Tests are grouped by feature in folders: `Health/` and `Json/` match the production folders, `Http/` holds
  the tests of the pipeline as a whole, and `Infrastructure/` holds what the tests share.
- A test method is named `Method_State_Expected`, in exactly three parts. Enforced by `TestNameTests`.
- A public test class and a public test method have an XML doc comment that says what the test proves
  (`CS1591`).
- The host is always a `ResumeApiFactory`. Constructing a plain `WebApplicationFactory` and using a `TestServer`
  directly are banned (`RS0030`), and no other class derives from `WebApplicationFactory` (`SourceFileTests`), so
  every test host is built the same way.
- A test changes the host through the factory: test-only services through its constructor or
  `ConfigureTestServices`, settings through `UseSetting`. A test never changes the environment variables of the
  test process.
- Assertions use Shouldly. `Xunit.Assert` is banned (`RS0030`).
- Tests of one class run in order and classes run in parallel, the xUnit default. Do not enable
  `ParallelMode.All`.
- A test awaits with the test's cancellation token, `TestContext.Current.CancellationToken` (`xUnit1051`).

## Coverage gate

The integration test run must cover at least 90% of the lines and 80% of the branches of the product assemblies,
and the analyzer test run the same share of the analyzer assembly. CI fails below either value. A change that
drops coverage adds tests; it never lowers a threshold.

To measure locally, from `src/backend/resume-constructor-core/`:

```sh
dotnet tool restore
dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release \
  --coverage --coverage-output-format cobertura --results-directory artifacts/coverage
dotnet reportgenerator "-reports:artifacts/coverage/**/*.cobertura.xml" "-targetdir:artifacts/coverage/summary" \
  "-assemblyfilters:+ResumeConstructor.Core.*;-*Tests" "-reporttypes:TextSummary"
```

## Review checklist

No tool checks these rules, so a reviewer does:

- a test folder matches the production folder of the feature it tests;
- a test changes a host only through the factory and never changes the environment variables of the process;
- `ParallelMode.All` is not enabled.

## When persistence arrives

This section describes a harness that is not built yet, because nothing stores data yet. The first feature that
stores data adds it to the integration tests, in the same change:

- PostgreSQL runs in a container started once per test run with Testcontainers, never a shared server and never an
  in-memory substitute.
- The schema is migrated once into a template database, and each test class gets its own database cloned from the
  template, so classes stay independent and can run in parallel.
- The host under test connects with the application's own database role, so a missing privilege fails a test.
- Calls to an external provider are answered from recorded responses in `Fixtures/<provider>/`, and a handler
  filter fails any request to a host other than loopback and the test containers.
