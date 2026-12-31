# ResumeConstructor.Core.DAL

## Responsibility

The data access layer: the EF Core context, the mapping, the migrations and the classes that implement the ports
of `DAL.Abstractions`. `DalRegistration.AddDal` reads the setting `Database:Path` once and registers the factory
of the context on that database file, the start-up step `DatabaseMigrator`, the implementations of the ports, the
health check of the database, and the user manager of ASP.NET Core Identity with its EF Core stores. The context
has one entity, the account, in the table `account`. Today the one port, `IDatabaseStatusReader`, is implemented
by `DatabaseStatusReader`, which tells whether the file opens and every committed migration is applied in it.

| Folder | What it holds |
|--------|---------------|
| `Persistence/` | The context `ResumeDbContext`, the time convention `UtcTicksConverter`, the database file, the provider class, the start-up step, the context factory for the `dotnet ef` commands, the implementations of the ports, the health check `DatabaseHealthCheck` and the log messages `DalLog` |
| `Accounts/` | The account entity `Account`, which derives from Identity's user type, and its mapping `AccountMapping`. Identity's user manager and its stores work on this entity |
| `Migrations/` | The migration files that EF Core scaffolds, and nothing else |

## Allowed dependencies

- `ResumeConstructor.Core.DAL.Abstractions`

DAL never references API, Application or CompositionRoot. The layer graph also allows the domain project; it joins
this list in the change that creates the project.

DAL is the only project that references an EF Core package, which is any package whose name contains
`EntityFrameworkCore`. It references four: the SQLite provider `Microsoft.EntityFrameworkCore.Sqlite`; the
design-time package `Microsoft.EntityFrameworkCore.Design`, as a private asset;
`Microsoft.AspNetCore.Identity.EntityFrameworkCore`, the EF Core stores of Identity; and
`Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`, the key store of Data Protection that keeps the key
ring in the database, which is pinned and referenced, with no code that uses it yet. DAL uses the framework
reference `Microsoft.AspNetCore.App`, which also brings Identity's core types, and adds no package for the types
of the service collection, of hosted services and of health checks.

## Rules

- It is an implementation project: its registration class `DalRegistration` is public, and the context, the
  mapping and every other hand-written type are `internal`. Only CompositionRoot and the test projects reference
  it.
- The scaffolded migration class is `public`, as EF Core writes it. It is the one public type in DAL besides the
  registration class, as
  [decision record 0004](../../../docs/decisions/0004-scaffolded-migrations-are-generated-code.md) states.
- EF Core types stay inside DAL. No port of `DAL.Abstractions` names one, and no other product project
  references an EF Core package.
- Identity stays inside DAL too, as
  [decision record 0005](../../../docs/decisions/0005-accounts-on-identity-inside-dal.md) states. `AddDal`
  registers Identity's user manager for `Account` with the EF Core stores on `ResumeDbContext`, with one account
  per address, and nothing else of Identity: no roles, no sign-in manager, no cookie scheme, no token provider
  and no endpoint. Identity's stores take the scoped context, which the registration of the context factory also
  adds. No type of Identity is named outside DAL; that is a review item.
- The account entity `Account` derives from Identity's user type, whose setters are public. It is the one
  exemption of the entity rule of the
  [type rules](../../../docs/code-architecture.md#type-rules), and it is `internal`. Every other entity follows
  the rule.
- An entity is mapped by a mapping class of its own, beside it, and `ResumeDbContext` applies every mapping class
  of the assembly, so a new entity does not change the context. The mapping names the table, every column, the
  key and every index in snake_case; no naming package is used, and no name is left to a default of the
  provider.
- Time has one convention: every `DateTimeOffset` of the model is stored as its UTC ticks, in a whole-number
  column, by `UtcTicksConverter`. The convention is set once, in `ResumeDbContext`, for every property of that
  type, so the database compares and orders moments, and no mapping sets a conversion of its own for a time.
  `MigrationChainTests` fails when the committed migrations differ from the model.
- The provider is named once, in `DatabaseProvider`. No other production class names the namespace of the
  database engine, so a change of the engine changes that class and the migrations.
- The schema changes only through committed migrations. `EnsureCreated` is never used. The files in `Migrations/`
  are committed as EF Core scaffolds them, under the rules for
  [generated code](../../../docs/code-style.md#generated-code).
- Data is read and written through EF Core queries only. Raw SQL through EF Core and `EnsureCreated` are banned
  API (`RS0030`), also in a migration; the [build policy files](../../build/README.md) list the entries and the
  test that proves them.
- The path of the database file comes from the setting `Database:Path` only; the layer has no default of its own.
  A value that is missing, empty or only white space fails `AddDal` with an error that names the setting, so the
  host does not start. The host gives the setting a default in the Development environment only, as the
  [host's docs](../../ResumeConstructor.Core.CompositionRoot/docs/README.md) state. `DatabaseStartupTests` and
  `HostProcessTests` in the integration tests enforce this.
- The migrations are applied at every start of the host, in every environment, before the first request. A start
  that cannot migrate fails. When the file cannot be made or opened, one error line names its full path first.
- The layer's log messages are source-generated in `DalLog`, each with a fixed event id. The error line of a
  database file that cannot be made or opened has the event id `2000`. The path goes to the log only; no HTTP
  answer holds it.
- A class that reads or writes data takes the factory of the context and makes a short-lived context for each
  call.
- The database has a health check, `DatabaseHealthCheck`, which `AddDal` registers by hand under the name
  `database` with the tag `critical`, with no health check package. It asks `IDatabaseStatusReader`, the reader
  that the service status route asks, and names no EF Core type of its own. Its result has no description, no
  exception and no data. The tests in `IntegrationTests/Health/` enforce the name, the tag and the answer; the
  [health checks](../../../docs/code-architecture.md#health-checks) section of the code architecture states how
  the HTTP layer reads the tag.
- `PackageReferenceTests` enforces two of these rules: EF Core packages stay inside DAL, and the provider's
  namespace is named in `DatabaseProvider` only. The test host factory of the integration tests is the one other
  file that names that namespace.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
