# 0003 Database tests run on SQLite

Status: Accepted, 2026-12-30

## Context

[0002 Tests are integration tests](0002-tests-are-integration-tests.md) planned the database harness before
anything stored data: a real PostgreSQL in a container, one database per test class, and Docker on every machine
that runs the tests. The testing doc described that harness in a section "When persistence arrives".

The build order of the product has changed since. The product runs on SQLite through EF Core until Phase 33 of
the roadmap, the phase that brings PostgreSQL and Docker. Phases 1 to 32 are built and proved on a local run that
needs no Docker, no container and no database server, on a developer's machine and in CI. The development machine
has no Docker.

Persistence arrived with the first route: `GET /api/service-status` reads the database through EF Core. The
integration tests therefore need a database now, and the harness that record 0002 planned cannot be built.

## Decision

The integration tests that need a database run on SQLite files through EF Core, the engine and the provider that
the product itself runs on until Phase 33.

- Each test host gets its own new database file. `ResumeApiFactory` makes one temp folder per factory and gives
  every host it builds a new file name in that folder, through the setting `Database:Path`.
- The host makes and migrates its file itself at its start, with the committed migration chain, exactly as the
  product does. No test makes the schema another way.
- When the factory is disposed, it closes the pooled connections of the database driver and deletes its folder.
  A test that removes or replaces the file of its host closes the pooled connections first.
- There is no in-memory database: neither the in-memory provider of EF Core nor an in-memory SQLite database. A
  test meets the same file-based engine that the product runs on.
- There is no shared file: a test never uses the file of another host, and never the database of a developer's
  local run. A test that proves where the file is made, or that it cannot be made, gives the path itself and owns
  that place.
- There is no container and no database server. No backend test needs Docker.
- No code depends on a behaviour that only SQLite has: no column type, no function and no annotation of one
  database. Data access goes through EF Core queries and the migration chain, and raw SQL through EF Core is
  banned API; [code architecture](../code-architecture.md#dependency-rules) states that rule.

This record replaces three texts: the paragraph of the Decision of record 0002 about PostgreSQL in a container,
the consequence of record 0002 about Docker, and the section "When persistence arrives" of the testing doc, which
is now [Database tests](../testing.md#database-tests). The rest of record 0002 stands.

The tests move to PostgreSQL in Phase 33. That phase writes the record that replaces this one.

## Consequences

- The backend tests run on any machine that has the .NET SDK, and in CI, with nothing to install or start.
- Test classes stay independent and run in parallel, because no two hosts share a file.
- A test never reuses a file, so the lock row that an interrupted migration can leave in a SQLite file never
  blocks a later run.
- Closing the pooled connections is not scoped to one file: it closes the idle pooled connections of every host
  in the test process, and a host opens a new connection on its next call.
- What SQLite cannot show is an accepted gap until Phase 33. No test proves these points before then:
  - Two writers at the same moment. SQLite lets one connection write at a time and makes a second one wait, and
    the tests share no file. How the product behaves under concurrent writes, locks and isolation levels on
    PostgreSQL is not tested.
  - How PostgreSQL compares text. SQLite compares text by its bytes unless told otherwise; PostgreSQL uses the
    collation of the database. Sort order, case and uniqueness of text can differ.
  - The date and number types of PostgreSQL: how it stores, rounds and compares times and decimal numbers.
  - The types SQLite cannot order or compare in SQL: `DateTimeOffset`, `TimeSpan` and `ulong`. A `decimal` works
    only through functions that EF Core registers. A query that sorts or filters by such a value in the database
    cannot be tested as PostgreSQL would run it.
  - Schemas and sequences. The SQLite provider supports neither, nor concurrency tokens that the database
    generates. Nothing about them is tested, and no code depends on their presence or absence.
  - Roles and privileges. SQLite has none, so no test fails on a privilege that the application's database role
    lacks, as the replaced harness planned.
  - The migration chain. The committed chain is written for SQLite, and Phase 33 replaces the whole chain with a
    new one for PostgreSQL. No migration that these tests apply ever runs on PostgreSQL, so the tests prove
    nothing about the PostgreSQL migrations.
- A defect that shows only on PostgreSQL is found late, in Phase 33, when the whole test suite first runs on
  PostgreSQL. The gaps above are the list to check then.
- The rule against behaviour that only SQLite has is what keeps the move a change of the provider and of the
  migration chain. The compiler enforces the ban on raw SQL; the rest of the rule is a review item until then.
