---
phase: 04-library-core
part: backend-core
reviewed: 2027-01-01
head: 924ed09
status: issues_found
counts: { critical: 0, warning: 1, info: 7 }
---

# Phase 4, server core: review

Read-only review of the domain, the data layer, the use cases, the change limit, the build lists and their tests.
Nothing was built or run: every statement comes from reading the code. What could not be proved that way is marked.

Paths are relative to `src/backend/resume-constructor-core/`. Project names are shortened: `DAL` is
`ResumeConstructor.Core.DAL`, `Domain` is `ResumeConstructor.Core.Domain`, `IntegrationTests` is
`ResumeConstructor.Core.IntegrationTests`.

## Critical

None.

## Warning

### W-01: The state before a change is proved for a job only

- **File:** `IntegrationTests/Library/ChangeLogTests.cs:71`, `:120`, `:236`; the code is
  `DAL/ChangeLog/ChangeCapture.cs:113-115`.
- **What is missing:** the state before comes from another path than the state after: `OriginalValues.ToObject()`
  instead of the entity. The content of that state is asserted only for a job (company, version, position).
  `Change_DeleteAJob_RecordsEverythingUnderIt` asserts for roles and bullets only that `Before` is not null.
  `State_EveryKind_HoldsEveryStoredField` compares every column, but of `After` and of new rows only.
- **Sequence:** a later change makes the original of a bullet text or of a role date wrong, for example a mapping
  whose value is changed in place, so that the original and the current value are one object. An edit of a bullet then
  stores the new text as the state before. Every test stays green, the old wording is lost for good, and undo in
  Phase 6 restores the wrong text.
- **Why it is not only a later matter:** the decisions ask for "a test over every changing route of the library that
  finds exactly one change set with the right states". Plan 23 (line 154) checks the action code and the revision, not
  the states, and plans 14 and 16 name no state before. So no plan owns this proof today.
- **Today's code:** no wrong state was found by reading. This is a missing proof, not a known fault.
- **Smallest fix:** extend `State_EveryKind_HoldsEveryStoredField`: after the fill, keep the columns of every row, edit
  one row of each kind (profile, contact, job, role, bullet), and compare `Before` with the kept columns. Do the same
  for the entries of the deletion.

## Info

### I-01: The revision can be raised without a record

- **File:** `DAL/ChangeLog/ChangeCapture.cs:35-39` and `:85-95`.
- **What goes wrong:** a save whose only change is the counter returns early, so the raised revision is stored and no
  change set has its number. `OwnedSaveTests.SaveChanges_RevisionRaisedMeanwhile_IsRefused`
  (`IntegrationTests/Persistence/OwnedSaveTests.cs:280`) does exactly that, with success for the first save. Code that
  raises the counter and also changes an item raises it twice and leaves a gap. A counter row marked as deleted is not
  refused either. Record 0009 promises an order without a gap.
- **Reach:** no product code raises or deletes a counter outside the capture today.
- **Smallest fix:** before the early return, refuse a `LibraryCounter` that is deleted, or whose `Revision` differs from
  its original value, and let that test raise the counter through a real change.

### I-02: A raw database connection passes the filter, the check and the log, and the build allows it

- **File:** `build/BannedSymbols.txt:40-54`, `build/BannedSymbols.Isolation.txt`.
- **What goes wrong:** the lists ban the methods that take SQL text and the two ways that record 0008 names.
  `RelationalDatabaseFacadeExtensions.GetDbConnection` is on neither list. A later query written with
  `context.Database.GetDbConnection().CreateCommand()` compiles and reads the rows of every account. `RawSqlBanTests`
  cannot find it, because the method takes no SQL text. The backend index says that the ways around the filter and the
  check "do not compile", which is then not true.
- **Reach:** nothing in the repository calls it today.
- **Smallest fix:** add the method to `BannedSymbols.txt` and to the names that the ban test expects.

### I-03: The exemptions of the bulk writes cover whole methods, and nothing counts them

- **File:** `DAL/Accounts/AccountMailQueue.cs:89`, `DAL/Accounts/AccountRestartStore.cs:226`, `:245`,
  `DAL/Outbox/OutboxStore.cs:48`, `:72`, `:98`, `:112`, `:135`.
- **What goes wrong:** each exemption switches off `RS0030` for its method, so a lifted filter or a bulk write on
  another table, added inside one of these methods, compiles. A ninth exemption on a library table also compiles. The
  build document says there are eight and that a library table gets none, and no test holds that.
- **Smallest fix:** a test that lists the methods of DAL with this exemption and compares them with the eight names.

### I-04: Every failed save is tried five times at once, also one that cannot succeed

- **File:** `DAL/Library/LibraryStore.cs:52-66`, `:73`.
- **What goes wrong:** the catch takes every `DbUpdateException`. A full disk or a broken constraint is tried five
  times without a wait, and the log says each time that the save was beaten by another one, which misleads whoever
  reads it. In the other direction, six or more changes of one library at the same moment can beat one of them five
  times, and it ends as an exception, a 500 once routes exist. The change limit of 600 in ten minutes allows that, but
  one person will hardly cause it.
- **Smallest fix:** retry only a `DbUpdateConcurrencyException` and the conflict of the first counter row, and log
  other failures as what they are. When the tries are used up, decide on an answer that says "try again".

### I-05: "Exactly one e-mail address" holds only for the written form of a `mailto:` link

- **File:** `Domain/Text/LinkAddress.cs:29-34`, `:91-101`.
- **What goes wrong:** by reading, `mailto:one%40example.test,two@example.test` passes, because the part before the
  only `@` is not decoded. A mail program decodes it and may address two people. `mailto:a@example.test?bcc=b@example.test`
  passes too, since everything after `?` is free. The user writes the link into their own library, so this is no way
  into another account. It matters when outputs print these links for readers who trust them. No test covers either case.
  How a given mail program acts was not tried.
- **Smallest fix:** refuse `%` in the address part, and either allow only `subject` and `body` after the `?` or say in
  the comment that other recipients may follow there.

### I-06: A text of invisible signs counts as filled

- **File:** `Domain/Text/SingleLineText.cs:18-40`, `:48-72`.
- **What goes wrong:** the zero-width space (U+200B) and the signs that turn the writing direction (U+202E and its
  kin) are neither white space nor control characters for .NET. A name, a company or a bullet made of U+200B alone
  passes "required" and shows as empty. A direction sign inside a name or a shown link address turns the text after it.
  The decisions ask only for control characters, U+0000 and half surrogates to be refused, so the code does what was
  decided. U+200D must stay allowed: joined emoji need it, and a test holds that.
- **Smallest fix:** treat a text without any visible sign as empty. Whether direction signs are refused in link
  addresses is a decision for the outputs (PDF and DOCX).

### I-07: PostgreSQL: some conflicts will not arrive as the exception that is retried

- **File:** `DAL/Library/LibraryStore.cs:62`, `:34-43`.
- **What would change in Phase 33:**
  - SQLite has one writer at a time. On PostgreSQL two saves can wait for each other, and one is ended by the database.
    To my knowledge the provider reports such passing faults as an `InvalidOperationException` around the cause, not as
    a `DbUpdateException`, unless a retrying strategy is set. Then the loop does not retry. Not proved here, because the
    provider is not in the repository.
  - A connection lost during the commit gives an error although the change may be stored. The next try of the user is
    then refused by the version for an edit, but an add makes a second item.
  - A read loads the account, the profile and the items in separate statements, so it can show a mix of two moments.
    Nothing is saved from it, and a save with an old version is refused.
- **Smallest fix:** none now. Put the first point into the Phase 33 plan, with a test of two saves that wait for each
  other.

## Needs the owner

Nothing. W-01 needs a place: plan 23 or a small addition to `ChangeLogTests`.

## Checked and found right

**Isolation**

- The owner filter reads the owner from the context instance, and two owners on one shared model are proved. A context
  without an owner reads nothing and saves nothing owned. `OwnedContexts` is the one opener with an owner, and
  `LibraryStore` its only user. Contexts opened without one serve the e-mail queue, the migration, the status and the
  accounts.
- `OwnerCheck` compares the current and the original owner of new, changed and deleted rows, on both forms of saving.
- Every key and foreign key of the migration between owned rows carries the owner. Between owned rows nothing cascades;
  the account does, and its deletion is proved with a full library.
- `OwnedModelCheck` finds a missing column, filter, key part or delete rule and a kind without a state writer, and its
  bad samples prove that it does.
- No product code uses a lifted filter, raw SQL, a raw connection or a bulk write on a library table.

**Change log**

- The record is made in the same save as the change. A failed write of the log stores nothing, and a context whose save
  failed cannot save again.
- The counter is read before the items, and a save between the two reads is proved to be noticed.
- Each retry uses a new context, fresh rows and the same ids. The version the user saw is judged again on the fresh
  state, so nothing is recorded twice and no update is lost. Two first changes end in a key conflict and a retry.
- Equal values write nothing. A recorded change without an action throws. Rows of the log cannot be added, changed or
  deleted by other code.

**Order, limits, deletion**

- Two adds at the same moment cannot pass the limits of 200 and 2000, because the counter refuses the second save.
  Adding a job asks for room for two items.
- An order with an unknown, missing or doubled id is refused. Gaps and equal positions are harmless and are repaired by
  the next order. Sorting is done in memory by position and id, so it depends on no database.
- A deletion takes everything below with one moment, and the last role of a job stays.

**Values**

- `javascript:`, `data:`, user names, backslashes, white space, control characters, missing hosts and half surrogates
  are refused, in the written cases and their mixed forms. There is no regular expression in the rules, every loop is
  linear, and the length is checked before an address is parsed.
- The stored form of a text stays the same when it is checked again. Dates accept only `YYYY` and `YYYY-MM` from 1900
  to 2100, and a year is compared with a month as decided.
- Values are checked before the library id and before any lookup, so a refusal tells nothing about another account.

**Change limit**

- It runs after authentication, counts per account and for the whole host, and its settings are checked at the start.
  Requests without an account are not counted together.

**Tests**

- The store in memory and the real store are compared call by call. The two answers that run leaves out, a full list
  and a full library, are proved on the real store by `ChangeLogTests`.

**Left to their plans:** the registration of the use cases and its comment (13), the log level of two EF Core events
(16), documents that lag behind (21). For plan 16: the rules expect a run with a text, and a null one would end as a
null reference. The JSON settings of the host refuse null where a type does not allow it, so `text` of
`TextRunRequestDto` has to be declared without null, with a test of `{"text":null}`.

## Fixes

- **W-01:** fixed in `1bd4e8e`. The state before an edit and before a deletion is compared with the stored row, in every
  column, for every kind.
- **I-01:** fixed in `3f42cf6`. A save whose counter was raised, lowered or deleted by hand throws.
- **I-02:** fixed in `a38a51b`. `GetDbConnection` and `SetDbConnection` are banned, and so are `CreateDbCommand` and
  `GetDbTransaction`, which lead to the same connection.
- **I-03:** fixed in `82f4767`. `BulkWriteExemptionTests` names the eight methods.
- **I-04:** fixed in `e220b55`. Only a beaten save is tried again. A beaten save mostly shows as the taken number of its
  change and not as a concurrency conflict, because EF Core writes the change before the counter, so that counts as
  beaten too. What a user is told when five tries are used up is not decided.
- **I-05:** fixed in `d2a80c9`, on both sides. A `?` with nothing after it is refused.
- **I-06:** left. The decision is that a text of invisible signs counts as filled; it harms only the one who typed it.
- **I-07:** left. It is about PostgreSQL and belongs to Phase 33.
