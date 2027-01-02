# ResumeConstructor.Core.DAL

## Responsibility

The data access layer: the EF Core context, the mapping, the migrations and the classes that implement the ports of
`DAL.Abstractions`. `DalRegistration.AddDal` reads the setting `Database:Path` once and registers the factory of the
context on that database file, the start-up step `DatabaseMigrator`, the implementations of the ports, the health
check of the database, the accounts and the key ring. The accounts are the user manager of ASP.NET Core Identity with
its EF Core stores and the token providers of the two links. The key ring is ASP.NET Core Data Protection with its
keys in the database. `DatabaseStatusReader` implements the port `IDatabaseStatusReader`: it tells whether the file
opens, every committed migration is applied in it, and it holds no migration that this build does not know. Such a
migration comes from a newer build, whose rows this one may not be able to read. Five classes implement the five
account ports on Identity's user manager: `AccountStore` implements `IAccountStore`, `AccountSignInStore` implements
the sign-in port `IAccountSignInStore`, `AccountLinkStore` implements the link port `IAccountLinkStore`,
`AccountLoginStore` implements the login port `IAccountLoginStore`, and `AccountRestartStore` implements the restart
port `IAccountRestartStore`. `OutboxStore` implements the port of the e-mail queue, `IOutboxStore`. `LibraryStore`
implements the port `ILibraryStore`, which reads and changes the library of one account, and `ResumeStore` implements
the port `IResumeStore`, which lists, reads, makes and changes the resumes of one account. The model is the fifteen
tables that [Tables](#tables) lists. Nine of them hold user data, and `OwnedContexts` opens a context on them for one
account.

| Folder | What it holds |
|--------|---------------|
| `Persistence/` | The context `ResumeDbContext`, the owner of user data with the opener `OwnedContexts`, the filter `OwnerFilter` and the check on save `OwnerCheck`, the time convention `UtcTicksConverter`, the converters of a formatted text and of a date, `FormattedTextConverter` and `PartialDateConverter`, the mapping of the key ring `DataProtectionKeyMapping`, the database file, the provider class, the start-up step, the check `UnknownMigration`, which finds a migration of a later build, the context factory for the `dotnet ef` commands, the reader `DatabaseStatusReader`, the health check `DatabaseHealthCheck` and the log messages `DalLog` |
| `Accounts/` | The account entity `Account`, which derives from Identity's user type, the consent row `AccountConsent` and the mail stamp `AccountMailStamp`, each with its mapping class; the mapping `AccountLoginMapping` of Identity's login row, which is a type of Identity and no entity of the product; the implementations of the five account ports, `AccountStore`, `AccountSignInStore`, `AccountLinkStore`, `AccountLoginStore` and `AccountRestartStore`; the step `AccountMailQueue`, which queues an e-mail of an account; the form of a token in a link `LinkToken`; the numbers of the account store `AccountStoreOptions` and their check `AccountStoreOptionsValidator`; `AccountIdentitySetup`, which sets Identity's options from those numbers; and the token provider of the reset link `PasswordResetTokenProvider` with its options type |
| `Library/` | The store `LibraryStore`, and the mapping of the library: `ProfileMapping`, `LibraryItemMapping` for what every item has, `LibraryKindMapping`, `FlatKindMapping` and `GroupedKindMapping` for what each kind adds, and the row `LibraryCounter` with its mapping. The profile and the items are entities of the domain |
| `Resumes/` | The store `ResumeStore`; the mapping of a resume: `ResumeMapping`, `ResumeItemMapping` and `ResumeSectionMapping`; the counter `ResumeRevision` with its mapping; and the writers of the three states, `ResumeStateWriter`, `ResumeItemStateWriter` and `ResumeSectionStateWriter`. The resume and its rows are entities of the domain |
| `ChangeLog/` | The change log of user data: the change `ChangeSet` and its entries `ChangeEntry`, each with its mapping, and the two enums `ChangeScope` and `ChangedItemKind`. `ChangeCapture` makes these rows inside a save, from the scope and the action in a `ChangeStamp`, with the number of the counter `IChangeCounter` of that scope. `BeatenSaves` repeats a save that another one beat. `StateWriters` writes the states, with one `IStateWriter` for the profile, for each kind of item and for each row of a resume, and `StateText` writes a formatted text into a state |
| `Outbox/` | The store of the e-mail queue `OutboxStore`, its row `OutboxMessage`, the mapping `OutboxMessageMapping` and the state `OutboxState` |
| `Migrations/` | The migration files that EF Core scaffolds, and nothing else |

## Tables

The migration `Accounts` makes the table `account`. The migration `AccountMailAndKeys` makes the tables
`account_consent`, `account_mail_stamp`, `outbox_message` and `data_protection_key`. The migration
`AccountLogins` makes the table `account_login`. The migration `Library` makes the tables `library`, `profile`,
`library_item`, `change_set` and `change_entry`, and the migration `LibrarySections` adds the columns of nine more
kinds to `library_item`. Its `Down` deletes the items of those kinds before it drops their columns, because no build
could read them afterwards; the change log stays. The migration `Resumes` makes the tables `resume`, `resume_item`,
`resume_section` and `resume_revision`, and touches no older table. Its `Down` drops the four, so a way down loses every
resume and keeps the changes of the resumes in the log. Each table is named by its mapping class.

| Table | Mapping class | What it stores |
|-------|---------------|----------------|
| `account` | `AccountMapping` | The accounts, as Identity's user manager and its stores write them |
| `account_consent` | `AccountConsentMapping` | The proof that an account accepted one version of the terms of service or of the privacy policy: one row per account, document kind and version, with the moment of the acceptance |
| `account_mail_stamp` | `AccountMailStampMapping` | The moment an e-mail of one kind was last queued for an account: one row per account and e-mail kind |
| `account_login` | `AccountLoginMapping` | The link of an account to an identity provider: one row per link, with the provider name, the subject the provider gives the person, and the account. The row holds no address, no name and no token |
| `outbox_message` | `OutboxMessageMapping` | The e-mail queue: one row per e-mail that waits to be sent, with its kind, its account, its language, its state, the moments it was queued, is due and was last taken, and its number of attempts |
| `data_protection_key` | `DataProtectionKeyMapping` | The key ring of ASP.NET Core Data Protection: one row per key, as the XML text that Data Protection writes |
| `library` | `LibraryCounterMapping` | One row per account with the revision of its library. A save that raises the revision is refused when another one raised it since it was read |
| `profile` | `ProfileMapping` | One row per account with the name and the texts a person gives about themselves |
| `library_item` | `LibraryItemMapping`, `LibraryKindMapping`, `FlatKindMapping`, `GroupedKindMapping` | The items of an account, one row each, with the kind in a column: contacts; jobs with their roles and bullets; summaries, education entries, spoken languages, projects and certifications; skill groups with their skills, and custom sections with their items. Each field of a kind has a column of its own, which is empty in the rows of the other kinds and for a field without a value. A deleted item keeps its row with the moment it was deleted |
| `resume` | `ResumeMapping` | One row per resume with its name, its version and its moments. A deleted resume keeps its row, and the rows that belong to it |
| `resume_item` | `ResumeItemMapping` | What a resume says about one library item: whether it is in, and its place. Both can be empty. The row names the item and holds no text, no date and no name of it |
| `resume_section` | `ResumeSectionMapping` | The place of one fixed section in a resume, by the number of the section |
| `resume_revision` | `ResumeRevisionMapping` | One row per resume with the revision of it, as `library` has for the library |
| `change_set` | `ChangeSetMapping` | One row per change that a user made, numbered within what it changed |
| `change_entry` | `ChangeEntryMapping` | One row per item that a change touched, with the item before and after |

Every table except `account` and `data_protection_key` names its account by a foreign key, and its rows are deleted
with the account. In the nine tables of user data the owner also starts the primary key and every foreign key between
two rows.

### The tables of a resume

| Table | Primary key | Unique index | Names, beside the account |
|-------|-------------|--------------|---------------------------|
| `resume` | `account_id`, `id` | none | nothing |
| `resume_item` | `account_id`, `id` | `account_id`, `resume_id`, `item_id` | its resume and its library item |
| `resume_section` | `account_id`, `id` | `account_id`, `resume_id`, `section` | its resume |
| `resume_revision` | `account_id`, `resume_id` | none | its resume |

- A unique index holds one row for an item, and one for a fixed section, in one resume. `resume_item` has a second index
  on `account_id`, `item_id`, which serves the key to the library item.
- The keys to a resume and to a library item carry the owner, so the database refuses a row that names one of another
  account. They have no delete rule. A resume and an item are only marked as deleted, and a rule would remove rows that
  the change log never sees. The deletion of an account removes the rows of all tables in one statement, and such keys
  do not stand in its way.
- Only `resume` has the filter `deleted`. The rows of a deleted resume stay stored, so a query reaches them through a
  resume that it has read.
- The sections of a resume have one order that stands in two tables. A fixed section has its place in
  `resume_section`. A custom section is a library item, so its place is the `position` of its row in `resume_item`.
  The places of both count in one sequence, and no column holds a number or an id by turns.

The key of `account_login` is the provider name with the subject, so a subject belongs to one account. A unique
index on the account with the provider name gives an account one link of a provider. The display name that
Identity's login row has is not mapped, so the table has no column for it. `AccountLoginTableTests` in the
integration tests enforce the table, the key, the index and the delete with the account.

## Allowed dependencies

- `ResumeConstructor.Core.DAL.Abstractions`
- `ResumeConstructor.Core.Domain`

DAL never references API, Application or CompositionRoot.

DAL is the only project that references an EF Core package, which is any package whose name contains
`EntityFrameworkCore`. It references four: the SQLite provider `Microsoft.EntityFrameworkCore.Sqlite`; the
design-time package `Microsoft.EntityFrameworkCore.Design`, as a private asset;
`Microsoft.AspNetCore.Identity.EntityFrameworkCore`, the EF Core stores of Identity; and
`Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`, the key store of Data Protection that keeps the key
ring in the database. DAL uses the framework reference `Microsoft.AspNetCore.App`, which also brings Identity's
core types and Data Protection, and adds no package for the types of the service collection, of the options, of
hosted services and of health checks.

## Rules

- It is an implementation project: its registration class `DalRegistration` is public, and the context, the
  mapping and every other hand-written type are `internal`. Only CompositionRoot and the test projects reference
  it.
- The scaffolded migration class is `public`, as EF Core writes it. It is the one public type in DAL besides the
  registration class, as
  [decision record 0004](../../../docs/decisions/0004-scaffolded-migrations-are-generated-code.md) states.
- EF Core types stay inside DAL. No port of `DAL.Abstractions` names one, and no other product project
  references an EF Core package.
- Identity stays inside DAL too, as
  [decision record 0005](../../../docs/decisions/0005-accounts-on-identity-inside-dal.md) states. `AddDal`
  registers Identity's user manager for `Account` with the EF Core stores on `ResumeDbContext`, Identity's
  default token providers, which make the verification link, and `PasswordResetTokenProvider`, which makes the
  reset link under the provider name `PasswordReset`. Nothing else of Identity is added: no roles, no sign-in
  manager, no cookie scheme and no endpoint. Identity's stores take the scoped context, which the registration of
  the context factory also adds. No type of Identity is named outside DAL; that is a review item.
- The numbers of Identity come from the section `Account` of the settings, through `AccountStoreOptions`: the
  iteration count of the password hash (`PasswordHashIterations`), the lockout (`LockoutMaxFailedAttempts`,
  `LockoutDuration`) and the lifetimes of the two links (`VerificationLinkLifetime`, `ResetLinkLifetime`).
  `AccountIdentitySetup` sets them on Identity's options, in one place. `AccountStoreOptionsValidator` checks them
  when the host starts: a count or a time span that is not greater than zero, which is also what a missing
  setting gives, stops the start with an error that names the setting and never its value. Identity requires one
  account per address. It checks no rule of a password and no character of a user name, because the user name is
  the address. `IdentitySettingsTests` in the integration tests enforce the numbers.
- The five account adapters are scoped, on the user manager and the context of the request. Two of them,
  `AccountLoginStore` and `AccountRestartStore`, write a log line, for a try of a change that was not stored: it holds
  the number of the try and the kind of the error. So no password, no token and no subject reaches a log through an
  adapter. `AccountSignInStore` checks a
  password with the password hasher and not with the user manager's own check, because that check renews the
  security stamp when it stores a stronger hash and would end every session of the account; the adapter stores
  the stronger hash itself and keeps the stamp. A check of an address that has no account still verifies one
  hash. A locked account is rejected like an address that has no account, whatever the password is: the given
  password is verified against the hash of the account once, the result is not looked at, and nothing is stored.
  `AccountLinkStore` judges a reset token
  first, hashes the new password before any write, and stores the hash, a new security stamp, the verified flag
  and the cleared lock in one write. When another request changed the account in between, both adapters read the
  account again and try again, a fixed number of times, and so does the change of the language in
  `AccountStore`. `AccountSignInStoreTests`, `AccountLinkStoreTests` and `LanguageConcurrentWriteTests` in the
  integration tests enforce this.
- `AccountLoginStore` is the only class that finds an account by a link and that changes the ways into an
  account that exists. It finds an account by the provider name and the subject through the user manager's login
  lookup, and no member of it looks an account up by an address. Every change of the ways into an account is one
  try that is repeated, a fixed number of times: the account row is read first, then its links; the change is
  judged on what was read; the security stamp of the session that asks is compared with the one that was read;
  and the user manager stores the change only on the version of the account row that was read, so a password
  reset in between is never overtaken. A try that another request beat stores nothing, clears the context of the
  request and is made again, so the rule that an account keeps a way in is judged again on the stored state. Two
  requests that remove the password and the link of one account at the same moment therefore leave one of the
  two. The user manager's own add of a login does not renew the security stamp, so the adapter stores the link
  and a new stamp in one transaction. A row that the database refuses, because another request stored a link in
  between, is a beaten try too and ends as an answer of the port, not as an error. Removing a link, adding a
  password and removing a password renew the stamp inside the user manager's own write. `AccountLoginStoreTests`
  and `AccountPasswordStoreTests` in the integration tests enforce this.
- `AccountRestartStore` makes each of its two changes in one transaction, as a try that is repeated a fixed
  number of times. A try reads the account, judges it on what was read, and writes through the user manager on
  the version of the account row that was read. A try that another request beat, or whose row the database
  refuses, stores nothing, clears the context of the request and is made again, so an account that was verified
  in between is judged as verified and is left as it is. The restart of a sign-up removes the password through
  the user manager, which renews the security stamp and stores the new language in the same write, also for an
  account that has no password; it deletes the consent rows and adds the given ones; and it moves the mail
  stamp of the verification e-mail and adds the queue row only when the stamp is at least the given interval
  old or the account has none. It applies
  that rule itself, inside its transaction, and does not go through the mail step of `AccountStore`, which opens
  a transaction of its own. Making a linked account deletes the unverified account of the address through the
  user manager, so the database removes its consents, its mail stamps, its queue rows and its links with it,
  and then stores the new account, its consents and its link; it is the one other class that adds a link. A
  verified account that holds the address, and a subject that another account holds, end as answers of the port
  with nothing stored. `AccountRestartStoreTests` in the integration tests enforce this.
- Identity counts the lifetimes of the two links and the time of a lock on the system clock, not on the injected
  `TimeProvider`. It is the one exception of the [time rule](../../../docs/code-architecture.md#time).
- The account entity `Account` derives from Identity's user type, whose setters are public. It is the one
  exemption of the entity rule of the
  [type rules](../../../docs/code-architecture.md#type-rules), and it is `internal`. Every other entity follows
  the rule. The key entity `DataProtectionKey` is a type of the Data Protection package and no entity of the
  product.
- A row of the e-mail queue holds the kind of the e-mail, the account and the language, and no token, no link and
  no address, as
  [decision record 0006](../../../docs/decisions/0006-email-through-a-stored-queue-and-a-mail-port.md) states. A
  new row is pending, was never taken and has no attempt, and `OutboxMessage` has no method that changes it.
  `TimeConventionTests` fails when the table `outbox_message` gets a column beside the nine it has.
- The keys of ASP.NET Core Data Protection live in the table `data_protection_key`, under the fixed application
  name `resume-constructor`. Every host on the same database therefore reads what another one protected, and a
  host on another database does not. The name is part of the purpose of every key, so it never changes: with
  another name nothing that was protected before can be read. On the local run the keys are not encrypted at
  rest, and a host that starts on a new database logs one warning that says so.
  [Decision record 0005](../../../docs/decisions/0005-accounts-on-identity-inside-dal.md) states why the keys are
  in the database. `KeyRingTests` in the integration tests enforce the table and the sharing.
- `AddDal` adds the key ring after the start-up step that migrates the database: hosted services start in the
  order they were added, and the key table has to exist before Data Protection reads it. `ResumeDbContext` names
  one entity set, `DataProtectionKeys`, because the key store asks its context for it. Every other entity is
  reached through `Set<T>()`.
- An entity is mapped by a mapping class of its own, beside it, and `ResumeDbContext` applies every mapping class
  of the assembly, so a new entity does not change the context. The mapping names the table, every column, the
  key, every index and every foreign key in snake_case; no naming package is used, and no name is left to a
  default of the provider.
- User data belongs to one account, as
  [decision record 0008](../../../docs/decisions/0008-user-data-belongs-to-one-account.md) states, and
  [User data](../../../docs/user-data.md) says what a new table needs. A class that reads or writes user data opens
  its context with `OwnedContexts`. `ResumeDbContext` puts the filter of `OwnerFilter` on every entity that implements
  `IOwnedEntity`, and no mapping class writes that filter; both forms of its save run `OwnerCheck` first. Contexts are
  not pooled. `OwnedContextTests`, `OwnedSaveTests` and `OwnedModelTests` in the integration tests enforce this.
- A change is stored together with its record, as
  [decision record 0009](../../../docs/decisions/0009-library-items-and-the-change-log.md) states. It belongs to one
  scope: a kind of scope of `ChangeScope` with an id. There are two kinds: the library with the number 1, whose id is
  the id of the account, and a resume with the number 2, whose id is the id of the resume. Each scope has a counter, a
  row whose class implements `IChangeCounter`: `LibraryCounter` for a library and `ResumeRevision` for a resume. The
  revision of the counter is the number of the last change of the scope, so each resume has a sequence of its own.
- Three kinds of `ChangedItemKind` are rows of a resume and no kinds of library items: 101 is the resume, 102 what it
  says about an item and 103 the place of a fixed section. A state holds every stored field, and a missing tick or
  place is written as `null`. Only the resume itself can be marked as deleted, so only its entry can have no state
  after. The counter is a table of its own and no column of `resume`, because the log would otherwise record the
  resume at every tick.
- Both forms of the save of `ResumeDbContext` run `ChangeCapture` after `OwnerCheck`. It finds the counter by the
  owner, the scope and the scope id of the `ChangeStamp`, raises its revision and adds one change with one entry for
  each row that was touched. Counters of other scopes in the same context stay as they are. It throws, and nothing is
  stored, when nobody named an action with `BeginChange`, when the context does not hold the counter of the scope that
  the stamp names, when a recorded row belongs to another scope, when the save brings, changes or deletes a row of the
  log, and when other code changed the revision of a counter or deletes a counter. So a context whose save failed
  cannot be saved again. `ChangeLogTests`, `LibrarySaveTests` and `ResumeSaveTests` in the integration tests enforce
  this.
  [User data](../../../docs/user-data.md#adding-a-kind-of-library-item) says what a new kind of item needs.
- `BeatenSaves` is the one loop for a save that another save of the same scope beat. The change is then made again on
  fresh rows, five times at most, because of saves at one moment at least one is stored. A save is beaten when the
  counter has another revision than the one it read, when the number of its change is taken, or when another save made
  the first counter. EF Core writes the change before the counter, so the taken number is the usual sign. Each beaten
  try but the last writes one log line, and the error of the last one reaches the caller. Every other failure of a save
  reaches the caller at the first try, without that line. An account that was deleted during the call ends it without
  an answer.
- Another scope joins without a change of the capture or of the loop. It needs a number in `ChangeScope`; a counter
  that implements `IChangeCounter`, with `Scope` and `ScopeId` written explicitly so the mapping finds no column for
  them, and with the revision mapped as a concurrency token; an `IStateWriter` for each kind of row, in the list of
  `StateWriters`, that gives its own `Scope`, `ScopeIdOf` and `IsDeleted`, because the answers of the interface are
  those of a library; and a store that hands one try, the question whether the account is stored, and its own log line
  to `BeatenSaves`.
- `LibraryStore` is a singleton that opens one context for each call, and one for each try of a change. A try looks for
  the account, reads the counter and then the items, runs the change of the caller, and saves. The counter comes first,
  so a save between the two reads is noticed. A change that is refused or that changes nothing is not saved. An account
  that is gone ends the call without an answer.
- `ResumeStore` works as `LibraryStore` does: it is a singleton with one context for each call and one for each try of a
  creation or a change, which it hands to `BeatenSaves`. A try reads the account, the counter of the resume, the resume,
  its rows about items, its rows about sections and then the outline of the library. The counter comes first, so a save
  between two reads is noticed. The rows come after the resume, because they have no filter for deleted rows: for a
  resume that is deleted, unknown or of another account nothing more is read, and the answer is that it is not found.
  The outline is the id, the kind and the parent of each item that is not deleted. The query makes its entries, so the
  context holds no item, and the save of a resume cannot change the library. The list is one query over the resumes
  only, the newest first and then the higher id.
- Only the creation of a resume makes its counter, with the resume in one save, as its first change. A resume without a
  counter is a fault: its read and its change end with an error, and nobody adds the counter later. The deletion of a
  resume marks the resume and leaves its counter and its rows as they are.
- Two saves of one resume at one moment both hold, because the one that is beaten is made again on the fresh rows. Two
  ticks of one item leave one row with the word of the later one. A tick raises no version, so it refuses no rename. A
  resume and the library have counters of their own, so they do not beat each other: a tick is stored also when its
  library item is deleted in between. Two creations do not beat each other either, so an account that has 199 resumes
  and makes two at one moment has 201, one more than the limit. The next creation is refused. `ResumeStoreTests` and
  `ResumeSaveTests` in the integration tests enforce this.
- EF Core writes a line at `Error` for every save and every command that fails (events 10000 and 20102), before the code
  around it can decide. A beaten save is then made again and stored, so these lines would report an error that is none.
  `DatabaseProvider.Configure` lowers both to `Debug`, for every context. A failure that stays is thrown on, and the
  exception handler of the host or the worker that catches it writes the line with the exception. The classes that
  keep an error of the database from their caller write a line of their own. `DatabaseStatusReader` answers only that
  the database is not ready, so it writes the reason. `LibraryStore`, `ResumeStore`, `AccountLoginStore` and
  `AccountRestartStore` make a beaten try again, so they write one line for it. The two account stores take every
  refusal of the database as a beaten try, whatever its cause, so their line names the cause. An account that is gone
  when `LibraryStore` or `ResumeStore` saves is an answer of the port and no failure, so it has no line.
  `LibrarySecretLogTests`, `ResumeSaveTests`, `AccountLoginStoreTests`, `AccountRestartStoreTests` and
  `ServiceStatusEndpointTests` in the integration tests prove this.
- Time has one convention: every `DateTimeOffset` of the model is stored as its UTC ticks, in a whole-number
  column, by `UtcTicksConverter`. The convention is set once, in `ResumeDbContext`, for every property of that
  type, so the database compares and orders moments, and no mapping sets a conversion of its own for a time.
  `TimeConventionTests` proves the convention for every time property of the model, and `MigrationChainTests`
  fails when the committed migrations differ from the model.
- The provider is named once, in `DatabaseProvider`. No other production class names the namespace of the
  database engine, so a change of the engine changes that class and the migrations.
- The schema changes only through committed migrations. `EnsureCreated` is never used. The files in `Migrations/`
  are committed as EF Core scaffolds them, under the rules for
  [generated code](../../../docs/code-style.md#generated-code).
- Data is read and written through EF Core queries only. Raw SQL through EF Core, the raw connection under a context
  and `EnsureCreated` are banned API (`RS0030`), also in a migration; the
  [build policy files](../../build/README.md) list the entries and the test that proves them.
- The path of the database file comes from the setting `Database:Path` only; the layer has no default of its own.
  A value that is missing, empty or only white space fails `AddDal` with an error that names the setting, so the
  host does not start. The host gives the setting a default in the Development environment only, as the
  [host's docs](../../ResumeConstructor.Core.CompositionRoot/docs/README.md) state. `DatabaseStartupTests` and
  `HostProcessTests` in the integration tests enforce this.
- The migrations are applied at every start of the host, in every environment, before the first request. A start
  that cannot migrate fails. When the file cannot be made or opened, one error line names its full path first. A
  database that holds a migration this build does not know was changed by a later build. The start applies nothing to
  it, writes the error line `2006` and lets the host come up, so it can answer that it is not ready.
- The layer's log messages are source-generated in `DalLog`, each with a fixed event id. The error line of a database
  file that cannot be made or opened has the event id `2000`. The path goes to the log only; no HTTP answer holds it.
  The line of a beaten try to save a library has the event id `2001` and the level Information. It holds the number of
  the try and no account, no item and no exception. When the database is asked whether it is ready and is not, one error
  line says why: `2002` for a database that fails, with the error of the engine, `2003` for one that cannot be opened,
  also when its file is missing, `2004` for one that lacks a migration, and `2006` for one that holds a migration this
  build does not know, with the name of that migration. The line of a try to change an account that was not stored has
  the event id `2005` and the level Information. It holds the number of the try and the kind of the error, which is a
  code of Identity, the result code of the engine or the type of the error, and no account, no address and no exception.
  The line of a beaten try to save a resume has the event id `2007` and the level Information. It holds the number of
  the try and no account, no resume and no exception.
- A class that reads or writes data takes the factory of the context and makes a short-lived context for each
  call.
- The database has a health check, `DatabaseHealthCheck`, which `AddDal` registers by hand under the name
  `database` with the tag `critical`, with no health check package. It asks `IDatabaseStatusReader`, the reader
  that the service status route asks, and names no EF Core type of its own. Its result has no description, no
  exception and no data. The tests in `IntegrationTests/Health/` enforce the name, the tag and the answer; the
  [health checks](../../../docs/code-architecture.md#health-checks) section of the code architecture states how
  the HTTP layer reads the tag.
- `PackageReferenceTests` enforces two of these rules: EF Core packages stay inside DAL, and the provider's
  namespace is named in `DatabaseProvider` only. The test host factory of the integration tests is the one other
  file that names that namespace.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
