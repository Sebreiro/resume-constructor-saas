# ResumeConstructor.Core.DAL.Abstractions

## Responsibility

The ports of the data access layer: the interfaces through which the application layer reads and writes stored
data, with the DTOs and the enums they speak. A port sits in the folder of its feature.

| Folder | What it holds |
|--------|---------------|
| `Persistence/` | The port `IDatabaseStatusReader`, which tells whether the database opens and every migration is applied in it |
| `Account/` | The three account ports: `IAccountStore` with the values it takes and the enum `DocumentKind` of the documents an account accepts; the sign-in port `IAccountSignInStore` with its answer `PasswordCheckResultDto` and the enum `PasswordCheckOutcome`; and the link port `IAccountLinkStore` with the enum `LinkOutcome` |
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

The account has three ports, and each promises its own thing:

- `IAccountStore` stores an account with the documents it accepted, reads an account, and makes the tokens of
  the verification link and of the reset link.
- `IAccountSignInStore` checks a password and counts wrong ones. It answers accepted, rejected or not verified.
  An address that has no account and a wrong password are one answer, rejected, and the check of an unknown
  address costs one hash too, so neither the answer nor the hash work tells whether an address has an account.
  A locked account is that answer as well, whatever the password is, after one hash and with nothing stored, so
  no answer tells that an account is locked. An accepted
  check gives the id and the security stamp of the account, and it never changes that stamp, so no session ends
  by signing in. The port also reads the security stamp of an account, which a session is checked against.
- `IAccountLinkStore` uses the token of a link. Every link that cannot be used is one answer, link invalid,
  whatever is wrong with it. A verification token works again within its lifetime and changes nothing but the
  verified flag. A reset token works once: it sets the new password and a new security stamp, marks the address
  verified and clears a lock and the count of wrong passwords, all together or not at all. Neither use signs
  anybody in.

The lifetimes of the two tokens and the time of a lock are counted on the system clock, as the
[time rule](../../../docs/code-architecture.md#time) of the code architecture states.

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
