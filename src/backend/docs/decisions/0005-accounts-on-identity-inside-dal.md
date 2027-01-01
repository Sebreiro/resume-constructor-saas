# 0005 Accounts on Identity inside DAL

Status: Accepted, 2026-12-30

Amended by [0007 Google sign-in through an identity port](0007-google-sign-in-through-an-identity-port.md): the
two sentences that say the table of external logins is not in the model, and that its methods of the user manager
fail, hold only until Phase 3. From Phase 3 on the table is in the model as `account_login`, and those methods
work.

## Context

The product needs accounts: sign-up with an e-mail address and a password, sign-in, a session, a link that
verifies the address and a link that resets the password. Storing passwords, counting failed sign-ins and making
link tokens are easy to get wrong, so they are not written by hand. ASP.NET Core Identity does all three, and its
stores are built on EF Core.

That raises questions the [layer graph](0001-layer-graph.md) does not answer:

- Only DAL may reference an EF Core package, and the schema has one migration chain. Identity's stores need an
  EF Core context.
- An entity has private setters and a constructor that takes every required value. Identity's user type has
  public setters, because its user manager and stores write them.
- Time is read from an injected `TimeProvider`. Identity counts the lifetime of a link token and the time of a
  lockout on the system clock, and gives no way to inject another one.
- Identity brings parts the product does not want: a ready-made group of endpoints, a sign-in manager with cookie
  schemes of its own, and roles.

One shape that was looked at was a project `Integration.Identity` with a context of its own.

## Decision

Accounts are built on ASP.NET Core Identity, and Identity lives inside DAL.

- **Where Identity sits.** Identity's user manager and its EF Core stores are registered by
  `DalRegistration.AddDal` and are used only by classes of DAL. The other layers reach an account through ports
  of `DAL.Abstractions`, and those ports name no type of Identity and no type of EF Core: they speak DTOs.
  Application holds the use cases and their rules; API holds the cookie and the endpoints.
- **One context, one chain.** The account is part of `ResumeDbContext` and of the one migration chain. A project
  `Integration.Identity` with its own context is not taken: it would put an EF Core package outside DAL and add
  a second migration chain, and one transaction could no longer hold an account together with the rows that
  belong to it.
- **What of Identity is used.** The core services with the EF Core stores, and later the token providers for the
  two links. Not used: Identity's endpoint group, its sign-in manager, its cookie schemes and its roles. The
  product writes its own endpoints.
- **The entity exemption.** The account entity `Account` derives from Identity's user type and so has public
  setters. It is the one exemption of the entity rule in the
  [type rules](../code-architecture.md#type-rules). It is `internal` to DAL, so no other layer can write those
  setters. The members the product adds to it follow the rule, and so does every other entity.
- **No Domain project yet.** The account is an Identity type inside DAL, the other entities of the account
  features are internal to DAL, and the ports speak DTOs. So nothing would live in a Domain project today. It is
  created with the first domain type. Phase 4 created it, as this point foresaw, with the rules of the library's
  texts and dates and the rule of an e-mail address; the account itself stays inside DAL.
- **The id.** The id of an account is a `Guid`. The application makes it as a version 7 value from the injected
  `TimeProvider`, so ids sort by the time they were made on any database.
- **The session.** The session is plain ASP.NET Core cookie authentication, issued by API after Application has
  confirmed the password. The principal holds the account id and the account's security stamp. API checks the
  stamp against the stored one through an Application port, at an interval from configuration, so a password
  reset ends every other session.
- **The keys.** The keys of ASP.NET Core Data Protection protect the session cookie and the link tokens. They are
  stored in the database, through the key store that is built on EF Core, with a fixed application name. A
  restart, another machine and a later container therefore keep sessions and open links valid. On the local run
  the keys are not encrypted at rest.
- **The clock exception.** The lifetimes of the two links and the time of a lockout are counted by Identity on
  the system clock, inside DAL. This is a recorded exception of the time rule. Product code still reads the time
  from the injected `TimeProvider`. Each of those lengths is a setting, and a test of one sets a short length and
  waits in real time.

The account table leaves out the phone and second-factor members of Identity's user type: the product has no use
for them yet, and a later migration can add the columns.

## Consequences

- The rule "only DAL references an EF Core package" holds, and now covers every package whose name contains
  `EntityFrameworkCore`, so the Identity stores and the key store cannot be referenced elsewhere.
  `PackageReferenceTests` enforces it. The packages are named in the
  [DAL document](../../resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md).
- No test stops a type of Identity from being named above DAL. API and Application can reach Identity's core
  types through the framework reference, so this is a review item.
- The stored account table, the password hashes and every link token come from Identity. Leaving the library
  later means moving that data and ending every open session and link.
- Identity's stores take a scoped context, so a class of DAL that uses the user manager is scoped, and a use case
  that calls it is scoped too.
- The methods of the user manager that read claims, external logins, roles or stored user tokens fail, because
  those tables are not in the model. A later feature that needs one of them adds the table with a migration.
  Amended by [record 0007](0007-google-sign-in-through-an-identity-port.md): from Phase 3 on the table of
  external logins is in the model, and its methods work.
- Tests of a link lifetime or of a lockout cannot move a test clock. They wait in real time, with lengths of a
  second or two from settings.
- A warning at the start of a host with a new database says that the keys are stored without encryption. It is
  expected on the local run.
- Later phases build on this record. Phase 3 adds Google sign-in on Identity's external-login store, with its
  table in the same chain; amended by [record 0007](0007-google-sign-in-through-an-identity-port.md), which
  records that table and the rule that decides which account a Google sign-in opens. Phase 4 gives every stored item an owner column that holds the account id. Phase 33
  writes the migration chain again for PostgreSQL, as
  [0003 Database tests run on SQLite](0003-database-tests-run-on-sqlite.md) states, and decides how the keys are
  encrypted at rest on the production host.
