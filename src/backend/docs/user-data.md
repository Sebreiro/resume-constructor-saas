# User data

User data is what a user enters and keeps: today the library with its profile, contacts, jobs, roles and bullets,
and its change log. Every piece belongs to one account, and no other user may see it, change it or learn that it
exists. [Record 0008](decisions/0008-user-data-belongs-to-one-account.md) says why it works this way. This page
says what to do when you add a table, a use case, a port, a job or a test that touches user data.

## The guards

| Guard | What it catches | Where | Proved by |
|-------|-----------------|-------|-----------|
| The filter `owner` | A query that forgets the owner. It finds only the rows of the account the context was opened for, and none for a context without an owner | `OwnerFilter` in DAL | `OwnedContextTests` |
| The check on save | A new, changed or deleted row of another account, an owner that changes, and any such row in a context without an owner. The save throws and stores nothing | `OwnerCheck` in DAL | `OwnedSaveTests` |
| The keys with the owner | A row that names a parent of another account. Its own owner is right, so the check lets it pass, and the database refuses it | The mapping classes and the migration | `OwnedSaveTests` |
| The bans | A lifted filter and a bulk write, which go around the filter and the check | [`BannedSymbols.Isolation.txt`](../resume-constructor-core/build/README.md#the-ways-around-the-isolation) | The build (`RS0030`) and `IsolationBanTests` |
| The check over the model | A new table that lacks one of the above | `OwnedModelCheck` in the integration tests | `OwnedModelTests` |

The guards catch mistakes. None of them replaces the right owner at the call: a context that is opened for the wrong
account reads and saves the data of that account.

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
8. **Scaffold the migration.** `MigrationChainTests` fail until it matches the model.

`OwnedModelTests` walk the model and fail until the steps 1 to 5 and 7 are done, or when the filter is missing. A table that
belongs to no single signed-in user joins the list in `OwnedModelCheck`, with a sentence that says why. Today the list
holds the six tables of the accounts, the e-mail queue and the key ring. A table of user data never joins it.

## Naming the owner

The owner is always an argument. No service answers who the current user is.

- **An endpoint** reads the account id from the session and gives it to the use case.
- **A use case** takes the account id as an argument and gives it to the port.
- **A port** of `DAL.Abstractions` that touches user data takes the account id as an argument. That the three carry it
  is a review item.
- **An implementation in DAL** opens its context with `OwnedContexts.OpenAsync(accountId, cancellationToken)`, and
  disposes it at the end of the call. The opener refuses the empty id, and the owner of a context is set once. A
  context from the plain factory has no owner; use it only for the tables on the list.
- **A background job** works like a request. It takes the account id as an argument and opens one context for each
  account.

Load rows, change them and save them through the context. A bulk write on a table of user data gets no exemption.

A query that finds nothing says only that this account has no such item. Answer it as an item that does not exist,
and never say that it belongs to somebody else.

## In a test

- A test that reads or writes as a user opens its context with `OwnedContexts`, from the services of its host.
- A test that looks at the rows of every owner takes a context from the plain factory and calls
  `IgnoreQueryFilters()`. That lifts the filter `deleted` too. `IgnoreQueryFilters([OwnerFilter.Name])` lifts only
  the one on the owner. Both are allowed in test projects only.
- A test that deletes an account may use `ExecuteDeleteAsync` on the table `account`.
- A test that stores rows for two accounts opens one context for each. A context that is open for one account
  cannot save a row of the other.
