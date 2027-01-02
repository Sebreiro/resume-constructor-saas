# ResumeConstructor.Core.DAL.Abstractions

## Responsibility

The ports of the data access layer: the interfaces through which the application layer reads and writes stored
data, with the DTOs and the enums they speak. A port sits in the folder of its feature.

| Folder | What it holds |
|--------|---------------|
| `Persistence/` | The port `IDatabaseStatusReader`, which tells whether the database opens, every migration is applied in it and it holds none that the build does not know |
| `Account/` | The five account ports: `IAccountStore` with the values it takes and the enum `DocumentKind` of the documents an account accepts; the sign-in port `IAccountSignInStore` with its answer `PasswordCheckResultDto` and the enum `PasswordCheckOutcome`; the link port `IAccountLinkStore` with the enum `LinkOutcome`; the login port `IAccountLoginStore` with its answers `SignInMethodsDto` and `LoginChangeResultDto`, the enum `LoginChangeOutcome` and the provider names `AccountLoginProviders`; and the restart port `IAccountRestartStore` with the values it takes, `RestartSignUpDto` and `NewLinkedAccountDto`, and the enum `LinkedAccountOutcome` |
| `Outbox/` | The queue port `IOutboxStore` of the e-mail queue with its row `OutboxMessageDto`, and the enum `MailKind` of the e-mails that are queued |
| `Library/` | The library port `ILibraryStore`, which reads and changes the library of one account |
| `Resumes/` | The resume port `IResumeStore`, which lists, reads, makes and changes the resumes of one account, with `StoredResume`, a resume with its rows and its revision, and `ResumeStoreResult`, the answer to a change |

The queue port `IOutboxStore` is what the sender of the e-mails works through. It lists the pending rows that are
due, takes one row, gives back the rows whose taker did not finish, and ends a row as sent (deleted), failed
(pending again, with a later due time) or parked (never due again). It promises two things:

- One taker per row. Of several callers that try to take one row at the same time, exactly one succeeds, and
  every take counts one attempt. A row is sent again only after it was given back or rescheduled, so delivery is
  at least once.
- No token, no link and no address in a row. A row says what to send: the kind of the e-mail, the account and the
  language. The sender makes the token and the link at the moment it sends.

The caller gives every moment of the queue, so the port reads no clock.

The account has five ports, and each promises its own thing:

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
- `IAccountLoginStore` stores the link of an account to an identity provider and changes the ways into an
  account. A link is a provider name of `AccountLoginProviders` with the subject, which is the identifier the
  provider gives the person. The port promises five things:
  - An account is found by the provider name and the subject only, both compared exactly. An e-mail address is
    never a key: no member finds an account by an address.
  - An account has at most one link of a provider, and a subject belongs to at most one account.
  - No change leaves an account without a way in. A way in is a password or a link of Google. The link is removed
    only from an account that has a password, and the password only from an account that has a link of Google,
    also when two requests change one account at the same moment.
  - Every change that is made gives the account a new security stamp and answers with it, so the caller can end
    the other sessions and keep its own. A change that is not made stores nothing and answers with no stamp.
  - Every change is asked for with the security stamp of the session that wants it. An account that has another
    stamp at the moment of the write, as after a password reset, is left as it is, and the answer is
    `SessionOutdated`. The other refusals are judged first.

What each member of `IAccountLoginStore` answers; each of the four changes can also answer `SessionOutdated`:

| Member | Answer |
|--------|--------|
| `FindByLoginAsync` | The account that holds the link, or nothing |
| `GetSignInMethodsAsync` | Whether the account has a password and whether it has a link of the provider, or nothing for an id that has no account |
| `AddLoginAsync` | `Done`; `AlreadyLinked` when the account has a link of the provider, whatever its subject is; `KeyInUse` when another account holds the subject; `AccountMissing` |
| `RemoveLoginAsync` | `Done`; `NotLinked` when the account has no link of the provider; `WouldLeaveNoWayIn` when the account has no password; `AccountMissing` |
| `AddPasswordAsync` | `Done`; `PasswordAlreadySet` when the account has a password; `AccountMissing`. The port checks no rule of a password: the caller checks the password before the call. A password that cannot be stored at all, such as an empty one, is an error and not an answer |
| `RemovePasswordAsync` | `Done`; `PasswordNotSet` when the account has no password; `WouldLeaveNoWayIn` when the account has no link of Google; `AccountMissing` |

`IAccountRestartStore` serves one rule: an account whose address is not verified belongs to nobody yet, because
whoever signed up with an address may not be the reader of its mailbox. So the person who made such an account
cannot keep it. The port promises three things:

- An account whose address is verified is never changed and never replaced by a member of the port, also when
  it is verified between the moment the caller read it and the call.
- Each change is stored together or not at all: the account, its consents, its link and the queued e-mail.
- No member signs anybody in, and no member stores a password.

What each member of `IAccountRestartStore` does and answers:

| Member | What it does | Answer |
|--------|--------------|--------|
| `RestartSignUpAsync` | Starts the sign-up of an unverified account again: it removes the stored password, gives the account a new security stamp, so every verification link sent before stops working, replaces the consents and the language with the given ones, and queues the verification e-mail unless one was queued less than the given interval before. The restart is made also when the interval holds the e-mail back, and also for an account that has no password | True when the sign-up was started again; false when no account has the id or its address is verified, and then nothing is changed |
| `CreateLinkedAsync` | Makes an account with a link of an identity provider: verified from the start, with no password, with one consent per given document and with no queued e-mail. An unverified account that holds the address is deleted whole first, with everything stored for it, and the new account takes its place under the new id. The address is looked up as it is given, so the caller trims it | `Created`; `AddressTaken` when a verified account holds the address; `KeyInUse` when another account holds the subject. Every answer but `Created` stores nothing and leaves an unverified account of the address as it was |

The restart port is the one place where an account is left without a way in: an unverified account after a
restart has no password and no link. Nobody signs in to an unverified account, and the person who verifies its
address sets the password through the reset link.

The lifetimes of the two tokens and the time of a lock are counted on the system clock, as the
[time rule](../../../docs/code-architecture.md#time) of the code architecture states.

The library port `ILibraryStore` takes and returns types of the domain, and no DTO: a `UserLibrary`, and for a change
the `LibraryChangeResult` that the domain gave. It has two members, `ReadAsync` and `ChangeAsync`, and it promises:

- The caller names the owner in each call, and nothing of another account is read or written. Both members answer
  nothing when the account is gone. An account that never saved anything has an empty library.
- `ChangeAsync` reads the library, hands it with the moment of the save to the change function of the caller, and
  stores what changed together with the record of the change, or nothing at all.
- The function can run several times, each time on a library that was read again, because another save can come in
  between. So it has no effect outside the library it is given, and the caller makes the ids of new items before the
  call.
- A refused change stores nothing. A change that changed nothing stores nothing either and still answers `Done`.

The resume port `IResumeStore` speaks the types of the domain too: `Resume`, `UserResume` and `ResumeChangeResult`. It
adds two types of its own. `StoredResume` holds the resume, its rows about items, its rows about sections and its
revision, which the domain does not know. `ResumeStoreResult` holds the outcome and, for a change that is done, the
`StoredResume` after it.

| Member | Answer |
|--------|--------|
| `ListAsync` | The resumes that are not deleted, without their rows, the newest first. Of two that were made at the same moment the one with the greater id comes first |
| `ReadAsync` | The resume with its rows and its revision, or nothing |
| `CreateAsync` | What the function of the caller made of the number of resumes that are not deleted and the moment of the save |
| `ChangeAsync` | What the function of the caller made of the resume and the moment of the save. It is `NotFound`, and the function does not run, when the account has no such resume |

Every member but `ReadAsync` answers nothing only when the account is gone. The port promises:

- The caller names the owner in each call. A resume of another account and a deleted one are answered as one that does
  not exist, so no answer tells that there is one.
- What holds for the change function of the library holds for both functions here: each can run several times, so it has
  no effect outside what it is given and makes no id and no time. The caller makes the id of a new resume and of every
  row a change can need before the call.
- A change is stored together with its record or not at all, and it raises the revision of its own resume by one. A
  change that changed nothing stores nothing and answers `Done` with the revision the resume had.
- No member changes the library. A change function sees only the outline of it: the id, the kind and the parent of each
  item that is not deleted.

## Allowed dependencies

- `ResumeConstructor.Core.Domain`

The project references no package.

## Rules

- It holds no behaviour: only interfaces, DTOs, enums and constants.
- Its types name nothing of EF Core and nothing of the database engine: no context, no entity set and no
  provider type. A consumer therefore cannot depend on how the data is stored.
- It references no EF Core package. `PackageReferenceTests` fails when its project file names one.
- It never references an implementation project or the HTTP contract.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
