# ResumeConstructor.Core.DAL.Abstractions

## Responsibility

The ports of the data access layer: the interfaces through which the application layer reads and writes stored
data, with the DTOs and the enums they speak. A port sits in the folder of its feature.

| Folder | What it holds |
|--------|---------------|
| `Persistence/` | The port `IDatabaseStatusReader`, which tells whether the database opens and every migration is applied in it |
| `Account/` | The account port `IAccountStore` with the values it takes, and the enum `DocumentKind` of the documents an account accepts |
| `Outbox/` | The queue port `IOutboxStore` of the e-mail queue with its row `OutboxMessageDto`, and the enum `MailKind` of the e-mails that are queued |

The queue port `IOutboxStore` is what the sender of the e-mails works through. It lists the pending rows that are
due, takes one row, gives back the rows whose taker did not finish, and ends a row as sent (deleted), failed
(pending again, with a later due time) or parked (never due again). It promises two things:

- One taker per row. Of several callers that try to take one row at the same time, exactly one succeeds, and
  every take counts one attempt. A row is sent again only after it was given back or rescheduled, so delivery is
  at least once.
- No token, no link and no address in a row. A row says what to send: the kind of the e-mail, the account and the
  language. The sender makes the token and the link at the moment it sends.

The caller gives every moment of the queue, so the port reads no clock.

## Allowed dependencies

None. The project references no other project and no package. The layer graph allows the domain project; it joins
this section as a list item in the change that creates the project.

## Rules

- It holds no behaviour: only interfaces, DTOs, enums and constants.
- Its types name nothing of EF Core and nothing of the database engine: no context, no entity set and no
  provider type. A consumer therefore cannot depend on how the data is stored.
- It references no EF Core package. `PackageReferenceTests` fails when its project file names one.
- It never references an implementation project or the HTTP contract.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
