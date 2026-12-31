# ResumeConstructor.Core.Integration.MailCatcher

## Responsibility

The mail adapter of local runs and tests. `LocalMailCatcher` implements the mail port `IMailSender` of
[Integration.Abstractions](../../ResumeConstructor.Core.Integration.Abstractions/docs/README.md): it sends
nothing over a network and writes each e-mail as one text file into a folder, where a developer opens it and a
test reads it. `MailCatcherRegistration.AddMailCatcher` registers the catcher as the mail port, one for the whole
host, with its settings, the check of them and the health check of the catcher.

## Allowed dependencies

- `ResumeConstructor.Core.Integration.Abstractions`

The catcher never references API, Application, DAL or CompositionRoot. It uses the framework reference
`Microsoft.AspNetCore.App` for the types of the service collection, of the options, of the host environment and
of the health checks, and adds no package: no mail package, no health check package and no EF Core package.

## Rules

- It is an implementation project: its only public type is `MailCatcherRegistration`, and everything else is
  `internal`. Only CompositionRoot and the test projects may reference it.
- It is for local runs and tests. It is the only mail adapter so far, and a host uses it only by name: the
  setting `Mail:Adapter` must be `LocalCatcher`, the constant `MailCatcherRegistration.AdapterName`. The setting
  has a default in the Development environment only, so a host of another environment has to be given the name
  on purpose.
- The folder comes from the setting `MailCatcher:Folder` only; the project has no default of its own. A relative
  path is resolved against the content root of the host, as the database path is. The catcher makes the folder
  when it is missing.
- The settings are checked when the host starts, by `MailCatcherOptionsValidator`. A host whose `Mail:Adapter`
  is not `LocalCatcher`, or whose `MailCatcher:Folder` is missing, empty or only white space, does not start, and
  the error names the setting.
- One e-mail is one file, UTF-8 without a byte order mark. The file has four header lines in this order, each
  ended by a line feed, then one empty line, then the body:

  ```text
  To: <recipient>
  From: <sender name> <<sender address>>
  Subject: <subject>
  Language: <language code>

  <body>
  ```

- A header value never starts a header line of its own: every carriage return and every line feed in the
  recipient, the sender name, the sender address, the subject and the language is written as one space. The body
  is written as it was given.
- The file name is the UTC time of the injected clock as `yyyyMMddTHHmmssfffffff`, a hyphen, a new Guid without
  hyphens, and `.txt`. The names sort by the time of the clock, so e-mails sent at different times of the clock
  are read in sending order.
- A file is whole when it has its final name: the catcher writes under a name that ends in `.part`, in the same
  folder, and renames the file when it is written. A reader takes only `*.txt`.
- The catcher never deletes a file. The folder is local data, which the user may empty.
- A failure of the file system is not caught: the caller decides what a failed send means.
- The catcher has a health check, `MailCatcherHealthCheck`, which `AddMailCatcher` registers by hand under the
  name `mail` with the tag `non-critical`. The check resolves the folder as the catcher does and makes it when
  it is missing: it is Healthy when the folder is there afterwards, and Unhealthy when the file system refuses
  with an input-output or access error. A failing check degrades `/health` and never fails it, because
  signed-in users can work while e-mail is down. The result has no description, no exception and no data, so
  the folder never reaches a client. The
  [health check rules](../../../docs/code-architecture.md#health-checks) say how the tags are read.
- The log messages are source-generated in `MailCatcherLog`, each with a fixed event id. The project has the
  event ids from `5000` to `5999`; `5000` says that an e-mail was written and names the file. No log message
  holds an e-mail address, a subject or a body.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
