# ResumeConstructor.Core.Application

## Responsibility

The application layer: the use cases of the product. A use case is a class that implements a port of
`Application.Abstractions` and reaches stored data only through the ports of `DAL.Abstractions`.
`ApplicationRegistration.AddApplication` registers everything the layer holds, one folder per feature:

| Folder | What it holds |
|--------|---------------|
| `ServiceStatus/` | `ServiceStatusService`, which tells whether the service can read its database |
| `Account/` | The use cases of the account |
| `Mail/` | What turns a row of the e-mail queue into a sent e-mail: the settings of the sender and of the public address of the app, the texts of the e-mails, the builder of their links, the composer of an e-mail, the sender that runs one pass over the queue, the delay between two tries of a failed e-mail, the signal by which a use case tells the worker of a queued e-mail, and the hosted worker that runs a pass after each wait on the signal |

The worker is the one hosted service of the layer. It waits on `OutboxSignal` before every pass, also the first,
with the poll time (`Mail:PollInterval`) as the time-out, so it runs no pass when the host starts. A use case
that queued an e-mail calls `Notify()` after the row is stored, and the worker runs a pass at once; today the
sign-up does, for a new address and for a known one. Without a notification the worker runs a pass at every
time-out, so the poll remains as the fallback. The signal is one object for the whole host and holds no row, no
account and no address; a notification before a wait is kept, and several count as one.

A pass gives back the rows taken longer ago than `Mail:TakeTimeout`, takes up to twenty due rows one by one,
makes the token of each e-mail when it composes it, hands the e-mail to the mail port and deletes the row. A pass
that fails is a warning, and the worker goes on.

An e-mail that cannot be composed or sent is tried again. Its row becomes pending with a due time of now plus a
delay, and no pass takes it before that time. `RetryDelay.For` gives the delay: `Mail:RetryBaseDelay` after the
first failed try and twice as long after every later one, never above one hour. The try that fails as number
`Mail:MaxAttempts` parks the row: no pass finds a parked row again, and the product does not send its e-mail.
The user asks for a new e-mail; looking at parked rows is a task of the operator. A row whose e-mail was sent and
whose delete failed stays taken and is sent again after the time-out, so an e-mail leaves at least once.

## Allowed dependencies

- `ResumeConstructor.Core.Application.Abstractions`
- `ResumeConstructor.Core.DAL.Abstractions`
- `ResumeConstructor.Core.Integration.Abstractions`

Application never references API, DAL, a mail adapter or CompositionRoot. The layer graph also allows the domain
project; it joins this list in the change that creates the project.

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
  not an absolute `http` or `https` address without a path, a query and a fragment, does not start.
- A host without `Mail:SenderName` or `Mail:SenderAddress`, or with a time or a count of the section `Mail` that
  is not greater than zero, does not start. Every such failure names the setting and never its value.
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
