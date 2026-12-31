# ResumeConstructor.Core.Integration.Abstractions

## Responsibility

The ports of the integrations: the interfaces through which the application layer reaches a service outside the
product. Today it holds one port, `IMailSender` in `Mail/`, which sends one e-mail, and its DTO `MailMessageDto`:
the recipient, the sender name, the sender address, the subject, the language code and the body, all plain text.

## Allowed dependencies

None. The project references no other project and no package.

## Rules

- It holds no behaviour: only interfaces, DTOs, enums and constants.
- A port says what is asked of the outside service and nothing about the way. `IMailSender` names no file, no
  folder, no protocol and no provider, so a consumer cannot depend on how an e-mail leaves the process, and
  another adapter takes the place of the first one without a change of the port.
- A DTO has no public setter, and its one public constructor takes every member.
- It never references an implementation project or the HTTP contract.
- It references no EF Core package. `PackageReferenceTests` fails when its project file names one.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
