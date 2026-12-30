# ResumeConstructor.Core.DAL

## Responsibility

The data access layer: the EF Core context, the mapping, the migrations and the classes that implement the ports
of `DAL.Abstractions`. `DalRegistration.AddDal` reads the setting `Database:Path` once and registers the factory
of the context on that database file, the start-up step `DatabaseMigrator` and the implementations of the ports.
Today the context has no entity, and the one port, `IDatabaseStatusReader`, is implemented by
`DatabaseStatusReader`, which tells whether the file opens and every committed migration is applied in it.

| Folder | What it holds |
|--------|---------------|
| `Persistence/` | The context `ResumeDbContext`, the database file, the provider class, the start-up step, the context factory for the `dotnet ef` commands and the implementations of the ports |
| `Migrations/` | The migration files that EF Core scaffolds, and nothing else |

## Allowed dependencies

- `ResumeConstructor.Core.DAL.Abstractions`

DAL never references API, Application or CompositionRoot. The layer graph also allows the domain project; it joins
this list in the change that creates the project.

DAL is the only project that references an EF Core package: the SQLite provider, and the design-time package as a
private asset. It uses the framework reference `Microsoft.AspNetCore.App` and adds no package for the types of the
service collection, of hosted services and of health checks.

## Rules

- It is an implementation project: its registration class `DalRegistration` is public, and the context, the
  mapping and every other hand-written type are `internal`. Only CompositionRoot and the test projects reference
  it.
- The scaffolded migration class is `public`, as EF Core writes it. It is the one public type in DAL besides the
  registration class, as
  [decision record 0004](../../../docs/decisions/0004-scaffolded-migrations-are-generated-code.md) states.
- EF Core types stay inside DAL. No port of `DAL.Abstractions` names one, and no other product project
  references an EF Core package.
- The provider is named once, in `DatabaseProvider`. No other production class names the namespace of the
  database engine, so a change of the engine changes that class and the migrations.
- The schema changes only through committed migrations. `EnsureCreated` is never used. The files in `Migrations/`
  are committed as EF Core scaffolds them, under the rules for
  [generated code](../../../docs/code-style.md#generated-code).
- The migrations are applied at every start of the host, in every environment, before the first request. A start
  that cannot migrate fails.
- A class that reads or writes data takes the factory of the context and makes a short-lived context for each
  call.
- `PackageReferenceTests` enforces two of these rules: EF Core packages stay inside DAL, and the provider's
  namespace is named in `DatabaseProvider` only. The test host factory of the integration tests is the one other
  file that names that namespace.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
