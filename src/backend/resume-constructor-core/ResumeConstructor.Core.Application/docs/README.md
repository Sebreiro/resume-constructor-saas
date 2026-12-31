# ResumeConstructor.Core.Application

## Responsibility

The application layer: the use cases of the product. A use case is a class that implements a port of
`Application.Abstractions` and reaches stored data only through the ports of `DAL.Abstractions`.
`ApplicationRegistration.AddApplication` registers everything the layer holds, one folder per feature:

| Folder | What it holds |
|--------|---------------|
| `ServiceStatus/` | `ServiceStatusService`, which tells whether the service can read its database |
| `Account/` | The use cases of the account |
| `Mail/` | What turns a row of the e-mail queue into an e-mail: the settings of the sender and of the public address of the app, the texts of the e-mails, the builder of their links and the composer of an e-mail |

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
  (`RS0030`).
- Every link of an e-mail is built by `MailLinkBuilder` from the setting `App:PublicAddress` and from nothing of
  a request: no header and no address of a request shapes a link. The account id and the token of a link stand in
  the fragment of the address, after `#`, never in the path or the query. A host whose setting is missing, or is
  not an absolute `http` or `https` address without a path, a query and a fragment, does not start.
- A host without `Mail:SenderName` or `Mail:SenderAddress`, or with a time or a count of the section `Mail` that
  is not greater than zero, does not start. Every such failure names the setting and never its value.
- The texts of the e-mails are the files `Mail/Texts/<language>.json`, plain text with no markup, one file per
  language with the same keys: `verifyEmail`, `resetPassword` and `accountExists`, each with `subject` and `body`.
  A language without a file gets the English texts. A new language is a new file and no code.
- Its log messages have the event ids from 3000 to 3999. No message holds an e-mail address, a subject, a token
  or a link; a message names a row of the queue by its id.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
