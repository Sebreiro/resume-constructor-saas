# 0008 User data belongs to one account

Status: Accepted, 2027-01-01

## Context

The library is the first data that a user enters and keeps: a profile, contacts, jobs, roles and bullets. Resumes
and everything after them follow. Each piece belongs to one person, and no other user may see it, change it or
learn that it exists. That brings questions the earlier records do not answer:

- A query that forgets to ask for the owner shows the rows of everyone. Every feature writes queries, so a rule
  that each query has to remember is broken sooner or later.
- A query filter guards reading. It does not guard a write, and EF Core has ways around both: a query can lift
  its filters, and a bulk write goes past the save of the context.
- A row can point at another row. An id that a client sends could name the row of somebody else.
- A refusal can give away what it hides. An answer that says "forbidden" says that the item exists.
- PostgreSQL can guard rows by itself, with row-level security. The product runs on SQLite until Phase 33, and
  SQLite has nothing like it.

The tables of the accounts and of the e-mail queue are another kind: they are read before a user is known, or by
a worker, so the rules below cannot hold for them.

## Decision

Every row of user data names its account, the context adds the owner to every read and checks it at every save,
and the build refuses the ways around both. The bans and the problem code are in the code. The tables, the filter,
the check on save and the library routes come with the library in Phase 4, and they follow this record.

- **The column.** Every table with user data has the column `account_id`, the id of the account. It is never null.
  That includes the tables of child rows and of the change log. It is a foreign key to `account`, and the rows are
  deleted with the account.
- **Keys with the owner.** A foreign key between two rows of user data carries the owner too: (`account_id`,
  `parent_id`) points at (`account_id`, `id`). So the database itself refuses a row that points at the row of
  another account, also when a filter was missed.
- **The filter.** An entity with user data implements one interface. The context puts a query filter with the name
  `owner` on every entity that implements it, and no mapping class writes that filter, so none can forget it. The
  filter compares `account_id` with the owner that the context was opened for, read from the context itself and
  never written into the model as a value. A context that was opened without an owner reads no such row and saves
  none.
- **The owner is an argument.** The HTTP layer reads the account id from the session. Every use case and every
  port that touches user data takes it as an argument, and one type in DAL opens a context for an owner. There is
  no service that answers who the current user is. Contexts are not pooled, because a pooled one could carry an
  owner over.
- **The check on save.** The save throws when a new, changed or deleted row of user data belongs to another
  account than the owner of the context, and when the `account_id` of a stored row changes.
- **The bans.** In production code both forms of `IgnoreQueryFilters` are build errors, because they lift the
  filter. So are `ExecuteUpdate`, `ExecuteDelete` and their async forms, because they write without the check on
  save and without the change log. The entries are in the
  [list of the isolation](../../resume-constructor-core/build/README.md#the-ways-around-the-isolation), which applies
  to every production project. The eight bulk writes of the e-mail queue and of the
  account stores touch no table with data of a library. Each has a recorded exemption with that reason. Raw SQL goes
  around the filter, the check and the log. It is a build error in every project, and so are the methods that hand out
  the connection, a command or the transaction under a context. These entries are in the
  [first list](../../resume-constructor-core/build/README.md#the-ef-core-entries).
- **One answer for a missing item.** A request for an item that does not exist, that is deleted or that belongs to
  another account gets the same answer: `404` with the problem code `NotFound`. The same holds for an id inside a
  request body. The body is checked before the item is looked up, so a wrong body answers `400` for every id alike.
  No code says that an item belongs to somebody else.
- **The library is named.** The answer with the whole library names it by `libraryId`, which is the account id. A
  request that names no stored item, such as a new job, carries it in the body. When it is not the library of the
  session, the answer is the same `404` and nothing is stored. So a form that was opened for one account never
  saves into another one, when a different user signed in on the same browser meanwhile.
- **The browser forgets.** Every answer with user data carries `Cache-Control: no-store`. The web app drops every
  answer it holds in memory when the session ends and when another account signs in.
- **The checks.** An integration test walks the model of the context. Each table is either owned, with the column,
  the key to `account` and the filter, or on a short list in the test with its reason. That list holds the six
  tables of the accounts, the e-mail queue and the key ring, and no table of the library may join it. A second test
  calls every library route as another user, with the ids of the first user in the address and in the body, and
  expects `404` and unchanged rows. A route that the test does not know fails it.

Alternatives that were not chosen: a condition in each query, because one forgotten condition shows the data of
everyone; a service that holds the current user, because a background job has none and a hidden owner is easy to
get wrong; and a database file for each account, because PostgreSQL will not be run that way.

## Consequences

- A new table with user data has the column, the key to `account`, the interface on its entity and keys with the
  owner to its parents. The test over the model fails until it has them.
- A later version of EF Core can bring a new overload that lifts a filter or writes in bulk. `IsolationBanTests`
  fails until the overload is in the list.
- A change of many rows loads them first. A library is small, so the cost is accepted. A bulk write on a table with
  user data gets no exemption.
- Tests keep the two kinds of call. They have to look at the rows of every owner, and they set up a case with a
  bulk write.
- A background job names its owner in the same way as a request: it takes the account id as an argument.
- The name of the column, the keys and the filter are costly to change, because the export and the deletion of an
  account in Phase 20 read the same column.
- Row-level security joins with PostgreSQL in Phase 33, as a second guard on the same column. The one type that
  opens a context for an owner is then the one place that tells the database who the owner is, and the same tests
  run with the filter switched off.
