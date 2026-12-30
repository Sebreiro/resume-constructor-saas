# Backend build policy files

These files are inputs of the compiler, not notes. [Directory.Build.targets](../Directory.Build.targets) attaches
them to the projects they apply to, and the banned-API analyzer reports each use as `RS0030`.

| File | Applies to | What it bans |
|------|------------|--------------|
| [BannedSymbols.txt](BannedSymbols.txt) | Every project | Reading the current time from `DateTime` or `DateTimeOffset`, `Console`, `Thread.Sleep`, blocking on a task, constructing `HttpClient`, raw SQL through EF Core, and creating the schema without migrations |
| [BannedSymbols.Layers.txt](BannedSymbols.Layers.txt) | Every production project other than CompositionRoot | Resolving services from `IServiceProvider`, a scope or `ActivatorUtilities`, and building a service provider |
| [BannedSymbols.Tests.txt](BannedSymbols.Tests.txt) | Test projects | `Xunit.Assert`, constructing a plain `WebApplicationFactory`, and using a `TestServer` directly |

Test projects get the first list as well, so a test reads time and waits the same way production code does. The
one exemption is the entry point that xUnit v3 generates into `obj/`, which blocks on the runner's task; it is
scoped in [.editorconfig](../.editorconfig).

The layer list also stops two patterns that are sometimes needed: a registration with a factory delegate that
resolves its arguments, and a hosted service that opens a scope for each unit of work. A registration with a
factory delegate belongs in CompositionRoot. A hosted service records an exemption at the lines that open the scope
and resolve from it, as [code style](../../docs/code-style.md#exemptions) describes.

## The EF Core entries

Data access goes through EF Core queries and committed migrations only. The first list therefore holds seventeen
EF Core entries:

- the raw SQL method of the migration builder, `MigrationBuilder.Sql`;
- every method that sends SQL text as a command or a query: the `ExecuteSql…` and `SqlQuery…` methods of the
  database facade, and the `FromSql…` methods of a set;
- the two members that create the schema from the model without the migration chain, `EnsureCreated` and
  `EnsureCreatedAsync` of the database facade.

They sit in the list of every project, because an entry for a type that a project does not reference is ignored
there. Only DAL references EF Core, and the integration tests see it through DAL.

An entry that names no member bans nothing and breaks no build. `RawSqlBanTests` in the integration tests
therefore reads this list, which the build copies beside the test assembly, and fails in two cases: an EF Core
entry is not the documentation id of a method that exists, with its whole parameter list; or a public method that
takes SQL text or creates the schema, on one of the EF Core types the list names, is not in the list. The second
case is how a new overload of a later EF Core version is found.

## Changing a list

To ban another API, add a line to the list whose scope fits. A documentation id that names no member is ignored
without a warning, so prove a new entry once with a scratch call that must fail the build with `RS0030`. Do not
remove a line to make a build pass: change the code, or record an exemption at the site as
[code style](../../docs/code-style.md#exemptions) describes.
