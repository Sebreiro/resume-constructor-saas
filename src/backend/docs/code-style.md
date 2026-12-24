# C# code style

Every rule on this page fails the build. The rule id in brackets is the diagnostic the compiler reports. The
settings live in three places, and a rule is changed there and on this page in the same change:

- [`.editorconfig`](../resume-constructor-core/.editorconfig): the severity and the options of every rule;
- [`Directory.Build.props`](../resume-constructor-core/Directory.Build.props): the compiler settings;
- [`Sebreiro.CodeRules.Analyzers`](../resume-constructor-core/packages/Sebreiro.CodeRules.Analyzers/docs/README.md):
  the custom `SCR` rules.

The rule set and the way it is enforced come from the KingdomZombies repository; see
[0001 Inherited conventions](../../../docs/architecture/decisions/0001-inherited-conventions.md).

## Build settings

- .NET 10, C# 14, nullable reference types on, implicit usings off.
- Every warning is an error, also the warnings of MSBuild itself. The four package-vulnerability warnings
  (`NU1901` to `NU1904`) stay warnings, so a new advisory does not block unrelated work.
- Code style rules run in the build (`EnforceCodeStyleInBuild`), and every project writes its XML documentation
  file, so a missing XML doc comment on a public member is an error (`CS1591`).
- Package versions are pinned exactly in
  [`Directory.Packages.props`](../resume-constructor-core/Directory.Packages.props), and every project commits its
  `packages.lock.json`. CI restores in locked mode.

## Formatting

- Four spaces, never tabs; a line has at most 120 characters (`SCR0007`).
- A wrapped expression continues with 8 spaces of indentation (`SCR0009`).
- Namespaces are file-scoped (`IDE0161`); braces are always written (`IDE0011`).
- Usings sit outside the namespace, `System` first, in order, with none unused (`IDE0065`, `IDE0005`, `SCR0010`).
- Whitespace and line breaks follow the formatter (`IDE0055`).

## Naming

- Private fields, instance and static, are `_camelCase`; constants are PascalCase (`IDE1006`).
- A task-returning method needs no `Async` suffix.
- Member names have no underscores (`CA1707`), except test methods.
- A namespace is the project's root namespace plus the folder path, every segment in PascalCase (`IDE0130`).

## Types and members

- A class is sealed unless it is designed to be inherited, public classes included (`MA0053`, `CA1852`).
- One type per file, named after the file (`MA0048`).
- No primary constructors and no positional records: a constructor is written out (`SCR0003`).
- A type is `partial` only when a source generator completes it, for example a `[LoggerMessage]` class
  (`SCR0014`).
- A nested type is private and comes last in its type (`SCR0015`, `SCR0008`).
- Members are ordered by access first (public, internal, protected internal, protected, private protected,
  private) and then by kind (constant, field, constructor, property, indexer, event, method, operator)
  (`SCR0008`).
- Methods, constructors, operators and local functions have block bodies, not expression bodies (`IDE0021` to
  `IDE0024`, `IDE0061`).
- No `#region` (`SCR0004`).

## Calls and expressions

- Every argument is named (`SCR0001`). Arguments of attributes and of delegate invocations are not.
- `var` is used only when the type is apparent, and a local created with `new` is always `var` (`IDE0007`,
  `IDE0008`, `SCR0012`). Elsewhere `new()` is target-typed (`IDE0090`).
- Collections are written as collection expressions (`IDE0028`, `IDE0300` to `IDE0305`).
- Null checks are `is null` and `is not null` (`IDE0041`, `RCS1248`).
- No null-forgiving `!` (`SCR0005`) and no `this.` (`SCR0011`).

## Comments and docs

- Every public and internal member that the compiler documents has an XML doc comment that says what it does.
- No comment inside a member body (`SCR0002`). If a body needs explaining, split it and name the parts.

## Size limits

| Limit | Value | Rule |
|-------|-------|------|
| Lines in a member body | 60 | `SCR0006` |
| Lines in a file | 500 | `SCR0013` |
| Lines in a type | 500 | `SCR0013` |
| Methods in a type | 20 | `SCR0013` |
| Fields in a type | 15 | `SCR0013` |
| Cyclomatic complexity of a member | 25 | `CA1502` |
| Maintainability index of a member | at least 10 | `CA1505` |
| Class coupling | 95 per type, 40 per member | `CA1506` |

The size and complexity limits measure production code. Test projects are outside them.

## Banned APIs

Banned APIs are reported as `RS0030`. The lists and their scopes are in the
[build policy files](../resume-constructor-core/build/README.md). In short:

- time comes from `TimeProvider`, never from `DateTime.Now` and its relatives;
- no `Console`, no `Thread.Sleep`, no blocking on a task (`.Result`, `.Wait()`, `GetAwaiter().GetResult()`);
- `HttpClient` comes from `IHttpClientFactory`;
- outside CompositionRoot, no service is resolved from `IServiceProvider`.

## Logging

Log messages are source-generated with `[LoggerMessage]` and a fixed event id (`CA1848`, `CA1873`). A project keeps
them in one `partial` static class per feature.

## Reusable packages

Code under `packages/` says `ConfigureAwait(false)` on every await (`MA0004`), because a package may run under a
synchronization context. Product code does not.

## Tests

Tests follow every rule above, with these differences, all set in `.editorconfig`:

- test methods are named `Method_State_Expected`, so `CA1707` is off;
- the size and complexity limits are off;
- assertions use Shouldly; `Xunit.Assert` is banned.

## Exemptions

There is no separate list of exemptions. An exemption is recorded where it applies, in one of two ways:

- a `[SuppressMessage]` attribute with a `Justification` on the smallest member that needs it;
- a scoped section in `.editorconfig` with a comment that states the reason, when the exemption covers a kind of
  file rather than one member.

A `#pragma warning disable` is not used. An exemption without a written reason does not pass review.
