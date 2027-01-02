---
phase: 05-library-sections
part: backend
reviewed: 2027-01-02
head: 2726ada
status: issues_found
counts: { critical: 0, warning: 2, info: 3 }
---

# Phase 5, backend: code review

Scope: `src/backend` in `git diff origin/main...2726ada`, and `src/frontend/user-app/contract/api.json` as what the
routes promise. Nothing under `.github` changed in this phase.

Everything here comes from reading the code. No build, test or program was run. What could not be proved that way is
marked **not run**.

The nine kinds, their use cases, their 36 routes and their isolation hold. Both warnings are about the same event: the
database or the build goes back to the version before this phase while an account already has an item of a new kind.

Paths below start at `src/backend/resume-constructor-core/`.

## Critical

None.

## Warnings

### WR-01: The way down of the migration leaves rows that neither build can read

**File:** `ResumeConstructor.Core.DAL/Migrations/20270102010609_LibrarySections.cs:206` (`Down`)

**What goes wrong:** `Down` drops the 28 columns and nothing else. Rows of the kinds 5 to 13 stay in `library_item`.

1. An account stores a summary.
2. The database goes down to `20270101110349_Library`. The row stays, with `kind` 5 and without its text.
3. The build before this phase reads the library of the account. `LibraryStore.LoadAsync` loads every item at once
   (`Set<LibraryItem>().ToArrayAsync`) and meets a `kind` that its model does not know. The read fails, and so does
   every change, because each change loads the library first. Contacts and jobs of the account are out of reach too.
4. The database goes up again. The columns come back empty. A summary then has no text and a spoken language has no
   level, although the model requires both, so the read fails in this build as well.

The values of the new columns are lost by any way down, which is expected. That the older items of the account become
unreadable is not. The failures in steps 3 and 4 follow from the code and from how EF Core reads a discriminator and a
required value. **Not run.** For a level of 0 the failure is proved by
`LibraryReadTests.GetLibrary_StoredLevelWithoutAName_StopsTheAnswer`.

**Missing proof:** `MigrationChainTests.Migrate_LibraryStoredBeforeTheSections_KeepsEveryRowAndKey`
(`ResumeConstructor.Core.IntegrationTests/Persistence/MigrationChainTests.cs:94`) goes down at line 118 while only the
first four kinds are stored. It adds a skill at line 127, after the last way up. `Migrate_DownAndUpAgain_RoundTrips`
runs on a database without a library.

**Reach:** no product code calls `Down`; `DatabaseMigrator` only goes up. It needs a person who runs the command.

**Smallest fix:** delete the rows of the new kinds at the start of `Down`, children before parents, because an item
names its parent by a key that deletes nothing by itself:

```csharp
foreach (int kind in new[] { 7, 13, 5, 6, 8, 9, 10, 11, 12 })
{
    migrationBuilder.DeleteData(
        table: "library_item",
        keyColumn: "kind",
        keyColumnType: "INTEGER",
        keyValue: kind);
}
```

Then store one item of a new kind in the migration test before the way down, and expect that the older rows are read
after it. Raw SQL is banned in a migration; `DeleteData` is not on the banned list. Record 0004 allows a change by hand
in the body of `Down` only where EF Core documents it. The snippet is **not run**.

### WR-02: A build from before this phase calls a newer database healthy and then fails for some accounts

**File:** `ResumeConstructor.Core.DAL/Persistence/DatabaseStatusReader.cs:43-51`

**What goes wrong:** the check asks only whether a migration of the build is missing in the database. It never asks
whether the database holds a migration that the build does not know. The check is older than this phase, but this is the
first migration after which an older build cannot read what the newer one stored.

1. This build runs, and an account stores a skill group.
2. The build before this phase is started again on the same database file.
3. None of its migrations is missing, so it starts, `GET /api/service-status` answers `Ready`, and the health check
   passes.
4. `GET /api/library` and every library change of that account answer 500. Accounts without an item of a new kind work,
   so the fault looks like a fault of one user.

Nothing is written and nothing is lost: the newer build reads everything again. Step 4 is **not run**; it is the same
unknown `kind` as in WR-01.

The build before this phase cannot be changed any more. The fix protects the next step back, from a later phase to this
one.

**Smallest fix:** in `IsReadyAsync`, compare `GetAppliedMigrationsAsync` with `GetMigrations`. When the database holds
one that the build does not know, log it under an event id of its own and answer that the database is not ready. This
also stops a step back that would have been harmless, so the owner decides (see the end of this document). If the
answer is no, the step back belongs in the docs: take the newer build again, or delete the local database file.

## Info

### IN-01: No test adds a child while its group is being deleted

**File:** `ResumeConstructor.Core.IntegrationTests/Library/LibrarySaveTests.cs:202`

`Change_ParentGoneMeanwhile_ThrowsAtTheFirstTry` removes the row of the parent, which the product never does. The
product marks a group as deleted. No test covers this sequence: an add of a skill reads the library, another request
deletes the group, and then the add writes.

By reading, the answer is right. The deletion raises the revision of the library, so the add is beaten.
`LibraryStore.ChangeAsync` runs it again on fresh rows, where the group is filtered out, and the add ends in `NotFound`.
`Change_AnotherSaveChangedTheSameItem_AnswersVersionChanged` proves the same path for an edit. Without that second try
a skill would stand under a deleted group, where nobody sees it and it still counts for the limit.

**Fix:** one test with `BeforeWrite` that deletes the group, and an add of a skill that expects `NotFound` and no new
row.

### IN-02: Three checks of the new tests pass when the value is missing

**Files:** under `ResumeConstructor.Core.IntegrationTests/Library/`: `GroupProofs.cs:125`, `CreationMomentTests.cs:66`,
`SectionProofs.cs:57`

`body["id"]?.GetValue<Guid>().ShouldBe(…)` skips the check when the member is missing, because `?.` stops the whole
chain. In `GroupProofs` it is the check that the right group was deleted: an answer without an `id` would pass it. No
fault is hidden today. `SectionProofs.ShouldHold` demands `createdAt` and the version for every list, and
`LibraryReadTests` compare every `id`.

**Fix:** `body["id"].ShouldNotBeNull().GetValue<Guid>().ShouldBe(…)`, as the same files do elsewhere.

### IN-03: A comment of a test names only the older lists under an item

**File:** `ResumeConstructor.Core.IntegrationTests/Library/LibraryOrderTests.cs:266-267`

The comment says that only the roles and the bullets get an id of the same kind under another parent. The code does it
for every entry with `EmptyListOfTheSameKindOf`, so for the skills and the custom items too. The comment of
`LibraryItem.ParentId` has the same gap; the notes already give that one to plan 05-22.

**Fix:** "for a list under an item, one of the same kind under another parent".

## Questions of the builders, answered

**Can `LibraryChangeLimitTests` notice a missing row?** No, not alone, and it does not have to. It walks the rows of
`RouteSamples` that have an action, so a route without a row is not in its walk. Two other tests walk the routes that
the host maps and fail for such a route:

- `ChangeLogRouteTests.EveryChangingLibraryRoute_OfTheHost_IsARowWithAnAction` fails for a changing route of the
  library without a row or without an action. `Table_ChangingRouteWithoutAnAction_IsFound` proves that it can fail.
- `WrongUserTests.EveryRouteWithASession_OfTheHost_HasARowInTheTable` fails for any route with a session and no row.

Once the row exists, the limit is checked for it. The limit itself hangs on the one group in `LibraryEndpoints`, so a
route mapped there cannot miss it. No change is needed.

**What does a build older than this phase do with a database that holds the new kinds?** It starts and says it is
ready. It answers 500 for the library of each account that has an item of a new kind, and works for the others. It
loses nothing. See WR-02. The note to delete the local database file when going back is right for a local run.

**The other points marked for the code review** (focus after a save, the cases in WebKit, `optionalMember`, the
tolerance of a scroll, all buttons drawn by a save, a level that is newer than the app) are about the web app and
belong to the other parts. For the last one, the backend side is clear: the contract names exactly the seven levels,
and a stored level without a name stops the answer instead of being shown as another one.

## Checked and found right

**Domain**

- A child names the kind of its parent in its type, and `UserLibrary.Add` looks the parent up by that kind. A job, a
  group of the other kind, a deleted group and an id of nobody all answer `NotFound`, also in a full library.
- An order refuses an empty list, an id that stands twice and more than 200 ids with 400. It answers 404 for an id that
  is not in the list and 409 for a list that is not whole.
- Both dates may be missing, and one may stand alone. An end before its start is refused on the end, also for issued
  and expires. Years are compared when a month is missing. No date is made up.
- Blank optional values are stored as missing. Every edit compares every field and raises the version only for a real
  change.
- 200 items in a list and 2,000 in a library hold for the new kinds and for what stands under a group.

**Migration and mapping**

- `Up` adds 28 columns that may be empty and have no default, and nothing else. The test compares the schema and every
  stored row, with an edited and a deleted item, and the library takes new kinds afterwards.
- An item names its parent with the owner, so the database refuses a parent of another account.
  `OwnedSaveTests.SaveChanges_GroupOrSectionOfAnotherAccount_IsRefusedByTheDatabase` proves it for both new parents.

**Use cases and the change log**

- The deletion of a group marks the group and its children with one moment and writes one change with one entry for each.
- Every new kind has a state writer that writes all its columns. `ChangeLogTests` compare the state with the stored row
  for the edit, the deletion and the order of each new kind.
- A beaten save runs again on fresh rows.
- The in-memory store and the real one give the same answers for all nine kinds, with ids of another account as place,
  as item and in an order.

**Routes and contract**

- The contract has 54 library operations, of which 36 are new. Each new one declares 400, 401, 404, 409, 429 and 500.
  An add and an edit answer 200, and a deletion and an order 204, as in Phase 4. Every list of the library is required,
  and every item has `createdAt`.
- The schema of a request gives `level` the seven names and no `null`. The service also reads `null` and answers a field
  error, as the README of the contract says. It accepts more than the schema promises, which breaks no client.
- The bound of 24,576 bytes is proved where it matters: the greatest education entry, project and custom item are
  measured and then stored and read whole. The greatest project is over the old bound of 16,384. The greatest summary
  and certification are smaller and are stored whole too.
- `WrongUserTests` cover every id in an address and in a body for a second user. `GroupProofs` add the parents of other
  kinds, a deleted group and a foreign one, and expect one answer for all. An edit cannot move an item to another
  group.
- `LibraryOrderTests` fail for an order route without an entry in `LibraryLists`.

**Logs and problem answers**

- Problem answers hold codes, field paths and limits only.
- `LibrarySecretLogTests` send a stored and several refused bodies to every changing route at the level `Trace`, and
  again with a save that fails. The test fails for a route without a step, proves that it saw the log lines of the
  flow, and looks for more than 40 texts. Dates are left out for a reason that the docs name.

## For the owner

One decision, from WR-02: should a build refuse to call a database ready when a newer build has already changed it? Yes
makes a wrong step back visible at once. No keeps harmless steps back possible and needs a line in the docs.

## Fixes

The owner's question is decided: a build that finds a migration it does not know answers that it is not ready.

- **WR-01:** fixed in `5898b95`. `Down` deletes the items of the nine kinds first, children before parents. The change
  log stays whole: no key of it points at an item, and the older model reads it.
- **WR-02:** fixed in `ec2120f`. Such a database is not ready, and event 2006 names the migration. A start applies no
  migration to it, also none of its own that is missing, and the host still comes up and answers `NotReady`.
- **IN-01:** fixed in `140965d`, one test for a skill and one for an item of a custom section. The code was right.
- **IN-02:** fixed in `7da1af2`, the three checks and every other one of the test project that could hide a missing
  value. Two in `GroupedItemRuleTests` stay, because the line after each compares whether the value is missing.
- **IN-03:** fixed in `767cfd8`.
