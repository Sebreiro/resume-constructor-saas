# ResumeConstructor.Core.IntegrationTests

## Responsibility

The integration tests of the backend, an xUnit v3 test executable. They run the real host in process and prove the
HTTP behaviour: the health endpoint, the service status endpoint, the JSON contract, the published contract, the
error responses and the request log. They also prove what the host does with its database: the start-up step, the
migration chain and the ban on raw SQL. They prove the local mail catcher too: the file it writes for an e-mail,
and the start it refuses when a host does not name it. Their run also measures the coverage gate of the product
assemblies.

## Allowed dependencies

- `ResumeConstructor.Core.CompositionRoot`
- `ResumeConstructor.Core.API`
- `ResumeConstructor.Core.API.Abstractions`
- `ResumeConstructor.Core.DAL`: the shared factory closes the pooled connections of the database driver, whose
  connection type arrives with this project
- `ResumeConstructor.Core.DAL.Abstractions`: a test replaces a port of the data access layer, such as
  `IDatabaseStatusReader`, in its test host
- `ResumeConstructor.Core.Integration.Abstractions`: a test sends an e-mail through the mail port `IMailSender`
  of its test host
- `ResumeConstructor.Core.Integration.MailCatcher`: a test names the type and the log category of the catcher

As a test project it may reference implementation projects. Another product project joins this list in the change
that first references it.

The project file also copies the shared banned-API list, `build/BannedSymbols.txt`, beside the test assembly, so
`RawSqlBanTests` reads the real file. That is a content item, not a reference.

## Rules

- Every in-process host is a `ResumeApiFactory` from `Infrastructure/`. Constructing a plain
  `WebApplicationFactory` and using a `TestServer` directly are banned (`RS0030`), and an architecture test
  allows no other factory class.
- Tests sit in feature folders. A test folder has the name of the production folder it tests, in whichever
  product project that folder is: `Health/`, `Json/`, `OpenApi/`, `Persistence/` and `ServiceStatus/` exist
  today. `Http/` holds the tests of the pipeline as a whole, and `Infrastructure/` holds what the tests share:
  the factory, the captured log and the test-only route that throws.
- The tests that need a database run on SQLite files through EF Core, with no container and no database server.
  Every host that a `ResumeApiFactory` builds gets a new database file in the temp folder of that factory, and
  the host makes and migrates it at its start. Disposing the factory closes the pooled connections and deletes
  the folder.
- An e-mail of a test host is a file in the mail folder of its factory, `ResumeApiFactory.MailFolder`, inside the
  temp folder of that factory. A test reads it with `CaughtMail` from `Infrastructure/`: `ReadAll` gives the
  e-mails of a folder in the order of their file names, and `WaitForAsync` waits for the newest e-mail of one
  recipient. The caller bounds the wait with a token that ends after a time-out, so a missing e-mail fails the
  test and never hangs it. `Mail/` holds the tests of the catcher itself.
- A test never shares a database file with another host and never uses an in-memory database. A test that
  removes or replaces the file of its host calls `ResumeApiFactory.ClearConnectionPools()` first.
  [Database tests](../../../docs/testing.md#database-tests) describes the harness, and
  [decision record 0003](../../../docs/decisions/0003-database-tests-run-on-sqlite.md) states what these tests
  cannot show until they move to PostgreSQL in Phase 33.
- Test methods are named `Method_State_Expected`, in exactly three parts.
- Assertions use Shouldly; `Xunit.Assert` is banned.
- Settings reach a host only through `UseSetting`. A test never changes the environment variables of the test
  process.
- Never enable xUnit's `ParallelMode.All`.
- Its run must cover at least 90% of the lines and 80% of the branches of the product assemblies.
- Every rule in [code style](../../../docs/code-style.md) and [testing](../../../docs/testing.md) applies.
