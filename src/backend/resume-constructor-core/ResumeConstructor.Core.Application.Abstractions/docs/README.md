# ResumeConstructor.Core.Application.Abstractions

## Responsibility

The ports of the application layer: the interfaces of the use cases, with the DTOs and the enums they take and
return. It is what the HTTP layer depends on to reach a use case. A port sits in the folder of its feature.

| Folder | What it holds |
|--------|---------------|
| `ServiceStatus/` | The port `IServiceStatusService` and its enum `ServiceState` |
| `Account/` | The five ports of the account use cases, each with its result DTO and the enum of its outcomes, and the types of a broken field rule that they share |

The ports of `Account/`:

| Port | Use cases | Result |
|------|-----------|--------|
| `ISignUpService` | `SignUpAsync` takes a `SignUpCommandDto` and makes an account | `SignUpResultDto` with `SignUpOutcome`: `Accepted`, `Invalid`, `DocumentsChanged` |
| `IEmailVerificationService` | `VerifyAsync` verifies an address with the id and the token of a verification link; `ResendAsync` takes the request for the verification e-mail again | `EmailVerificationResultDto` with `EmailVerificationOutcome`: `Done`, `Invalid`, `LinkInvalid` |
| `ISignInService` | `SignInAsync` checks an address and a password | `SignInResultDto` with `SignInOutcome`: `SignedIn`, `Invalid`, `InvalidCredentials`, `EmailNotVerified` |
| `ISessionService` | `GetAsync` tells what a session shows of its account, as a `SessionAccountDto`; `SetLanguageAsync` changes the language of the account; `IsStampCurrentAsync` tells whether the security stamp of a session is still the stamp of its account | `SetLanguageResultDto` with `SetLanguageOutcome`: `Changed`, `Invalid`, `AccountMissing` |
| `IPasswordResetService` | `RequestAsync` takes the request for the e-mail with a reset link; `ResetAsync` sets a new password with the id and the token of that link | `PasswordResetResultDto` with `PasswordResetOutcome`: `Done`, `Invalid`, `LinkInvalid` |

A result that is `Invalid` carries the broken rules as a list of `FieldErrorDto`: the field (`AccountField`), the
rule (`FieldErrorKind`) and, for a length rule, its limit. It holds no sentence and never the value of the
field. `SignInResultDto` also carries the id and the security stamp of the account for `SignedIn`. A locked
account ends as `InvalidCredentials`, like an address without an account and a wrong password, so no outcome
tells that an account is locked.

## Allowed dependencies

None. The project references no other project and no package.

## Rules

- It holds no behaviour: only interfaces, DTOs, enums and constants.
- Its types name nothing of HTTP and nothing of the database. A port says what a use case answers, not how the
  answer is carried or stored.
- An enum here never reaches a client: the HTTP layer maps it to an enum of `API.Abstractions`, as the service
  status endpoint maps `ServiceState` to `ServiceReadiness`, and as the account endpoints map an outcome to a
  status with a `ProblemCode` and a `FieldErrorKind` to a `FieldErrorCode`.
- A port of the account makes no session and ends none, and none signs anybody in. It answers what happened;
  the HTTP layer sets or deletes the session cookie.
- A port takes the account id and the token of a link as the texts that came with the request. A text that is
  no id is a wrong link like any other, so the answer does not tell what was wrong with a link.
- A result tells nothing that the answer of its route must not tell: the request for an e-mail ends the same
  way for an address with an account and for one without.
- It never references `API.Abstractions`, an implementation project or an EF Core package. `PackageReferenceTests`
  fails on an EF Core package in its project file.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.
