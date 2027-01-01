# 0009 Library items and the change log

Status: Accepted, 2027-01-01

## Context

The library holds the facts of a person once, and every resume takes from it. So later parts of the product point at
its items: a resume ticks them, a rewording belongs to one of them, and the history shows how they were. That sets
the demands on how an item is stored:

- An item has to stay the same item when its text or its place changes. A reference that breaks at an edit loses
  what the user picked.
- More kinds of items follow. A table of its own for each kind would need a reference, a filter and a log of its own
  each time.
- The history and the undo come in a later phase, but a change that was not recorded when it was made can never be
  recorded later. So the record starts with the first item.
- A record that each feature writes by itself is forgotten sooner or later. A record that is stored apart from its
  change can be lost, or can tell of a change that never held.
- A user has two tabs open, or two devices. A save must not write over a text that the user never saw.

[Record 0008](0008-user-data-belongs-to-one-account.md) says to whom the rows belong. This one says what they are and
how they change.

## Decision

Every item is a row of one table with an id that never changes, and the save of the context writes the record of each
change itself, in the same transaction.

- **One kind of thing in one table.** Everything a resume can tick is a library item: a contact, a job, a role or a
  bullet today. All kinds are one class hierarchy in the table `library_item`. Each field of a kind is a column. They are
  not one JSON document, because raw SQL is banned in migrations and a stored document could not be reshaped later. The
  profile is no item, because every resume has it. It is a table of its own with one row per account.
- **The identity.** The server makes the id, a version 7 Guid from its clock. An edit and a move keep it, it is never
  used for another item, and a deleted item that comes back has it again.
- **The order.** An item has a whole number as its position among the items of one kind under one parent. A list is
  read by the position and then by the id, which decides between equal positions. A new item goes to the end. A new
  order names the whole list, and only the positions that differ are written.
- **The deletion is a mark.** A delete sets the moment in `deleted_at`, on the item and on everything under it, in one
  change. A filter named `deleted` keeps these rows out of every read. They stay stored, so no later reference breaks
  and an undo can bring back exactly what was there.
- **The versions.** Each item and the profile have a version. It rises when one of their own fields changes, and not
  when the item moves. An edit and a delete name the version the user saw. When another one is stored, nothing is saved,
  and the user decides. A new order names no version, because it loses no text.
- **The record is made inside the save.** When a context saves, one class compares the rows it holds with what was
  read, and adds one change with one entry for each new, changed or deleted item. The rows and the record are one
  transaction: both are stored, or neither is. The caller names only the action, such as an edited job. A save of a
  recorded row without an action throws.
- **What a record holds.** A change has the library or, later, the resume it belongs to, its number, the action and
  the moment. An entry has the kind and the id of the item and its state before and after. A new item has no state
  before, and a deleted one has none after. A state is a JSON text with every stored field and with a number for its
  format, so an item can be put back from it alone. It is written by hand in one class per kind, so a renamed
  property in the code never changes what is stored.
- **The record is never touched.** A save throws when it holds a row of the log that the same save did not make, and
  when a stored row of the log changes or is deleted. Only the deletion of the account removes the log.
- **The revision.** A library has one counter row, made with its first change. Each change raises the revision by one,
  and the new revision is the number of the change. The save is refused when another one raised the revision since it
  was read. Only the record of a change raises it: a save throws when other code changed the revision or deletes the
  counter. So the changes of a library have an order without a gap that depends on no clock.
- **A beaten save is made again.** The change runs again on fresh rows in a new context, five times at most. It judges
  the versions again, so it never writes over what the other save stored. Only a save that another save beat is made
  again: one that finds another revision, the number of its change taken, or the first counter made already. Every
  other failure is an error at once, because a second try would fail in the same way.
- **Nothing changed, nothing recorded.** A change that leaves every field as it was is a success. It writes no record
  and raises no number.
- **Every table is recorded, or says why not.** A test walks the model. Each table of user data has a class that
  writes its state, or is on a short list with a reason. The list holds the counter and the two tables of the log.

Alternatives that were not chosen: a record that each use case writes, because one forgotten call is a change without a
record; a record of the steps that undo a change, because such a step has to fit every later form of the data; a table
for each kind; text keys between two items for the order, because SQLite and PostgreSQL sort text differently; and a
lock on the library while a form is open, because a closed browser would never give it back.

## Consequences

- A new kind of item is a class in the domain, its columns, and a class that writes its state. A test fails until the
  state has every column.
- Everything that changes the library goes through one method of one port. It loads the whole library, which has at
  most 2,000 small items, so the cost is accepted.
- A change function can run several times. It makes no id and sends nothing. The use case makes the ids before.
- The log grows with every change, and it keeps earlier and deleted texts of the user. How long it is kept is not
  decided yet. The phase that shows the history decides it, and until then nothing is removed.
- Nothing shows the log or undoes a change yet.
- Resumes use the same two tables with a number of their own, and the same capture.
- A new format of a state gets a new number and a reader of its own. Stored states stay as they are.
- A bulk write goes past the record. It stays a build error in production code, as record 0008 says.
- SQLite lets one writer in at a time, so the tests place the other save by hand. They run on PostgreSQL when the
  product moves there.
