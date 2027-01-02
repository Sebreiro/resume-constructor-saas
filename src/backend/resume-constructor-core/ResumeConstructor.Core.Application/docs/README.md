# ResumeConstructor.Core.Application

## Responsibility

The application layer: the use cases of the product. A use case is a class that implements a port of
`Application.Abstractions` and reaches stored data only through the ports of `DAL.Abstractions`.
`ApplicationRegistration.AddApplication` registers everything the layer holds, one folder per feature:

| Folder | What it holds |
|--------|---------------|
| `ServiceStatus/` | `ServiceStatusService`, which tells whether the service can read its database |
| `Account/` | The use cases of the account, one class per port: `SignUpService`, `EmailVerificationService`, `SignInService`, `SessionService`, `PasswordResetService`, `GoogleSignInService`, `GoogleSignUpService`, `GoogleConnectService` and `SignInMethodsService`. With them the rules of the values of an account request (`AccountRules`), the settings of those rules and of the document versions (`AccountOptions`, `DocumentOptions`, each with its validator), and `AccountMailRequest`, through which a use case queues an e-mail a user asks for |
| `Mail/` | What turns a row of the e-mail queue into a sent e-mail: the settings of the sender and of the public address of the app, the texts of the e-mails, the builder of their links, the composer of an e-mail, the sender that runs one pass over the queue, the delay between two tries of a failed e-mail, the signal by which a use case tells the worker of a queued e-mail, and the hosted worker that runs a pass after each wait on the signal |
| `Library/` | The use cases of the library of an account, one class per port: `LibraryService`, `ContactService`, `JobService`, `RoleService`, `BulletService`, `SummaryService`, `EducationService`, `SpokenLanguageService`, `ProjectService`, `CertificationService`, `SkillGroupService`, `SkillService`, `CustomSectionService` and `CustomItemService`. With them `LibraryChangeRunner`, the one way of a change to the store; the mapping between the items of the domain and the DTOs: `LibraryMapping` for the whole library, the profile, the contacts and the jobs with what stands under them, `FlatItemMapping` for the summaries, the education entries, the spoken languages, the projects and the certifications, `GroupedItemMapping` for the skill groups and the custom sections with what stands under them, `TextRunMapping` for the runs of every formatted text and `LanguageLevelMapping` for the level of a spoken language, the last two in both directions; `LibraryFieldPaths`, which names a broken rule by its path in the request, also for a resume; `IdListCheck`, the check of a list of ids with a bound and a path of its caller; and `LibraryRegistration` |
| `Resumes/` | The eight use cases of the resumes of an account, all in `ResumeService`, which implements `IResumeService`; and `ResumeMapping`, the mapping between the resumes of the domain and the DTOs |

The use cases of the account answer what happened and nothing more. They make no session and end none: the HTTP
layer sets and deletes the session cookie. None signs anybody in, and none writes a log line, so no address, no
password and no token reaches a log through them.

- `SignUpService` checks the fields, then the version names of the two documents against `Documents:TermsVersion`
  and `Documents:PrivacyVersion`, and only then asks the account port to store the account with its consents. A
  sign-up for an address that already has an account ends like one for a new address, and the owner of the
  address is told by e-mail. An account whose address is verified is not changed and gets "you already have an
  account". An account whose address is not verified belongs to nobody yet, so the use case asks the restart
  port to start its sign-up again: the stored password is removed and the password of the request is not
  stored, every earlier verification link stops working, the consents and the language are those of the
  request, and the verification e-mail is queued again. So no password of an account that two sign-ups touched
  survives. An account that was verified while the request ran is treated as a verified one.
- `EmailVerificationService` uses the token of a verification link through the link port, and takes the request
  for the verification e-mail again: only an account whose address is not verified gets one. After a
  verification it asks the login port for the ways into the account. An account with no password and no link
  of Google gets the reset-password e-mail, so whoever reads the mailbox sets the password; the outcome of the
  verification is the same either way.
- `SignInService` asks the sign-in port to check the password, which also counts the wrong ones and locks an
  account. An address without an account, a wrong password and a locked account are one outcome. An address
  of more than 254 characters and a password longer than `Account:PasswordMaxLength` get that outcome without
  the port being asked, so no password is hashed for a value that no account can have.
- `SessionService` reads what a session shows of its account, changes the language of the account, and compares
  the security stamp of a session with the stored one.
- `PasswordResetService` takes the request for the reset e-mail, which every account gets, verified or not, and
  sets a new password with the token of a reset link. It checks the rules of the password first, so a password
  that breaks one does not spend the link.
- `GoogleSignInService` starts and finishes a sign-in with Google through the identity port of
  `Integration.Abstractions`, and names no provider. `StartAsync` asks the port for the address the browser is
  sent to, with the state, the nonce and the PKCE verifier the caller keeps for that browser. `CompleteAsync`
  redeems the code the browser came back with and applies the
  [linking rule](../../../docs/code-architecture.md#the-linking-rule), which reads from top to bottom in that
  one method. An account that stores a link to the subject of the Google account is the account of the sign-in:
  it is found by the subject, never by an e-mail address, and it is opened whatever Google says about the
  address, but never while its own address is not verified. Without a link, an address that Google does not call
  verified makes nothing, an account whose address is verified and equals the address of Google is neither
  opened nor linked, and anything else starts a sign-up. The use case only reports that: it makes no account and
  links nothing. It neither asks nor changes the lockout after wrong passwords, which belongs to the password,
  and it takes the security stamp of the account from the sign-in port for the session the HTTP layer makes. It
  then looks the link up once more and ends as `Failed` when the link is gone, so a disconnect that commits
  while the sign-in runs leaves no session behind.
- `GoogleSignUpService` finishes a sign-up with Google: it makes the account once the visitor accepts the two
  documents. Who signs up reaches it from the caller, which kept what Google said for the browser; nothing of
  it comes from a request body. Its checks run in this order, and the first that fails ends the sign-up with
  nothing stored:
  1. Who signs up can be kept: the subject of the Google account is not empty and not longer than 255
     characters, the length a stored link holds, and the address without the blanks around it keeps the rule
     of `AccountRules`. Otherwise the outcome is `Expired`.
  2. The rules of the fields, every broken one reported, in the order of the form: the acceptance of the two
     documents (`Required` on `AcceptsDocuments`) and the language code by `AccountRules.CheckLanguage`.
     Otherwise the outcome is `Invalid`.
  3. The version names of the two documents equal those of `DocumentOptions`. Otherwise the outcome is
     `DocumentsChanged`.

  Then it makes the id of the account, a version 7 Guid, and the creation time from the injected clock, and
  calls the data access layer once: `IAccountRestartStore.CreateLinkedAsync` makes the account with a verified
  address and no password, its two consents and its link to the Google account in one transaction, and in the
  same transaction deletes an account that holds the address without a verified address. When the store
  answers that an account with a verified address holds the address, or that the Google account is linked
  already, nothing was made or changed and the outcome is `Expired`. For a made account the use case reads
  the security stamp from the sign-in port, for the session the HTTP layer makes, and the outcome is
  `Created`. It sends no e-mail, queues none and does not tell the mail worker: Google vouches for the
  address, so there is nothing to verify. It writes no log line, so the subject of a Google account reaches no
  log.
- `GoogleConnectService` links a Google account to the account of a signed-in user, as a second way in. The
  caller passes the id of the account and the security stamp of the session, and the link goes to that account
  and to no other. `CheckAsync` tells, before the browser is sent to the identity provider, whether the account
  may start a connect: an account that has a Google link may not (`AlreadyConnected`), and it stores nothing.
  `ConnectAsync` redeems the code through the identity port and asks `IAccountLoginStore.AddLoginAsync` to store
  the link by the subject of the Google account. The
  [linking rule](../../../docs/code-architecture.md#the-linking-rule) of a sign-in is not applied: a connect
  compares no address. Of the identity the provider vouches for, only the subject is read, so neither an equal
  nor a different address, nor what Google says about the address, changes an outcome. The user proves the
  account by the session and the Google account by the sign-in at Google.
  - A code the provider does not redeem for a person, and a subject that is empty or longer than 255
    characters, is the outcome `Failed`, with nothing stored.
  - A stored link is the outcome `Connected` with the new security stamp of the account, with which the HTTP
    layer issues the session of the caller again.
  - The login port judges on the stored rows at the moment of the change, and its outcome is the outcome of the
    connect: a Google account that another account holds is `GoogleInUse`, and an account that got a Google link
    since the start is `Connected` without a stamp and without a change when that link is to this same Google
    account, and `Failed` otherwise. A session whose security stamp is outdated at that moment, as after a
    password reset during the trip, is `SessionOutdated`, and nothing is stored.
  - The use case signs nobody in, makes no account, sends no e-mail and writes no log line, so no subject and
    no value of a connect reaches a log.
- `SignInMethodsService` tells which ways to sign in an account has, and changes them. A way in is a password
  or a link to a Google account; the link of a reset e-mail is not one. It reads the ways in through
  `IAccountLoginStore` of `DAL.Abstractions` and decides first, so the caller gets a clear outcome, and then
  asks that port to make the change.
  - `SetPasswordAsync` checks the new password with `AccountRules.CheckPassword` and the lengths of
    `AccountOptions`, the rule of a sign-up, before it reads anything: a password that breaks the rule is the
    outcome `Invalid` with one field error. It judges nothing else of the password and changes none of its
    characters. Only an account without a password gets one: an account that has a password keeps it, and the
    outcome is `PasswordAlreadySet`, so a password that exists changes only through a reset link.
  - `RemovePasswordAsync` leaves an account without a password as it is, with the outcome `NothingToRemove`,
    and refuses to remove a password that is the last way in, with the outcome `LastWayIn`.
  - `DisconnectGoogleAsync` does the same from the other side: it leaves an account without a Google link as
    it is, with the outcome `NothingToRemove`, and refuses to remove a link that is the last way in, with the
    outcome `LastWayIn`. A link that is removed frees the Google account, which can be connected again.
  - The last-way-in rule is checked twice. The use case checks it on the ways in it read, and
    `IAccountLoginStore.RemovePasswordAsync` and `RemoveLoginAsync` check it again on the stored row at the
    moment of the change. The outcome of the port wins: `WouldLeaveNoWayIn` becomes `LastWayIn`,
    `PasswordNotSet` and `NotLinked` become `NothingToRemove`, and `PasswordAlreadySet` of `AddPasswordAsync`
    stays `PasswordAlreadySet`. So two changes that arrive at the same moment, also the removal of the password
    and the disconnect, cannot leave an account without a way in.
  - Each change passes the security stamp of the session to the port. A stamp that is outdated at the moment of
    the change, as after a password reset, is the outcome `SessionOutdated`, and nothing is stored.
  - A change that is made is the outcome `Done` with the new security stamp of the account, which ended every
    session of the account. The HTTP layer issues the session of the caller again with that stamp. Every other
    outcome stored nothing. The use case sends no e-mail and queues none.

A request for an e-mail ends alike for an address with an account and for one without, and an account gets an
e-mail of one kind at most once in `Account:MailInterval`.

The worker is the one hosted service of the layer. It waits on `OutboxSignal` before every pass, also the first,
with the poll time (`Mail:PollInterval`) as the time-out, so it runs no pass when the host starts. A use case
that queued an e-mail calls `Notify()` after the row is stored, and the worker runs a pass at once: the sign-up
does, for a new address and for a known one, and `AccountMailRequest` does for the verification e-mail that is
sent again and for the reset e-mail. The sign-up also notifies after every restart of an unverified account:
the restart port does not tell whether the mail interval held the e-mail back, and a pass that finds no row
sends nothing. Without a notification the worker runs a pass at every time-out, so the
poll remains as the fallback. The signal is one object for the whole host and holds no row, no
account and no address; a notification before a wait is kept, and several count as one.

A pass gives back the rows taken longer ago than `Mail:TakeTimeout`, takes up to twenty due rows one by one,
makes the token of each e-mail when it composes it, hands the e-mail to the mail port and deletes the row. A pass
that fails is a warning, and the worker goes on.

An e-mail that the mail port does not take is tried again. Its row becomes pending with a due time of now plus a
delay, and no pass takes it before that time. `RetryDelay.For` gives the delay: `Mail:RetryBaseDelay` after the
first failed try and twice as long after every later one, never above one hour. The try that fails as number
`Mail:MaxAttempts` parks the row: no pass finds a parked row again, and the product does not send its e-mail.
The user asks for a new e-mail; looking at parked rows is a task of the operator. A row whose e-mail was sent and
whose delete failed stays taken and is sent again after the time-out, so an e-mail leaves at least once.

Only a failure of the mail port is a failed send. Composing an e-mail reads the account and makes the token of
its link through the account port, before anything is handed to the mail port. A failure there is a failure of
the stored data, as one of the queue is: it ends the pass with the warning, and the row is neither delayed nor
parked. The row stays taken, and a later pass gives it back after `Mail:TakeTimeout`, as it does for every
taker that did not finish; the count of the take stays, as it does there.

The use cases of the library change what an account wrote about itself. `AddApplication` registers
them through `LibraryRegistration.AddLibrary`. They reach the stored library through the port `ILibraryStore` alone.

Each use case is given the id of the account by its caller, as the first argument. Its checks run in this order, and
the first that fails ends it with nothing stored:

1. The values keep the rules of the domain. Otherwise the outcome is `Invalid` with every broken rule. An order is
   checked here too: it has at least one id, no id twice and at most 200 ids.
2. The library the request names is the one of the account. Only the save of the profile and the add of an item
   without a parent name a library, because no item in the request does it for them: a contact, a job, a summary,
   an education entry, a spoken language, a project, a certification, a skill group and a custom section. Otherwise
   the outcome is `NotFound`, and the store is not asked. So a form that was opened under another account stores
   nothing.
3. The account exists. Otherwise the outcome is `AccountGone`.
4. The item, or the parent of a new item or of an order, is in the library. Otherwise the outcome is `NotFound`.
5. The item has the version the user saw (`ItemChanged`), the role is not the only one of its job (`LastRole`), the
   order names the whole list (`OrderChanged`), and the list and the library have room (`ListFull`, `LibraryFull`).

The rules come before every lookup, so wrong values get the same answer for an id of the account, for an id of
another account and for an id that no item has. An id that never existed, a deleted one and one of another account
are one outcome.

`LibraryChangeRunner` takes the third check and what follows to `ILibraryStore.ChangeAsync`, as a function that
changes the library. **The store can run that function several times**, each time on a library it read again, when
another save came in between. So the function has no effect outside the library it is given, and the id and the time
of creation of a new item are made once, with `NewSeed`, before the store is asked.

The steps of an add, of an edit, of a deletion and of an order are written once in the runner, for every kind of
item: `AddAsync` for an item without a parent, `AddUnderAsync` for one under another item, `EditAsync`,
`DeleteAsync` and `ReorderAsync`. They hold the first two checks too, and they make the seed. A service of a kind
says only what is different: the action, the check of its values and the mapping of its answer. Two use cases have
steps of their own: the add of a job checks a job and its first role together and makes two seeds, and the save of
the profile makes no item.

A job, a role, a skill group and a custom section are deleted with everything under them, in one change. A job keeps
its last role; a skill group and a custom section may be empty, so their last child can be deleted, and the read gives
an empty one with an empty list. `GroupedKindUseCaseTests` in the integration tests proves it for these two kinds and
for what stands under them.

A level of a spoken language that is missing, or that is no level, goes to the domain as nothing and is refused
there. A stored level without a name stops the answer. So no level is ever shown or stored in place of another.
`FlatKindUseCaseTests` in the integration tests proves it, with the use cases of the five kinds of
`FlatItemMapping`.

A change whose values are the stored ones is `Done`, and the version stays. An addition and an edit answer the
stored item, read after the change. A deletion and an order answer no item.

No class of `Library/` takes a logger, so no name, no contact and no text of a library reaches a log through it.
`WorkUseCaseTests`, `FlatKindUseCaseTests` and `GroupedKindUseCaseTests` in the integration tests look for them in
the log of a host at every level.

The use cases of the resumes change what one resume says about the library, and never the library. They reach the
stored resumes through the port `IResumeStore` alone. `AddApplication` does not register `ResumeService` yet: no class
stands behind that port, and a host that checks its services at the start would not start. The change that adds the
store registers both.

`ResumeService` reads the list and one resume, makes, renames and deletes a resume, ticks items or leaves them out, and
puts a list of items or all sections into another order. Every change answers the whole stored resume, but the
deletion, which answers none. The checks run in this order, and the first that fails ends the use case with nothing
stored:

1. The values. Otherwise the outcome is `Invalid`, and the store is not asked:
   - a name of a resume is required and has at most 200 characters (path `name`);
   - a tick names at most 500 items and an order of items at most 200 (path `itemIds`), and an order of the sections has
     at most 207 places (path `sections`): the seven fixed sections and 200 own ones;
   - each of these lists has an entry and none twice. A place names exactly one section, a fixed one by its name or an
     own one by its id; a place with neither, with both or with a section that does not exist is refused.
2. The library a new resume is made for is the one of the account. Otherwise the outcome is `NotFound`, and the store
   is not asked.
3. The account exists. Otherwise the outcome is `AccountGone`. The read of one resume cannot tell it, so it ends as
   `NotFound`.
4. The account has the resume, and the library every item the request names. Otherwise the outcome is `NotFound`. A
   resume of another account, a deleted one and one that never was end alike.
5. The resume has the version the user saw, for a rename and a deletion (`ItemChanged`); an order names one whole list
   or every section (`OrderChanged`); and the account has fewer than 200 resumes, for a new one (`ListFull`).

The bounds of a list are constants of `ResumeLimits` in the domain, and the use case is the only place that checks
them. The use cases hold no rule of what a resume shows: an item that is put in under one that is not is stored as it
was sent.

**The store can run a change several times**, as the one of the library. So `ResumeService` makes every id before it
asks the store: the id of a new resume, and a row id for each entry of a tick or of an order. An id whose item has a
row already is dropped. The moment of a creation and of a deletion is the one the store gives to the run.
`ResumeUseCaseTests` in the integration tests proves it on a store in memory that runs each change twice.

## Allowed dependencies

- `ResumeConstructor.Core.Application.Abstractions`
- `ResumeConstructor.Core.DAL.Abstractions`
- `ResumeConstructor.Core.Domain`
- `ResumeConstructor.Core.Integration.Abstractions`

Application never references API, DAL, a mail adapter or CompositionRoot.

The project uses the framework reference `Microsoft.AspNetCore.App` and adds no package for the types of the
service collection, of options, of hosted services and of health checks.

## Rules

- It is an implementation project: its only public type is `ApplicationRegistration`, and everything else is
  `internal`. Only CompositionRoot and the test projects may reference it.
- It uses no infrastructure type: no EF Core type, and no database, HTTP or file-system type. What it needs from
  the database it asks through a port of `DAL.Abstractions`, and an e-mail leaves through the mail port of
  `Integration.Abstractions`. The texts of the e-mails are embedded in the assembly and read as a resource of the
  assembly, which is not the file system.
- It references no EF Core package. `PackageReferenceTests` fails when its project file names one.
- A use case answers with the DTOs and the enums of `Application.Abstractions`, never with a type of the HTTP
  contract.
- A use case gets its dependencies through its constructor and never resolves a service from `IServiceProvider`
  (`RS0030`). `OutboxWorker` is the one place of the layer that opens a scope: it lives as long as the host, and
  each pass needs services that are made per unit of work. Its constructor, its field and the method that opens
  the scope carry a `[SuppressMessage]` with that reason, the exemption that
  [0001 Layer graph](../../../docs/decisions/0001-layer-graph.md) records for a hosted service.
- Every link of an e-mail is built by `MailLinkBuilder` from the setting `App:PublicAddress` and from nothing of
  a request: no header and no address of a request shapes a link. The account id and the token of a link stand in
  the fragment of the address, after `#`, never in the path or the query. A host whose setting is missing, or is
  not an absolute `http` or `https` address without a path, a query and a fragment, does not start, and neither
  does a host outside the Development environment whose address is an `http` address. `MailSettingsTests` in
  the integration tests enforce it.
- A host without `Mail:SenderName` or `Mail:SenderAddress`, or with a time or a count of the section `Mail` that
  is not greater than zero, does not start. Every such failure names the setting and never its value.
- A host whose `Account:PasswordMinLength` is below one, whose `Account:PasswordMaxLength` is below the least
  length, whose `Account:MailInterval` is negative, or whose version name of a document is missing or blank, does
  not start either. The
  [host's document](../../ResumeConstructor.Core.CompositionRoot/docs/README.md#settings) lists every setting.
- The rules of a password and of a language code are written by hand in `AccountRules`, which holds no state and
  reads no setting: the lengths of a password are arguments. What an e-mail address is, `AccountRules` asks
  `EmailAddress` of the Domain project, and it names the field error for the answer.
- The texts of the e-mails are the files `Mail/Texts/<language>.json`, plain text with no markup, one file per
  language with the same keys: `verifyEmail`, `resetPassword` and `accountExists`, each with `subject` and `body`.
  A language without a file gets the English texts. A new language is a new file and no code.
- Its log messages have the event ids from 3000 to 3999; `MailLog` holds 3000 (a pass failed, a warning), 3001
  (one e-mail could not be sent and is tried again, a warning), 3002 (an e-mail was handed to the mail port) and
  3003 (an e-mail was parked after its last try, an error, because only a person can act on it). No message holds
  an e-mail address, a subject, a token or a link; a message names a row of the queue by its id. The lines of a
  failed try and of a parked e-mail name the type of the failure and leave out its text, because the failure of a
  mail adapter can name the recipient.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
