# 0006 E-mail through a stored queue and a mail port

Status: Accepted, 2026-12-30

## Context

The product sends e-mails. The first three belong to accounts: verify your address, reset your password, and
"you already have an account". Later features add more.

Four facts shape how an e-mail leaves the product:

- No mail provider is chosen and no host exists yet, so there is nothing to prove real sending against. The
  local run and the tests must work with no mail program and no network.
- An e-mail is caused by a change of stored data. When the e-mail is sent inside the request that makes the
  change, the two can part: the change is stored and the send fails, so an account exists whose owner never gets
  the link, or the send succeeds and the change is rolled back, so a link arrives for nothing.
- An e-mail of an account holds a link, and the link holds a token that verifies an address or sets a new
  password. A stored copy of such a link is a secret at rest.
- Sending runs outside a request, in a hosted service that lives as long as the host. The ports it needs are
  scoped, and resolving a service from a scope is banned outside the host, as the
  [layer graph](0001-layer-graph.md) record states.

## Decision

Every e-mail leaves the product through one port, from a stored queue, by one hosted worker.

- **The port.** An e-mail is sent through `IMailSender` of
  [Integration.Abstractions](../../resume-constructor-core/ResumeConstructor.Core.Integration.Abstractions/docs/README.md).
  The port takes one plain-text e-mail and names no file, no folder, no protocol and no provider. The
  application layer is the one layer that sends, and the
  [layer graph](../code-architecture.md#layer-graph) allows its reference to the port.
- **One adapter, used only by name.** The only adapter is the local
  [mail catcher](../../resume-constructor-core/ResumeConstructor.Core.Integration.MailCatcher/docs/README.md).
  It sends nothing over a network and writes each e-mail as one file into a folder. A host uses it only when the
  setting `Mail:Adapter` names it. The setting has a default in the Development environment only, so a host of
  another environment does not start until it is given the name on purpose.
- **No SMTP adapter yet.** No adapter for a real provider and no mail package is built. It is built with the
  provider and the host, when real sending can be proved.
- **The stored queue.** An e-mail is first a row of the table `outbox_message`, in the one database. The row is
  written in the same transaction as the change that causes the e-mail. So the change and its e-mail are stored
  together or not at all: an account never exists without its queued verification e-mail. The queue uses EF Core
  queries only and nothing that one database engine alone has.
- **What a row holds.** A row says what to send: the kind of the e-mail, the account and the language. It holds
  its state, its times and its number of attempts beside them. It never holds a token, a link or an address. The
  token and the link are made when the row is sent, and the address is read from the account at that moment.
  Nothing that opens an account lies in the queue, and a send that is tried again makes a fresh token.
- **One worker.** One hosted worker of the application layer sends the rows: it reads the due rows through a
  port of the data access layer, builds each e-mail and gives it to the mail port. No other code calls the mail
  port, so no e-mail goes around the queue. That is a review item.
- **The scope exemption.** The worker opens one scope for each pass over the queue and resolves its scoped ports
  from it. This is an exemption of the ban on resolving services outside the host. It is recorded as a
  `[SuppressMessage]` with a justification at those lines, the way
  [0001 Layer graph](0001-layer-graph.md) names for a hosted service and the
  [exemptions](../code-style.md#exemptions) section of the code style describes.

## Consequences

- The real provider of a later phase is a second adapter project, `Integration.<Vendor>`, and a choice by name
  in the host. The port, the queue and the worker do not change.
- The same queue serves every later e-mail. A new e-mail is a new value of the enum `MailKind` and its text; it
  needs no table and no worker of its own.
- An e-mail is sent after the request has answered, at the next pass of the worker. A screen that says an e-mail
  was sent says it before the e-mail left.
- Delivery is at least once. A worker that stops after a send and before the row is removed sends that e-mail
  again, so every e-mail of the product must be safe to receive twice.
- The queue holds no secret and no address, so a row of it gives nobody a link. A copy of the whole database
  does not keep that promise today: the key ring that signs the tokens of the links is stored in the product
  database, unencrypted, as [0005 Accounts on Identity inside DAL](0005-accounts-on-identity-inside-dal.md)
  records, and the same copy holds the account ids and the security stamps, so whoever holds the copy can make a
  link. How the key ring is protected at rest is decided with the deployment. The rows of an account are deleted
  with the account.
- On a host with the catcher no e-mail leaves the machine. The caught files hold links that work, so the folder
  is local data: its Development default lies under `.local/`, which git ignores.
- Tests read e-mails as files of a folder of their own, and a developer opens the file. Nothing is installed.
- The worker is the first production code outside the host that opens a scope. The `[SuppressMessage]` at its
  lines is what a reviewer looks for; no other class of a layer takes it as a pattern.
- The queue tables and what each stores are in the
  [DAL document](../../resume-constructor-core/ResumeConstructor.Core.DAL/docs/README.md).
