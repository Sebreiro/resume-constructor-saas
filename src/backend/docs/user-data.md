# User data

User data is what a user enters and keeps: today the library, which is the profile and every kind of item in
`LibraryItemKind`, and its change log. Every piece belongs to one account, and no other user may see it, change it or
learn that it exists. [Record 0008](decisions/0008-user-data-belongs-to-one-account.md) says why it works this way,
[record 0009](decisions/0009-library-items-and-the-change-log.md) says why every change leaves a record, and
[record 0010](decisions/0010-library-kinds-parents-levels-and-dates.md) says what each kind stands under. This page
says what to do when you add a kind of library item, a table, a use case, a port, a job or a test that touches user
data.

## The guards

| Guard | What it catches | Where | Proved by |
|-------|-----------------|-------|-----------|
| The filter `owner` | A query that forgets the owner. It finds only the rows of the account the context was opened for, and none for a context without an owner | `OwnerFilter` in DAL | `OwnedContextTests` |
| The check on save | A new, changed or deleted row of another account, an owner that changes, and any such row in a context without an owner. The save throws and stores nothing | `OwnerCheck` in DAL | `OwnedSaveTests` |
| The keys with the owner | A row that names a parent of another account. Its own owner is right, so the check lets it pass, and the database refuses it | The mapping classes and the migration | `OwnedSaveTests` |
| The bans | A lifted filter and a bulk write, which go around the filter and the check | [`BannedSymbols.Isolation.txt`](../resume-constructor-core/build/README.md#the-ways-around-the-isolation) | The build (`RS0030`) and `IsolationBanTests` |
| The record of a change | A change of a recorded row without an action, and a row of the change log that is added by hand, changed or deleted. The save throws and stores nothing | `ChangeCapture` in DAL | `LibrarySaveTests` |
| The check over the model | A new table that lacks one of the above | `OwnedModelCheck` in the integration tests | `OwnedModelTests` |

The guards catch mistakes. None of them replaces the right owner at the call: a context that is opened for the wrong
account reads and saves the data of that account.

## Adding a kind of library item

The next kind, such as an award, is a row of `library_item`. It needs no new table and no new port of DAL, and the
filter, the keys, the check on save and `LibraryStore` cover it as they are. `Certification` is the model
of a kind with a list of its own and nothing under it, `SkillGroup` of a kind that other items stand under, and `Skill`
of a kind under another item. In each project the files stand in the folder `Library/`, unless a step says otherwise.

1. **Domain.** Add a number to `LibraryItemKind`, four to `ChangeAction` (added, edited, deleted, reordered), the
   fields to `LibraryField` and a new length to `LibraryLimits`. Write the item, a class that derives from
   `LibraryItem`, and its checked values, such as `CertificationValues`. The values derive from `RootValues` when the
   item stands directly in the library, and from `ChildValues`, which names the kind of the parent, when it stands
   under another one. `UserLibrary` gets no method: the add, the edit, the deletion, the order and the room of a list
   work for every kind.
2. **DAL.** Name the kind in `LibraryItemMapping`. Give each field a column, named after the kind and allowed to be
   empty, because the other kinds share the table. A kind without a parent and without children goes into
   `FlatKindMapping`, and a kind of a group with what stands under it into `GroupedKindMapping`. Add what
   [records a change](#recording-a-change), then scaffold the migration. It holds one `AddColumn` for each field and
   nothing else. Anything else in it means that the mapping of an older kind changed: correct the mapping, remove the
   migration and scaffold it again. Then write one `DeleteData` for each new kind into `Down` by hand, before the
   dropped columns, children before parents, with the reason in a comment. Otherwise no build can read a library that
   holds such an item after the way down. `MigrationChainTests` store every kind and prove it.
3. **Application and its abstractions.** Write the DTOs, the port and its use case, and register it in
   `LibraryRegistration`. Map the item in `FlatItemMapping` or `GroupedItemMapping`, add the list to `LibraryDto` and
   `LibraryMapping`, and the path of each new field to `LibraryFieldPaths`. Only the use case that adds an item
   without a parent takes the library id.
4. **API and its abstractions.** Add the addresses to `ApiRoutes`, and write the request and response DTOs and the class
   of the four routes. `OrderRequestDto` serves every kind. A value out of a fixed list, such as `LanguageLevel`, is
   an enum in the domain, in the abstractions of the application and in the contract, mapped by its name
   (`LanguageLevelMapping`, `LanguageLevelNames`). Map the class in `LibraryEndpoints.MapChanges`, where it gets
   [the limit](#naming-the-owner). Map the answer in `FlatItemResponses` or `GroupedItemResponses`, and add the list to
   `LibraryResponseDto` and `LibraryResponses`.
5. **The contract.** Write
   [its copy](../resume-constructor-core/ResumeConstructor.Core.API/docs/README.md#the-copy-in-the-web-app) and generate
   the client of the app. [The steps of the app](../../frontend/user-app/docs/README.md#adding-a-kind-of-library-item)
   follow there.
6. **The tests.** Fill two items of the kind in `LibraryFiller`, the first with a value in every field and the second
   with as few as the kind allows, write the bodies of its requests in `LibraryBodies`, and add the rows that
   [a new route](#a-new-route) needs. Add the kind to the whole library in `LibraryReadTests` and `LibraryUseCaseTests`,
   to the addresses in `LibraryContractTests` and to the actions in `UserLibraryTests`. Each route gets a `Step`
   in `LibrarySecretLogTests`, as [testing](testing.md#database-tests) describes.

Tests fail while the record, a row, a deletion, the entry of a list or a `Step` is missing. No test notices when these
are forgotten, so a reviewer looks for them: the rules of the values (`FlatItemRuleTests`, `GroupedItemRuleTests`), the
deletion and the order of the kind in `ChangeLogTests`, its rows in `OwnedContextTests` and `AccountStoreTests`, a
parent of another account in `OwnedSaveTests`, the use cases (`FlatKindUseCaseTests`, `GroupedKindUseCaseTests`),
the same calls on the store of the product (`LibraryUseCaseStoreTests`), and what the routes do: a class like
`CertificationTests` or `SkillTests`, with the steps of `SectionProofs` and, for a kind with items under it, of
`GroupProofs`.

## Adding a table

1. **The entity implements `IOwnedEntity`** of the domain, so it has the property `AccountId`. Its constructor takes
   the account id, or takes the parent and copies the id from it. Nothing changes the id later.
2. **The mapping class names the column `account_id`.** A `Guid` that is not nullable makes a column that is never
   empty.
3. **The primary key starts with the owner:** (`account_id`, `id`), or `account_id` alone for a table with one row per
   account.
4. **A foreign key goes from `account_id` to `account`** with `DeleteBehavior.Cascade`, so the rows are deleted with
   the account.
5. **Every other foreign key starts with the owner on both sides,** such as (`account_id`, `parent_id`) to
   (`account_id`, `id`), and has `DeleteBehavior.NoAction`. `Restrict` refuses the deletion of the whole account, and
   a second cascade deletes rows that the change log never sees.
6. **The mapping class writes no filter with the name `owner`.** The context puts it on every entity that implements
   the interface. A filter of the table itself, such as `deleted` for marked items, gets its own name.
7. **All kinds of one hierarchy share one table,** because the filter and the key to the account are on the first
   entity of the hierarchy.
8. **The change log records it,** or a list says why not: see [Recording a change](#recording-a-change).
9. **Scaffold the migration.** `MigrationChainTests` fail until it matches the model.

`OwnedModelTests` walk the model and fail until the steps 1 to 5, 7 and 8 are done, or when the filter is missing. A
table that belongs to no single signed-in user joins the list in `OwnedModelCheck`, with a sentence that says why.
Today the list holds the six tables of the accounts, the e-mail queue and the key ring. A table of user data never
joins it.

## Recording a change

The save of `ResumeDbContext` writes the record: one row of `change_set` for the change, and one of `change_entry` for
each item, with its state before and after. No feature writes one by itself.

**A new kind of item or a new table of user data** is recorded when a class writes its state:

1. Add a value to `ChangedItemKind`, and the actions of the user to `ChangeAction`. A kind of item has the number of its
   `LibraryItemKind`, and everything else a number from 100 on. A number is never changed or used again.
2. Write a class that implements `IStateWriter`, beside the others in `ChangeLog/` of DAL. It writes each field of the
   kind under the name of its column, also when the field is empty. `StateText.Write` writes a formatted text, and
   `null` for one that is missing. What every item has is written for it.
3. Add the class to the list in `StateWriters`.

`ChangeLogTests` fail until `LibraryFiller` fills the new kind, and while the state of a kind lacks one of its
columns. A table that is not recorded joins the list `NotRecorded` in `OwnedModelCheck`, with a sentence that says
why. Today the list holds the counter of a library and the two tables of the log. What a user enters never joins it.

**A new use case of the library** calls `ILibraryStore.ChangeAsync` with the action and a function that changes the
loaded library. The function can run several times, each time on fresh rows, so it makes no id, reads no clock and sends
nothing.

**Another class of DAL that changes recorded rows** reads the `LibraryCounter` into its context before the other rows,
names the action with `BeginChange` and saves once. It never raises or deletes the counter itself: the save does that,
and refuses a counter that was changed by hand. One action counts for one save. A context whose save failed is thrown
away, because it still holds the record of the lost change.

## Naming the owner

The owner is always an argument. No service answers who the current user is.

- **An endpoint** reads the account id from the session and gives it to the use case.
- **A route that changes user data** stands in a group with the limit of content changes, `ContentChangeLimit`, which
  counts the changes of everything the user wrote or chose by the account of the session. It bounds how many changes an
  account makes in a time, and so it slows the growth of the database. It does not bound how much is stored: each
  change leaves a record that is kept, and an order records every item that moved. The history of an account gets its
  bound with the history screen in Phase 16. In `LibraryEndpoints` the group is made in one place, and a new route of
  the library is added there.
- **An answer with user data** carries `Cache-Control: no-store`. The group of the library routes sets it.
- **A use case** takes the account id as an argument and gives it to the port.
- **A port** of `DAL.Abstractions` that touches user data takes the account id as an argument. That the three carry it
  is a review item.
- **An implementation in DAL** opens its context with `OwnedContexts.OpenAsync(accountId, cancellationToken)`, and
  disposes it at the end of the call. The opener refuses the empty id, and the owner of a context is set once. A
  context from the plain factory has no owner; use it only for the tables on the list.
- **A background job** works like a request. It takes the account id as an argument and opens one context for each
  account.

### A new route

Every route that needs a session gets one row in `RouteSamples` of the integration tests:

- **its ids:** the name of every id that the call carries, in the address and in the body, each item of an order list
  too. Every id that the published contract takes in the body belongs to them, also an optional one. A parameter of the
  address has the name of its id, such as `{contactId:guid}`. A route without an id says why in `ReasonWithoutIds`;
- **its body and its query,** so that the call succeeds for the owner of the library that `LibraryFiller` makes, and
  changes something;
- **its action,** when it changes what a user wrote or chose. Every address of the API counts as user data until it is
  on the list of the others in `RouteSamples`, with its reason.

The row proves the isolation, the record and the limit of the route: another user gets the common 404 for each id, and
so does the owner for an item that was deleted; the owner gets one change set with the action, and an account over its
limit gets 429. What the route does has tests of its own. Without the row `WrongUserTests` or `ChangeLogRouteTests`
fail and name the route.

A new kind of item gets its names in `RouteSamples` first, and the address under which it is deleted in the list of
deletions in `WrongUserTests`. Its list gets one entry in `LibraryLists`, for which `LibraryOrderTests` prove the
order and `CreationMomentTests` the moment an item was made. The entry gives the body of a new item (`NewItemOf`) and,
in `EditOfTheNewItem`, an edit of that item, which has version 1, to other values. A route that asks for no session
joins the list of public routes in `WrongUserTests` with its reason; a route of user data never does.

### Loading and saving

Load rows, change them and save them through the context. A bulk write on a table of user data gets no exemption.

A query that finds nothing says only that this account has no such item. Answer it as an item that does not exist,
and never say that it belongs to somebody else. The two answers are the same but for the `traceId`; `WrongUserTests`
compare them.

## In a test

- A test that reads or writes as a user opens its context with `OwnedContexts`, from the services of its host.
- A test that looks at the rows of every owner takes a context from the plain factory and calls
  `IgnoreQueryFilters()`. That lifts the filter `deleted` too. `IgnoreQueryFilters([OwnerFilter.Name])` lifts only
  the one on the owner. Both are allowed in test projects only.
- A test that proves that a call changed nothing reads `StoredLibraryRows` of the account before and after it. It holds
  every column of every owned table, and fails when the model has an owned table that it does not read.
- A new route gets [its row in `RouteSamples`](#a-new-route), and no case of its own for the wrong user.
- A test that needs a stored library fills it with `LibraryFiller`, which goes through the library port, so every change
  has its record. A test that saves rows of a library through a context of its own adds or reads the counter and names an
  action with `BeginChange`, as the store does.
- A test that deletes an account may use `ExecuteDeleteAsync` on the table `account`.
- A test that stores rows for two accounts opens one context for each. A context that is open for one account
  cannot save a row of the other.
