# 0002 Tests are integration tests

Status: Accepted, 2026-12-24

Note, 2026-12-30: [0003 Database tests run on SQLite](0003-database-tests-run-on-sqlite.md) replaces two parts of
this record: the paragraph of the Decision about PostgreSQL in a container, and the last consequence, about
Docker. The section of the testing doc that the paragraph links to is now
[Database tests](../testing.md#database-tests). The rest of this record stands, and its text is left as it was
written.

## Context

Tests of single classes with mocked collaborators pass while the product is broken at the seams: the wrong JSON
setting, a missing registration, a middleware in the wrong order. They also tie the tests to the internal shape of
the code, so a refactoring that changes no behaviour breaks them. LangProj tests its backend through the real host
instead, and that structure has held up there.

## Decision

Product behaviour is tested by integration tests that run the real host in process through one factory type,
`ResumeApiFactory`. There is no unit test project for product code. The tests are grouped by feature, named
`Method_State_Expected` and assert with Shouldly. Their run carries the coverage gate of 90% of lines and 80% of
branches.

Rules about structure, which no request can show, are tested separately by the architecture tests. The analyzers
are a reusable package and keep their own in-memory tests.

When persistence arrives, the integration tests use a real PostgreSQL in a container with one database per test
class; [testing](../testing.md#when-persistence-arrives) describes that harness.

## Consequences

- A test fails only when behaviour that a client can observe changes, or when a structure rule is broken.
- Tests are slower than isolated unit tests. Keeping the host in process and, later, cloning databases from a
  template keeps the run short.
- Code that is hard to reach through the host is a signal to check the design first; testing it directly in the
  integration test project is allowed.
- The database harness, once it is built, needs Docker on the machine that runs the tests.
