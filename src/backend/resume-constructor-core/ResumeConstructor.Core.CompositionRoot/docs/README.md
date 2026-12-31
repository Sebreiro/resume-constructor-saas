# ResumeConstructor.Core.CompositionRoot

## Responsibility

The only host of the backend. `Program.cs` builds the web application, calls each layer's registration method in
order, writes the startup log line and runs. It owns the configuration files, `appsettings.json` for every
environment and `appsettings.Development.json` for the Development environment only, and the launch profile, which
starts the API on `http://localhost:5080` in the Development environment.

## Allowed dependencies

- `ResumeConstructor.Core.API`
- `ResumeConstructor.Core.API.Abstractions`
- `ResumeConstructor.Core.Application`
- `ResumeConstructor.Core.Application.Abstractions`
- `ResumeConstructor.Core.DAL`
- `ResumeConstructor.Core.DAL.Abstractions`
- `ResumeConstructor.Core.Integration.Abstractions`
- `ResumeConstructor.Core.Integration.MailCatcher`

It is the one project that references every layer. A new product project joins this list in the change that
creates it.

## Rules

- It holds no product logic: only hosting, configuration and the order of the registrations.
- `Program.cs` registers the layers in this order: `AddDal`, `AddApplication`, `AddMailCatcher` of the
  [local mail catcher](../../ResumeConstructor.Core.Integration.MailCatcher/docs/README.md), `AddApi`. Hosted
  services start in the order of their registration, and DAL registers the step that migrates the database. A
  hosted service that reads the database, such as the key ring of Data Protection that sign-in brings to the HTTP
  layer and the e-mail worker of the application layer, is therefore registered after DAL and starts on a
  migrated database.
- The local mail catcher is the only mail adapter, and a host uses it only by name. A host whose setting
  `Mail:Adapter` is not `LocalCatcher`, or whose setting `MailCatcher:Folder` is missing or blank, does not
  start, and the error names the setting. Both settings have a default in the Development environment only.
  `LocalMailCatcherTests` in the integration tests prove it.
- It is the only production project that may resolve services from `IServiceProvider`; the layer ban list is not
  applied to it.
- Its log messages are source-generated in `Hosting/HostingLog` with fixed event ids.
- A setting has one home: `appsettings.json` when it holds in every environment, `appsettings.Development.json`
  when it is a default of the local run only, or an environment variable in deployment. Secrets are never
  committed.
- The setting `Database:Path` names the database file. It has a default in the Development environment only, in
  `appsettings.Development.json`: `../../../../.local/data/resume-constructor.db`. From the project folder, the
  content root of `dotnet run`, that is the file `.local/data/resume-constructor.db` under the repository root, a
  folder that git skips. The environment variable `Database__Path` overrides it. A relative path is resolved
  against the content root, not against the folder the process was started in, and a missing folder is made.
- In every other environment the setting has no default, so no environment gets a database file at a place nobody
  chose. A value that is missing, empty or only white space fails the start before the host is built: the error
  names the setting, and the process ends with an exit code other than zero. `DatabaseStartupTests` and
  `HostProcessTests` in the integration tests prove the default of Development, the empty value and the failed
  start in Production.
- When the database file cannot be made or opened, the host does not start: the process ends with an exit code
  other than zero, after one error line of the data access layer (event id 2000) that holds the full path of the
  file. The host and the runtime add lines of their own about the failed start. No HTTP response holds the path.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.

## Settings

The settings of accounts are named here before the code that reads them exists: a project reads its settings
from the change that builds it, and it then refuses a host that lacks a value it needs. A default that is safe
only on a local run lives in the Development file only, so a host outside Development has to be given the value.
`HostSettingsTests` in the integration tests prove the defaults and that split.

In the table, "base" is `appsettings.json` and "Development" is `appsettings.Development.json`. A time is written
as `days.hours:minutes:seconds`. Each of the four entries of `RateLimits` has the members `PermitLimit` and
`Window`.

| Section | Member | Default | File | Read by |
|---------|--------|---------|------|---------|
| `App` | `PublicAddress` | `http://localhost:5173` | Development | Application |
| `Session` | `CookieSecure` | `Always` | base | API |
| `Session` | `CookieSecure` | `SameAsRequest` | Development | API |
| `Session` | `Lifetime` | `30.00:00:00` | base | API |
| `Session` | `StampCheckInterval` | `00:05:00` | base | API |
| `Account` | `PasswordMinLength` | `12` | base | Application |
| `Account` | `PasswordMaxLength` | `128` | base | Application |
| `Account` | `PasswordHashIterations` | `220000` | base | DAL |
| `Account` | `LockoutMaxFailedAttempts` | `5` | base | DAL |
| `Account` | `LockoutDuration` | `00:05:00` | base | DAL, API |
| `Account` | `VerificationLinkLifetime` | `1.00:00:00` | base | DAL |
| `Account` | `ResetLinkLifetime` | `01:00:00` | base | DAL |
| `Account` | `MailInterval` | `00:01:00` | base | Application |
| `Documents` | `TermsVersion` | `2026-12-draft` | base | Application |
| `Documents` | `PrivacyVersion` | `2026-12-draft` | base | Application |
| `RateLimits` | `SignUp` | `5` in `00:10:00` | base | API |
| `RateLimits` | `SignIn` | `5` in `00:10:00` | base | API |
| `RateLimits` | `ResendVerification` | `5` in `00:10:00` | base | API |
| `RateLimits` | `ForgotPassword` | `5` in `00:10:00` | base | API |
| `Mail` | `Adapter` | `LocalCatcher` | Development | The mail catcher |
| `Mail` | `SenderName` | `Resume Constructor` | Development | Application |
| `Mail` | `SenderAddress` | `no-reply@resume-constructor.localhost` | Development | Application |
| `Mail` | `PollInterval` | `00:00:05` | base | Application |
| `Mail` | `MaxAttempts` | `5` | base | Application |
| `Mail` | `RetryBaseDelay` | `00:00:30` | base | Application |
| `Mail` | `TakeTimeout` | `00:05:00` | base | Application |
| `MailCatcher` | `Folder` | `../../../../.local/mail` | Development | The mail catcher |

- `Account:LockoutDuration` has two readers, DAL and API: API compares it with the sign-in window when the host
  starts. Nine tenths of `RateLimits:SignIn:Window` are longer than `Account:LockoutDuration`, so the sign-in limit
  holds a client address longer than an account stays locked.
- `MailCatcher:Folder` is resolved against the content root, as `Database:Path` is: from the project folder it is
  the folder `.local/mail` under the repository root, which git skips.
- The sender address of the local run uses a reserved name that reaches no real mailbox.
- No settings file holds a value that is fit only for a test, such as a low hash iteration count or a high rate
  limit. The integration tests give such values to their own hosts through `UseSetting`.
