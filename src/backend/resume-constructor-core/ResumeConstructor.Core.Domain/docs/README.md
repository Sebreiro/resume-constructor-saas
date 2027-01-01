# ResumeConstructor.Core.Domain

## Responsibility

The domain of the product: the rules of the values it stores, each written once. Every layer that checks, stores or
reads such a value uses the type of this project, so the server has one answer to "may this be stored".

| Folder | What it holds |
|--------|---------------|
| `Text/` | The rules of a text: `EmailAddress`, the one rule for an e-mail address |
| `Dates/` | The dates a user gives that are not moments, such as the start of a role |

## Allowed dependencies

None. The project references no other project and no package: it uses the base class library only.

## Rules

- It uses only the base class library: no type of EF Core, of ASP.NET Core or of another package.
- It reads no clock, no setting and no file, and it writes no log line. What a rule needs, its caller gives.
- Its types are public, because the layers that use them are other projects. The HTTP layer and the two contract
  projects, `API.Abstractions` and `Application.Abstractions`, never name them: a domain type does not leave the
  backend.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
