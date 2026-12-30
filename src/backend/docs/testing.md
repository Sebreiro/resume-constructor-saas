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

- Tests are grouped by feature in folders. `Health/`, `Json/`, `OpenApi/`, `Persistence/` and `ServiceStatus/`
  match the production folders of the same names, `Http/` holds the tests of the pipeline as a whole, and
  `Infrastructure/` holds what the tests share.
- A test method is named `Method_State_Expected`, in exactly three parts. Enforced by `TestNameTests`.
- A public test class and a public test method have an XML doc comment that says what the test proves
  (`CS1591`).
- The host is always a `ResumeApiFactory`. Constructing a plain `WebApplicationFactory` and using a `TestServer`
  directly are banned (`RS0030`), and no other class derives from `WebApplicationFactory` (`SourceFileTests`), so
  every test host is built the same way.
- A test changes the host through the factory: test-only services through its constructor or
  `ConfigureTestServices`, settings through `UseSetting`. A test never changes the environment variables of the
  test process.
- A test that needs a database uses the database file of its own host. It never shares a database file with
  another host and never uses an in-memory database; [Database tests](#database-tests) describes the harness.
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
- no test uses an in-memory database, the database file of another host or the database of a local run;
- `ParallelMode.All` is not enabled.

## Database tests

The tests that need a database run on SQLite files through EF Core, the engine the product itself runs on today.
Nothing is installed or started for them: no database server and no other program beside the tests.
[0003 Database tests run on SQLite](decisions/0003-database-tests-run-on-sqlite.md) records the decision, lists
what these tests cannot show, and says that they move to PostgreSQL in Phase 33.

- Every `ResumeApiFactory` has a temp folder of its own, and every host it builds gets a new database file in
  that folder, through the setting `Database:Path`. The host makes and migrates the file itself at its start,
  with the committed migrations, as the product does. No test makes the schema another way.
- Disposing the factory closes the pooled connections of the database driver and deletes the folder, so a test
  always disposes its factory (`await using`).
- Test classes stay parallel, because no two hosts share a file.
- A test that removes or replaces the database file of its host calls `ResumeApiFactory.ClearConnectionPools()`
  first. On Windows a file stays locked while a pooled connection is open.
- A test that proves where the file is made, or that it cannot be made, gives the factory the `databasePath`
  itself and owns that place.
- A test gets a database that is not ready, without touching the file, by migrating the chain down to the empty
  database: it takes the factory of the context from the services of its host and asks the migrator of EF Core
  for the target `Migration.InitialDatabase`.
- The tests in `Persistence/` prove the start-up step, the exit code of the real process, the migration chain
  down and up again, and the banned-API entries for raw SQL. They also prove that the database path has a default
  in the Development environment only: one test reads the settings of the host for Development without building
  a host, so the database of a local run is never opened, and one starts the real process in Production with no
  path and expects it to end.

## Answers of external providers

This section describes a harness that is not built yet, because nothing calls an external provider yet. The
first feature that calls one adds it to the integration tests, in the same change:

- Calls to an external provider are answered from recorded responses in `Fixtures/<provider>/`, and a handler
  filter fails any request to a host other than loopback.
