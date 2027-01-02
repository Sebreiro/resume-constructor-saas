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
- `ResumeConstructor.Core.Domain`
- `ResumeConstructor.Core.Integration.Abstractions`
- `ResumeConstructor.Core.Integration.Google`
- `ResumeConstructor.Core.Integration.GoogleStandIn`
- `ResumeConstructor.Core.Integration.MailCatcher`

It is the one project that references every layer. A new product project joins this list in the change that
creates it.

## Rules

- It holds no product logic: only hosting, configuration and the order of the registrations.
- `Program.cs` registers the layers in this order: `AddDal`, `AddApplication`, `AddMailCatcher` of the
  [local mail catcher](../../ResumeConstructor.Core.Integration.MailCatcher/docs/README.md), `AddGoogleStandIn`
  of the [Google stand-in](../../ResumeConstructor.Core.Integration.GoogleStandIn/docs/README.md), `AddGoogle`
  of the [client of the identity provider](../../ResumeConstructor.Core.Integration.Google/docs/README.md),
  `AddApi`. After `UseApi` it calls `MapGoogleStandIn`, which maps the routes of the stand-in on a host that
  uses it and nothing elsewhere. Hosted services start in the order of their registration, and DAL registers
  the step that migrates the database. A hosted service that reads the database, such as the key ring of Data
  Protection that sign-in brings to the HTTP layer and the e-mail worker of the application layer, is therefore
  registered after DAL and starts on a migrated database.
- The local mail catcher is the only mail adapter, and a host uses it only by name. A host whose setting
  `Mail:Adapter` is not `LocalCatcher`, or whose setting `MailCatcher:Folder` is missing or blank, does not
  start, and the error names the setting. Both settings have a default in the Development environment only.
  `LocalMailCatcherTests` in the integration tests prove it.
- It is the only production project that may resolve services from `IServiceProvider`; the layer ban list is not
  applied to it.
- Its log messages are source-generated in `Hosting/HostingLog` with fixed event ids.
- The request lines of the web host are closed in code. The category `Microsoft.AspNetCore.Hosting.Diagnostics`
  writes "Request starting" and "Request finished" with the path and the query of a request, and the query of
  the callback of a Google sign-in holds the code and the state value. `Program.cs` calls `AddRequestLineFloor`
  of `Hosting/HostLogging` right after the builder is made, before the layers are registered. It adds its filter
  rules after all the other rules are read: nothing of that category is written below `Warning`. The floor wins
  over every level that a settings file, an environment variable or a command-line argument sets for the
  category, by its name or by a pattern with a star, under `Logging:LogLevel` and under the name of a log
  provider, such as `Logging:Console:LogLevel:Default` or the environment variable
  `Logging__Console__LogLevel__Default`, so no level setting brings the lines back. It silences no other
  category, and the [request log](../../../docs/code-architecture.md#request-log) of the product is unchanged.
  `GoogleSecretLogTests` in the integration tests prove the floor for both kinds of rule, and that no settings
  file of the host holds a rule under a log provider: the levels of the host have one place, `Logging:LogLevel`.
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

Every project reads its own settings through an options class and checks them when the host starts: a host
that lacks a value it needs, or holds one out of range, does not start, and the error names the setting and
never its value. A default that is safe only on a local run lives in the Development file only, so a host outside
Development has to be given the value. `HostSettingsTests` in the integration tests prove the defaults and that
split.

In the table, "base" is `appsettings.json` and "Development" is `appsettings.Development.json`. A time is written
as `days.hours:minutes:seconds`. Each of the eight entries of `RateLimits` has the members `PermitLimit` and
`Window`. The last column says what a host outside the Development environment has to do: "given" means that
the setting has no default there and the host does not start without it.

| Section | Member | Default | File | Read by | What it sets | Outside Development |
|---------|--------|---------|------|---------|--------------|---------------------|
| `Database` | `Path` | `../../../../.local/data/resume-constructor.db` | Development | DAL | The database file | Given |
| `App` | `PublicAddress` | `http://localhost:5173` | Development | Application, API, the Google stand-in | The address every link of an e-mail starts with, and every page and redirect address of a Google sign-in | Given |
| `Session` | `CookieSecure` | `Always` | base | API | Whether the session cookie is `Secure` on every answer | Stays `Always` |
| `Session` | `CookieSecure` | `SameAsRequest` | Development | API | The same, for the local run on plain HTTP | Refused: the host does not start |
| `Session` | `Lifetime` | `30.00:00:00` | base | API | How long a session lasts after its last renewal | Default |
| `Session` | `StampCheckInterval` | `00:05:00` | base | API | How often a session is compared with the security stamp of its account | Default |
| `Account` | `PasswordMinLength` | `12` | base | Application | The least length of a password | Default |
| `Account` | `PasswordMaxLength` | `128` | base | Application | The greatest length of a password | Default |
| `Account` | `PasswordHashIterations` | `220000` | base | DAL | How many times the hash function runs over a password | Default |
| `Account` | `LockoutMaxFailedAttempts` | `5` | base | DAL | How many wrong passwords in a row lock an account | Default |
| `Account` | `LockoutDuration` | `00:05:00` | base | DAL, API | How long an account stays locked | Default |
| `Account` | `VerificationLinkLifetime` | `1.00:00:00` | base | DAL | How long a verification link can be used | Default |
| `Account` | `ResetLinkLifetime` | `01:00:00` | base | DAL | How long a reset link can be used | Default |
| `Account` | `MailInterval` | `00:01:00` | base | Application | The least time between two e-mails of one kind to one account | Default |
| `Documents` | `TermsVersion` | `2026-12-draft` | base | Application | The version name of the terms a sign-up has to carry | Default |
| `Documents` | `PrivacyVersion` | `2027-01-draft-3` | base | Application | The version name of the privacy policy a sign-up has to carry | Default |
| `Google` | `Provider` | `Google` | base | The Google sign-in | Which identity provider a Google sign-in asks: Google itself | Stays `Google` |
| `Google` | `Provider` | `StandIn` | Development | The Google sign-in | The same, for the local run: the stand-in that the backend serves itself | Never `StandIn` |
| `Google` | `Authority` | `https://accounts.google.com` | base | The Google sign-in | The address of the identity provider, under which its discovery document is read | Default |
| `Google` | `Authority` | `http://localhost:5080/dev/google-stand-in` | Development | The Google sign-in | The same, for the local run: the stand-in on the local address of the backend | Stays the `https` address |
| `Google` | `ClientId` | `resume-constructor-local` | Development | The Google sign-in | The id under which the product is known to the identity provider | Given |
| `Google` | `ClientSecret` | `local-stand-in-not-a-secret` | Development | The Google sign-in | The secret that belongs to the client id | Given |
| `Google` | `FlowLifetime` | `00:10:00` | base | API | How long a started Google sign-in can be finished: the lifetime of its cookie | Default |
| `Google` | `SignUpLifetime` | `00:15:00` | base | API | How long a sign-up with Google can be finished after Google answered: the lifetime of its cookie | Default |
| `RateLimits` | `SignUp` | `5` in `00:10:00` | base | API | The sign-ups of one client address | Default |
| `RateLimits` | `SignIn` | `5` in `00:10:00` | base | API | The sign-ins of one client address | Default |
| `RateLimits` | `ResendVerification` | `5` in `00:10:00` | base | API | The requests of one client address for the verification e-mail again, and, counted on their own, its uses of a verification link | Default |
| `RateLimits` | `ForgotPassword` | `5` in `00:10:00` | base | API | The requests of one client address for a reset link, and, counted on their own, its uses of a reset link together with the passwords it adds on the account page | Default |
| `RateLimits` | `GoogleStart` | `20` in `00:10:00` | base | API | The starts of a Google sign-in by one client address | Default |
| `RateLimits` | `GoogleCallback` | `20` in `00:10:00` | base | API | The returns of one client address from the identity provider to the callback of a Google sign-in | Default |
| `RateLimits` | `GoogleSignUp` | `5` in `00:10:00` | base | API | The sign-ups with Google of one client address | Default |
| `RateLimits` | `ContentChange` | `600` in `00:10:00` | base | API | The changes of one account to everything the user wrote or chose, from every client address together | Default |
| `Mail` | `Adapter` | `LocalCatcher` | Development | The mail catcher | Which mail adapter the host uses | Given |
| `Mail` | `SenderName` | `Resume Constructor` | Development | Application | The name the e-mails are sent under | Given |
| `Mail` | `SenderAddress` | `no-reply@resume-constructor.localhost` | Development | Application | The address the e-mails are sent from | Given |
| `Mail` | `PollInterval` | `00:00:05` | base | Application | The longest wait of the mail worker between two passes over the queue | Default |
| `Mail` | `MaxAttempts` | `5` | base | Application | How many times sending one e-mail is tried before it is parked | Default |
| `Mail` | `RetryBaseDelay` | `00:00:30` | base | Application | The wait before the second try of a failed e-mail; each later wait is twice as long | Default |
| `Mail` | `TakeTimeout` | `00:05:00` | base | Application | How long a taken row of the queue belongs to its taker | Default |
| `MailCatcher` | `Folder` | `../../../../.local/mail` | Development | The mail catcher | The folder the local mail catcher writes the e-mails into | Given |

The base file also holds two sections of the framework, `Logging` and `AllowedHosts`. The level that `Logging`
sets for the category `Microsoft.AspNetCore.Hosting.Diagnostics` is the same as the floor the host sets in
code; the rule above says why a setting cannot lower it.

What a host outside the Development environment has to be given, and what it must not weaken:

- `Database:Path`, the database file. The rules above say how a path is resolved.
- `App:PublicAddress`, the address the web app is opened at: an absolute `https` address with no path, no query
  and no fragment. The links of the e-mails, the redirect address of a Google sign-in and every page the
  callback sends the browser to are built from it and from nothing of a request. An `http` address
  is taken in the Development environment only: the link of an e-mail opens the page that reads the token of
  the link, and a page that comes over `http` can be changed on the way.
- `Mail:Adapter` with `Mail:SenderName` and `Mail:SenderAddress`. The local mail catcher is the only adapter
  today, so the only name a host accepts is `LocalCatcher`, and such a host also needs `MailCatcher:Folder`. The
  catcher sends nothing over a network: it is the adapter of local runs and tests.
- `Session:CookieSecure` stays `Always`. A host outside Development whose value is anything else does not start,
  so no such host issues a session cookie that a browser would send over plain HTTP. Only the Development file
  lets the cookie follow the request, because the local run is on plain HTTP. `SessionStartupTests` in the
  integration tests prove it.
- `Google:ClientId` and `Google:ClientSecret`, the two values of the product's client at Google. No settings
  file holds them. They come from the environment variables `Google__ClientId` and `Google__ClientSecret`, or,
  on a local run that asks Google itself, from the user secrets of the host project. They are never committed.
  `Google:Provider` stays `Google` and `Google:Authority` stays the `https` address of the base file. Such a
  host does not start without either client value, with the provider `StandIn` or with an authority that is no
  absolute `https` address, and the error names the setting: `Google:ClientId`, `Google:ClientSecret`,
  `Google:Provider` or `Google:Authority`. `GoogleStartRuleTests` in the integration tests prove each.

The section `Google` holds the settings of the Google sign-in. The stand-in of the local run and the adapter
that asks the identity provider read `Provider`, `Authority`, `ClientId` and `ClientSecret`; API reads the two
lifetimes.

- The client values of the Development file are the fixed values of the stand-in. They are not secrets: they
  open nothing outside a host in the Development environment, where the backend serves the stand-in itself, so
  they are committed.
- The authority of the Development file names the address of the launch profile, `http://localhost:5080`. A
  backend that listens on another address is given its own address in the environment variable
  `Google__Authority`.
- The project file declares the user secrets id `resume-constructor-core-host` (`UserSecretsId`). With it a
  host in the Development environment, and no other host, also reads the user secrets of its machine: a file
  of the user's profile, outside the repository. A user secret wins over both settings files, and an
  environment variable wins over a user secret.
- A local run that asks Google itself is given four settings through the user secrets: `Google:Provider`,
  `Google:Authority` and the two client values. The Development file names the stand-in in the first two, so
  the two client values alone change nothing. The [README](../../../../../README.md#google-sign-in) of the
  repository has the commands and the redirect address to register at Google.
- No test takes a Google value from the machine it runs on. The integration tests set the provider, the
  authority, the client id and the client secret on every test host through `UseSetting`, and the browser
  tests give the same four to the backend they start as environment variables. Both win over a user secret, so
  the values a developer keeps for Google never reach a test. `HostSettingsTests` in the integration tests
  prove the id of the project file, the four values of a test host, and that no settings file but the
  Development one holds a client id or a client secret.

Which class reads a section, and what it refuses when the host starts:

| Section | Options class | The host does not start when |
|---------|---------------|------------------------------|
| `Session` | `SessionOptions` in API | `Lifetime` or `StampCheckInterval` is not greater than zero, or `CookieSecure` is not `Always` outside Development |
| `RateLimits`, with `Account:LockoutDuration` | `RateLimitOptions` in API | A `PermitLimit` or a `Window` is not greater than zero, or the sign-in window does not outlast the lockout |
| `Account` | `AccountOptions` in Application | `PasswordMinLength` is below one, `PasswordMaxLength` is below `PasswordMinLength`, or `MailInterval` is negative |
| `Account` | `AccountStoreOptions` in DAL | The hash iteration count, the lockout count, the lockout time or the lifetime of a link is not greater than zero |
| `Documents` | `DocumentOptions` in Application | A version name is missing or blank |
| `App` | `PublicAddressOptions` in Application | `PublicAddress` is missing, has another form than the one above, or is an `http` address outside the Development environment |
| `Mail` | `MailOptions` in Application | A sender value is missing or blank, or a time or the count is not greater than zero |
| `Mail:Adapter`, `MailCatcher` | `MailCatcherOptions` in the mail catcher | `Adapter` is not `LocalCatcher`, or `Folder` is missing or blank |
| `Google`, with `App:PublicAddress` | `GoogleFlowOptions` in API | `FlowLifetime` or `SignUpLifetime` is not greater than zero; the public address is checked by `PublicAddressOptions` |
| `Google` | `GoogleOptions` in the client of the identity provider | `Provider` is neither `Google` nor `StandIn`, or is `StandIn` outside Development; `ClientId` or `ClientSecret` is missing or blank; or `Authority` is missing or blank, or, outside Development, not an absolute `https` address |
| `Google`, with `App:PublicAddress` | `GoogleStandInOptions` in the Google stand-in | Only on a Development host whose `Provider` is `StandIn`: `Authority`, `ClientId`, `ClientSecret` or `PublicAddress` is missing or blank |

- A setting is overridden by an environment variable with the name of the setting and two underscores in place
  of each colon: `Session__Lifetime`, `RateLimits__SignIn__Window`, `MailCatcher__Folder`.
- `Account:LockoutDuration` has two readers, DAL and API: API compares it with the sign-in window when the host
  starts. Nine tenths of `RateLimits:SignIn:Window` are longer than `Account:LockoutDuration`, so the sign-in limit
  holds a client address longer than an account stays locked.
- `Session:StampCheckInterval` is the longest time a session of another browser still works after a password
  reset. In that time it changes no way in. A shorter interval narrows that window and reads the account more
  often. [Sessions](../../../docs/code-architecture.md#sessions) in the code architecture states the rules of a
  session.
- The mail worker runs a pass at once when a use case queued an e-mail, so `Mail:PollInterval` is only the
  fallback: the time after which a row that nobody announced, such as one whose retry is due, is found.
- `MailCatcher:Folder` is resolved against the content root, as `Database:Path` is: from the project folder it is
  the folder `.local/mail` under the repository root, which git skips.
- The sender address of the local run uses a reserved name that reaches no real mailbox.
- No settings file holds a value that is fit only for a test, such as a low hash iteration count or a high rate
  limit. The integration tests give such values to their own hosts through `UseSetting`, and the browser tests
  give them to the backend they start as environment variables of that one process. They are the values of a
  test run only.
