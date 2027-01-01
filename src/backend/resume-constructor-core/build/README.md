# Backend build policy files

These files are inputs of the compiler, not notes. [Directory.Build.targets](../Directory.Build.targets) attaches
them to the projects they apply to, and the banned-API analyzer reports each use as `RS0030`.

| File | Applies to | What it bans |
|------|------------|--------------|
| [BannedSymbols.txt](BannedSymbols.txt) | Every project | Reading the current time from `DateTime` or `DateTimeOffset`, `Console`, `Thread.Sleep`, blocking on a task, constructing `HttpClient`, raw SQL through EF Core or through the connection under it, and creating the schema without migrations |
| [BannedSymbols.Layers.txt](BannedSymbols.Layers.txt) | Every production project other than CompositionRoot | Resolving services from `IServiceProvider`, a scope or `ActivatorUtilities`, and building a service provider |
| [BannedSymbols.Isolation.txt](BannedSymbols.Isolation.txt) | Every production project, CompositionRoot included | Lifting a query filter of EF Core, and the bulk writes of EF Core |
| [BannedSymbols.Tests.txt](BannedSymbols.Tests.txt) | Test projects | `Xunit.Assert`, constructing a plain `WebApplicationFactory`, and using a `TestServer` directly |

Test projects get the first list as well, so a test reads time and waits the same way production code does. The
one exemption is the entry point that xUnit v3 generates into `obj/`, which blocks on the runner's task; it is
scoped in [.editorconfig](../.editorconfig).

The layer list also stops two patterns that are sometimes needed: a registration with a factory delegate that
resolves its arguments, and a hosted service that opens a scope for each unit of work. A registration with a
factory delegate belongs in CompositionRoot. A hosted service records an exemption at the lines that open the scope
and resolve from it, as [code style](../../docs/code-style.md#exemptions) describes.

## The EF Core entries

Data access goes through EF Core queries and committed migrations only. The first list therefore holds
twenty-one EF Core entries:

- the raw SQL method of the migration builder, `MigrationBuilder.Sql`;
- every method that sends SQL text as a command or a query: the `ExecuteSql…` and `SqlQuery…` methods of the
  database facade, and the `FromSql…` methods of a set;
- the methods that lead to the raw objects of the database driver, which run any SQL text: `GetDbConnection` and
  `SetDbConnection` of the database facade, `CreateDbCommand` of a query, and `GetDbTransaction` of a transaction,
  which names its connection;
- the two members that create the schema from the model without the migration chain, `EnsureCreated` and
  `EnsureCreatedAsync` of the database facade.

A raw command reads and writes past the query filters, the check of the owner and the change log, so these entries
also guard what [the isolation](#the-ways-around-the-isolation) guards. They all sit in the list of every project,
because no test needs one, and because an entry for a type that a project does not reference is ignored there. Only
DAL references EF Core, and the integration tests see it through DAL.

An entry that names no member bans nothing and breaks no build. `RawSqlBanTests` in the integration tests
therefore reads this list, which the build copies beside the test assembly, and fails in two cases: an EF Core
entry is not the documentation id of a method that exists, with its whole parameter list; or a public method that
takes SQL text, leads to a raw object of the driver or creates the schema, on one of the EF Core types the list
names, is not in the list. The second case is how a new overload of a later EF Core version is found.

## The ways around the isolation

The list of the isolation holds six more EF Core entries. They close the two ways to pass by what keeps the data of one
account from another, which
[decision record 0008](../../docs/decisions/0008-user-data-belongs-to-one-account.md) states:

- both forms of `IgnoreQueryFilters`, because a query that lifts a filter reads the rows of every account;
- the bulk writes `ExecuteUpdate`, `ExecuteUpdateAsync`, `ExecuteDelete` and `ExecuteDeleteAsync`, because they
  write without the save of the context, which checks the owner of each row and writes the change log.

The eight bulk writes of the e-mail queue and of the account stores each carry a recorded exemption that names
the table they write. None of these tables holds data of a library, and a table that does gets no exemption. An
exemption covers its whole method, so `BulkWriteExemptionTests` in the architecture tests names the eight methods and
fails on a ninth and on one that is gone.

Test projects keep both groups: a test looks at the rows of every account, and sets up a case with a bulk write.
The list is a file of its own, because it also applies to CompositionRoot, which the layer list leaves out.

`IsolationBanTests` in the integration tests proves these entries as `RawSqlBanTests` proves the first list: the
list holds six EF Core entries, each is the documentation id of a method that exists, and no public EF Core
method with one of the five names is left out.

## Changing a list

To ban another API, add a line to the list whose scope fits. A documentation id that names no member is ignored
without a warning, so prove a new entry once with a scratch call that must fail the build with `RS0030`. Do not
remove a line to make a build pass: change the code, or record an exemption at the site as
[code style](../../docs/code-style.md#exemptions) describes.
