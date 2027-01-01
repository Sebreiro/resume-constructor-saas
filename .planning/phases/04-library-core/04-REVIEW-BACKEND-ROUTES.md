---
phase: 04-library-core
part: backend-routes
reviewed: 2027-01-01
head: 59fd17e
status: issues_found
counts: { critical: 0, warning: 2, info: 8 }
---

# Phase 4, library routes: review

Read-only review of the HTTP layer of the library, of the changes under `src/backend/` since `924ed09`, of the
published contract and of the tests. Nothing was built or run: every statement comes from reading the code. What could
not be proved that way is marked.

Paths are relative to `src/backend/resume-constructor-core/`. Project names are shortened: `API` is
`ResumeConstructor.Core.API`, `DAL` is `ResumeConstructor.Core.DAL`, `Domain` is `ResumeConstructor.Core.Domain`,
`IntegrationTests` is `ResumeConstructor.Core.IntegrationTests`.

## Critical

None.

## Warning

### W-01: The limit of changes does not stop one account from filling the database

- **File:** `API/Protection/LibraryChangeCount.cs:35-38` (one permit for each request);
  `Domain/Library/LibraryList.cs:118`; `DAL/ChangeLog/ChangeCapture.cs:131`;
  `DAL/ChangeLog/BulletStateWriter.cs`.
- **What goes wrong:** the limit counts requests, but the size of what one request stores differs by a factor of some
  hundreds. An order records every item whose position changed, with its whole state before and after. The documents
  (`docs/code-architecture.md:284`, `docs/user-data.md:80`) and the "done" line of plan 13 say that no account can fill
  the database. That is not so.
- **Sequence:** a signed-in account adds 200 bullets of the greatest size to one role, which takes 200 permits once.
  Then it sends `PUT /api/library/roles/{roleId}/bullets/order` again and again, each time with the list reversed. The
  body is about 8 KB. Each call writes about 200 entries with two states each. A state of plain letters is about 4 KB,
  so one call stores about 1.6 MB, and 600 calls in ten minutes store about 1 GB. A text of signs that the JSON writer
  escapes, such as the apostrophe, takes six bytes a sign, so the worst case is nearly six times that. The rows stay
  until the account is deleted.
- **Not proved:** the numbers are calculated and not measured. Whether one host writes 600 such orders in ten minutes
  was not tried; it needs one in a second.
- **Smallest fix:** count what is recorded and not only the requests: a second window for each account that takes one
  permit for each entry of the change log, asked before the save. Counting the ids in the body of an order is simpler,
  but it would stop a person who moves one item of a long list step by step. The other way is to record a move with the
  two positions alone, which changes a decision ("a state holds every stored field"). If neither is done now, the two
  documents should say what the limit does and does not stop.

### W-02: No route test shows that a deleted job or role answers as an unknown one

- **File:** `IntegrationTests/Protection/WrongUserTests.cs:220`; `IntegrationTests/Library/JobTests.cs`;
  `IntegrationTests/Library/RoleTests.cs`.
- **What is missing:** the decision asks for one answer for an id that is unknown, deleted or foreign. The walk of
  `WrongUserTests` compares foreign with unknown on every route and never uses a deleted id. Deleted ids are proved one
  by one, for the edit and the deletion of a contact, for the four orders, and for an add under a deleted job or role.
  For `editJob`, `deleteJob`, `editRole` and `deleteRole` no route test, and no test of the use cases, sends the id of a
  deleted item; one test of the domain deletes a job twice within one loaded library, without the store. For `editBullet`
  and `deleteBullet` only the code is checked, and not that the answers are the same.
- **Sequence:** a later change, such as the undo of Phase 16 or a new kind in Phase 5, loads marked rows for one kind.
  `PUT /api/library/roles/{roleId}` of a deleted role then answers `409` or saves, and every test stays green. A new
  route is not forced to prove the case either.
- **Today's code:** no wrong answer was found. All routes look items up through `LibraryList.Find` in a list that the
  filter `deleted` and the constructor of `UserLibrary` keep free of marked items.
- **Smallest fix:** in the walk, add a third call for the rows that name an item: delete the items of the caller first,
  call with their ids, and compare `WithoutTheTraceId()` with the answer for an unknown id.

## Info

### I-01: A refused contact type reaches the log at `Debug`

- **File:** `API/Json/ExactStringEnumConverter.cs:71`; `IntegrationTests/Library/LibrarySecretLogTests.cs:186`,
  `:589`.
- **What goes wrong:** the converter puts the value that was sent into its message: `'...' is not a ContactType value`.
  A body such as `{"libraryId":"...","type":"a private text"}` cannot be read. To my knowledge the framework then writes
  its entry "Failed to read parameter" at `Debug` with that exception. This was not run. The decision says that no
  content reaches a log, at any level. The test does not find it: it leaves `type` out of its search as "a word of the
  contract", which is true only for an allowed value, and its body that cannot be read has no `type`.
- **Reach:** only a client that is not the app, or a broken one, and only with `Debug` switched on.
- **Smallest fix:** take the value out of the message, and give `Unbound` a `type` with the text that is then looked
  for.

### I-02: A mail link with a bare comma or semicolon still passes as "one person"

- **File:** `Domain/Text/LinkAddress.cs:111-112`, with the same rule in
  `src/frontend/user-app/src/shared/formatted-text/safe-link.ts`.
- **What goes wrong:** the fix of I-05 of the first review refuses `mailto:a%2Cb@example.test`, because the decoded
  comma separates two addresses. `mailto:a,b@example.test`, the same address written plainly, passes: it has one `@`, no
  `%` and a dot after the `@`. In a `mailto` link a bare comma is the separator, so a mail program may see `a` and
  `b@example.test`. The first has no domain, so it reaches somebody only where the program completes names from an
  address book. How a given program acts was not tried.
- **Smallest fix:** refuse `,` and `;` in the mailbox of a link, on both sides, with one row each in both tables of
  addresses.

### I-03: The two lowered events leave some failures without a line, and a document says otherwise

- **File:** `DAL/Persistence/DatabaseProvider.cs:28-29`; `DAL/Accounts/AccountLoginStore.cs:407`;
  `DAL/Accounts/AccountRestartStore.cs:164`; `DAL/Persistence/DatabaseStatusReader.cs:36-38`;
  `DAL/docs/README.md:195`.
- **What goes wrong:**
  - The two account stores catch every `DbUpdateException` of the first four tries, whatever its cause, and write
    nothing. Until this change EF Core wrote the cause at `Error`. Now a write that fails once, for example on a full
    disk, and works at the next try leaves no trace. When the fifth try ends as beaten, the exception that is thrown
    names only the conflict, and the cause of the earlier tries is lost. A failure that lasts through all five tries
    is still thrown and logged.
  - `DatabaseStatusReader` logs only an exception of its second question. `CanConnectAsync` catches its own errors, as
    its documentation says, and a file that is missing or cannot be opened then answers "not ready" with no line. So
    does a pending migration. That was so before, but the new summary of the class and the commit say that the reason
    is in the log.
  - The document of DAL says that `DatabaseStatusReader` is the one class that gives an error of the database to nobody.
    The two stores do so too.
- **Smallest fix:** one line for each beaten try of the account stores, as `LibrarySaveBeaten` is, with the type of the
  error; one line each for "cannot be opened" and "migrations are missing"; and the sentence of the document.

### I-04: The table of sample calls is compared with itself, not with the contract

- **File:** `IntegrationTests/Protection/WrongUserTests.cs:161`; `IntegrationTests/Protection/RouteSamples.cs`.
- **What goes wrong:** a new route without a row fails, which is right. But
  `EveryRowOfTheTable_ItsCall_CarriesExactlyTheNamedIds` looks for the ids in the body that the row itself makes. A
  later route with an optional id in its body, for example a target job for a move, whose author leaves that member out
  of the row, passes every walk, and the foreign id in that member is never tried.
- **Reach:** no route of today has such a member; every id of the eighteen operations is in its row.
- **Smallest fix:** read the published document in that test, and expect every member of the format `uuid` in the
  request schema of a route to be in the body of its row.

### I-05: `LibraryFull` is never answered by a route in a test

- **File:** `API/Library/LibraryAnswers.cs` (the arm for `LibraryOutcome.LibraryFull`).
- **What goes wrong:** the domain, the use case and the store are proved for a library of 2,000 items, and a route is
  proved for `ListFull` only. If the two arms were mixed up for `LibraryFull`, the user would be told that the list is
  full, and no test would fail.
- **Smallest fix:** one route test that fills 2,000 items with `LibraryFiller.ChangeAsync` and expects the code.

### I-06: After a lost answer, "Save" again makes a second item

- **File:** `API/Library/ContactEndpoints.cs`, `JobEndpoints.cs`, `RoleEndpoints.cs`, `BulletEndpoints.cs` (each
  `AddAsync`).
- **What goes wrong:** the save is stored, the connection drops before the answer arrives, and the form shows its
  general failure. The user presses "Save" again. The item now stands twice, because the server makes the id and the
  request has nothing that says it is the same one. An edit in the same case answers `409` `ItemChanged`, so the form
  says that another tab changed the item, although it was this save. Nothing is lost in either case, and both are
  visible.
- **Smallest fix:** none on the server now. The web app can load the library again after a request without an answer, so
  the user sees the stored item before trying again. This is a note for plans 17 to 19.

### I-07: A deletion takes what another tab added below, without a word

- **File:** `Domain/Library/UserLibrary.cs:207`.
- **What goes wrong:** the version of a job or a role is raised by its own fields only, as decided. Tab A shows a role
  with no bullets. Tab B adds ten bullets to it or rewrites them. Tab A deletes the role with version 1 and gets `204`.
  The confirmation in tab A said "0 bullets". The change log holds all ten, and no screen brings them back before
  Phase 16.
- **Smallest fix:** none that fits the decisions of this phase. If it matters, a deletion can carry the number of items
  the user saw under it, or the revision of the library.

### I-08: Places that lag behind and are not in the list for plan 21

- **File:** `API/docs/README.md:17-18` and the row `Library/` in its table of folders.
- **What goes wrong:** the text still names only the changes of the contacts and of the jobs, and only
  `ContactEndpoints` and `JobEndpoints`. `RoleEndpoints` and `BulletEndpoints` are missing.

## Needs the owner

Nothing blocks. W-01 needs a decision of the run: a second count, a smaller record of a move, or a corrected promise in
the documents.

## Checked and found right

**Isolation**

- Every route reads the account from the session and passes it on. No route takes an account from the request: the
  `libraryId` of three bodies is only compared, after the values are checked and before any read.
- A foreign and an unknown id take one path: the same load of the caller's own library, the same lookup that finds
  nothing, and the same answer through `LibraryAnswers`. No branch and no read depends on whether the id exists
  elsewhere. Status, headers and body are compared on every route, for each id and for all of them together, and the
  rows of both users stay as they were.
- The id of a parent in the address of an add or an order is looked up by its kind for an add. For an order, a parent of
  another kind has no list of that kind, so it answers `404` too.
- The role of another user answers `404` also when it is the last one of its job.

**Saves**

- A change and its record are one transaction. A save that another one beat judges the version again on fresh rows, so a
  route answers `409` and never writes over what it did not see. The ids of new items are made once, outside the tries.
- A save whose five tries are beaten answers `500` and stores nothing, as decided. A request that is cancelled stores
  all or nothing.
- The body of a `200` comes from the library that was saved, and not from the request.

**Input**

- Members that the contract calls not null answer `400` for `null`: `ids`, an element of `ids`, `role`, `text`, `bold`,
  `libraryId`, `type`. A `null` run has a field error and is no `500`.
- The limits count the stored form. The greatest bullet fits into the limit of a body when it is sent as UTF-8, as a
  browser sends it, and a test holds that.
- Links of a bullet and of a contact go through the one rule of Domain; `javascript:`, `data:`, a user name, a backslash
  and white space are refused, and a contact takes no `mailto`. The tests send every address of the rule's table
  through the routes. Markup in a text comes back as typed and is never read as markup by the server.

**Limit of changes**

- It stands on the group of the changing routes, runs after authorization, and counts by the account over all clients.
  No changing route stands outside the group. A later one would answer something else than `429` in the walk and fail.
- A body that cannot be read takes no permit and reaches no store, as the document says. The `429` has the code, the
  time to wait and `no-store`.

**Logs**

- The line of a request holds the path with its ids and no query. No message of DAL holds content, and no option of EF
  Core that shows values is switched on.
- A save of a route that fails for good reaches the exception handler, with one line at `Error` and the trace id of the
  answer. A test proves it for every changing route. The worker of the e-mail queue and the migration log their own
  failures.

**Contract**

- The eighteen operations name `401` and `500`, and the changing ones also `400`, `404`, `409` and `429`, each as a
  problem body with the typed `code`. All codes that `LibraryAnswers` sends are in the enum, so a client can tell the
  five reasons of a `409` apart. Which route sends which code stands in the document of the API and not in the contract,
  as for the other routes. `413` and `415` are not named, which question 58 settles for `413` and the convention of the
  earlier routes for `415`.
- Members that can be missing in an answer are not required, and a value that a rule requires is optional in its
  request, so a missing one gets a field error.

**Tests**

- `WrongUserTests` and `ChangeLogRouteTests` fail on a new route without a row, or without an action, and prove that
  with a forgotten route of their own. `LibrarySecretLogTests` compare their steps with the mapped routes, and collect
  the texts from the bodies themselves. `LibraryOrderTests` cover the four lists in every case, with an id of the same
  kind under another parent.

**The fixes of the first review**

- W-01: the state before an edit and before a deletion is compared with the stored columns for every kind, and each edit
  changes every column it can.
- I-01: a counter that is raised, lowered or deleted by hand throws before the early return, with and without an action.
- I-02: the four entries name the methods that lead to the connection, and the test of the list covers them.
- I-03: the eight names are fixed in a test, which also reports an exemption it cannot read.
- I-04: only a concurrency conflict and a taken key of the counter or of the change are tried again. The taken key of an
  item and a missing parent are thrown at the first try, and both are proved.
- I-05: right for everything it names; I-02 above is what it leaves open.

## Fixes

- **W-01:** fixed in `1064848`, in the documents only, as decided: the limit bounds how many changes an account makes in a
  time and not how much they store. The history of an account gets its bound in Phase 16. Record 0009 and the comments of
  the code promised nothing else, so they stay.
- **W-02:** fixed in `9f11d9d`: the walk of `WrongUserTests` calls each row that names an item once more, with the ids of
  items that their own user deleted.
- **I-01:** fixed in `f85d644`: the message names the enum and not the text. The leak was real, in the entry of the
  framework at `Debug`, and the test found it before the fix.
- **I-02:** fixed in `7284e50`, on both sides with the same rows.
- **I-03:** fixed in `a7bad03`: the events 2003 (cannot be opened), 2004 (lacks a migration) and 2005 (a try to change an
  account that was not stored), and the document of DAL.
- **I-04:** fixed in `2e8920f`: the ids of each row are compared with the request schema of the published document.
- **I-05:** fixed in `fd1fea1`: `PostContact_FullLibrary_Answers409LibraryFull`.
- **I-06:** left: the server needs no change. It is a note for the plans of the web app.
- **I-07:** left: decided in `04-CONTEXT.md`. The change log holds the state, and Phase 16 brings it back.
- **I-08:** left to the plan of the documents.
