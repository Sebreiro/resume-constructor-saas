# Backend code architecture

The backend is a layered solution with one host. This page states the target shape and the rules. Each rule names
what enforces it; the rules that no tool checks are listed once more under [Review checklist](#review-checklist).

## Layer graph

A project is created by the first feature that needs it, with its `docs/README.md`. Today the solution holds the
host, the HTTP layer, the application layer, the domain, the data access layer and the integrations. Each layer
has its abstractions project, except the domain, which the other layers reference directly. The integration
projects are the local mail catcher, `Integration.MailCatcher`, the client of the identity provider,
`Integration.Google`, and the identity provider of local runs and tests, `Integration.GoogleStandIn`; the adapter
of a later vendor is a project of its own with the same rule. Like every implementation project, an integration
project is referenced only by CompositionRoot and the test projects.

| Project | May reference |
|---------|---------------|
| `ResumeConstructor.Core.CompositionRoot` | Every product project |
| `ResumeConstructor.Core.API` | `API.Abstractions`, `Application.Abstractions` |
| `ResumeConstructor.Core.API.Abstractions` | Nothing |
| `ResumeConstructor.Core.Application` | `Application.Abstractions`, `DAL.Abstractions`, `Integration.Abstractions`, `Domain` |
| `ResumeConstructor.Core.Application.Abstractions` | Nothing |
| `ResumeConstructor.Core.Domain` | Nothing |
| `ResumeConstructor.Core.DAL` | `DAL.Abstractions`, `Domain` |
| `ResumeConstructor.Core.DAL.Abstractions` | `Domain` |
| `ResumeConstructor.Core.Integration.Abstractions` | Nothing |
| `ResumeConstructor.Core.Integration.MailCatcher` | `Integration.Abstractions` |
| `ResumeConstructor.Core.Integration.Google` | `Integration.Abstractions` |
| `ResumeConstructor.Core.Integration.GoogleStandIn` | `Integration.Abstractions` |
| `ResumeConstructor.Core.Integration.<Vendor>`, each later adapter | `Integration.Abstractions` |
| `ResumeConstructor.Core.IntegrationTests` | CompositionRoot and any other product project |
| `ResumeConstructor.Core.ArchitectureTests` | Any product project it inspects |
| `packages/Sebreiro.*` | Other `Sebreiro.*` packages only |

Every project also gets the analyzers of `Sebreiro.CodeRules.Analyzers` through
[`Directory.Build.targets`](../resume-constructor-core/Directory.Build.targets). That edge loads the analyzers
into the compiler and adds no assembly reference, so no project lists it.

## Dependency rules

- A project references only the projects that the list in the Allowed dependencies section of its own
  `docs/README.md` names. A new reference is therefore always a visible change to a document. Enforced by
  `ProjectDocumentationTests`. The table above shows the target shape and is kept in step with those sections
  by review.
- Only CompositionRoot and the test projects reference an implementation project. Every other project depends on
  `.Abstractions` projects and on the domain. Enforced by `ProjectDocumentationTests`.
- Transitive project references are disabled, so a project cannot use a layer it does not reference. Enforced by
  `DisableTransitiveProjectReferences` in `Directory.Build.props`.
- Outside CompositionRoot no production code resolves services from `IServiceProvider`, a scope or
  `ActivatorUtilities`, or builds a service provider; dependencies arrive through the constructor. Enforced by
  `RS0030` with [`BannedSymbols.Layers.txt`](../resume-constructor-core/build/BannedSymbols.Layers.txt). Test
  projects may resolve services from the host under test.
- Every project file is listed in the solution file. No project file references an assembly by its file, and the
  shared build files add no project reference other than the analyzer edge. Enforced by
  `ProjectDocumentationTests`.
- Only DAL references an EF Core package, and only its provider class, `DatabaseProvider`, names the namespace
  of the database engine; the test host factory is the one other file that names it. Every other layer reaches
  stored data through the ports of `DAL.Abstractions`. Enforced by `PackageReferenceTests`.
- Data access goes through EF Core queries and the migration chain. Raw SQL through EF Core and schema creation
  without migrations are banned (`RS0030`), by the twenty-one EF Core entries of
  [`BannedSymbols.txt`](../resume-constructor-core/build/BannedSymbols.txt): the raw SQL method of the migration
  builder, the `ExecuteSql…`, `SqlQuery…` and `FromSql…` methods, `EnsureCreated`, and the four methods that hand
  out or set the raw connection (`GetDbConnection`, `SetDbConnection`, `CreateDbCommand` and `GetDbTransaction`),
  because a command on it passes the filter, the check on save and the change log. `RawSqlBanTests` proves
  that every entry names a member that exists and that no overload on those types is left out. SQL text given
  through the model builder, as with `HasDefaultValueSql` and `HasComputedColumnSql`, is not in the list, and
  neither is the connection service of EF Core resolved from the context. That is a review item.
- No production code lifts a query filter or writes in bulk, CompositionRoot included. Both forms of
  `IgnoreQueryFilters`, and `ExecuteUpdate`, `ExecuteDelete` and their async forms, are banned (`RS0030`) by the
  six entries of [`BannedSymbols.Isolation.txt`](../resume-constructor-core/build/BannedSymbols.Isolation.txt),
  because they go around the filter and the check on save that keep the data of one account from another
  ([record 0008](decisions/0008-user-data-belongs-to-one-account.md)). `IsolationBanTests` proves that every entry
  names a method that exists and that no overload is left out. Test projects may use both. An exemption is never
  given for a table with user data, and `BulkWriteExemptionTests` fails on one that is not among the eight it names.
- Every table of user data names its account, and a context reads and saves only the rows of the account it was
  opened for. [User data](user-data.md) says what a new table needs. Enforced by the filter and the check on save of
  `ResumeDbContext`, which `OwnedContextTests` and `OwnedSaveTests` prove, and by `OwnedModelTests`, which fail on a
  table that has no owner and is not on their list. That a use case and a port take the account id as an argument
  is a review item.
- The layers stay pure: Domain uses only the base class library, and Application uses no infrastructure type,
  such as a database, HTTP or file-system type. This is a review item.
- Packages under `packages/` name nothing of the product.

## Type rules

- An `.Abstractions` project holds interfaces, DTOs, enums and constants, and no behaviour. The HTTP contract
  project holds only DTOs, enums and static classes of constants. Enforced for the HTTP contract by
  `ContractTypeTests`.
- An implementation project has one public type, its registration class, with an `AddXxx` extension method and,
  for the HTTP layer, a `UseXxx` one (`ApiRegistration.AddApi`, `ApiRegistration.UseApi`). Everything else is
  `internal`. The one exception is the migration classes that EF Core scaffolds in DAL, which stay `public`; see
  [0004 Scaffolded migrations are generated code](decisions/0004-scaffolded-migrations-are-generated-code.md).
- A DTO is a class named `*Dto`; a DTO of the HTTP contract is named `*RequestDto` or `*ResponseDto`. It has no
  public setter and no public field, and its one public constructor takes every property. Enforced for the HTTP
  contract by `ContractTypeTests`.
- An entity has private setters and a constructor that takes every required value; the parameterless constructor
  an ORM needs is private and marked `[Obsolete]`. The one exemption is the account entity `Account` in DAL, which
  derives from the user type of ASP.NET Core Identity and so has public setters; it is `internal`, and
  [0005 Accounts on Identity inside DAL](decisions/0005-accounts-on-identity-inside-dal.md) records why. An
  options class has private setters and is bound with `BindNonPublicProperties`, and its validator runs when the
  host starts, so a host with a missing or wrong setting does not start. `SessionOptions`, `RateLimitOptions`
  and `GoogleFlowOptions` in API, `AccountOptions`, `DocumentOptions`, `MailOptions` and `PublicAddressOptions`
  in Application, `AccountStoreOptions` in DAL, `MailCatcherOptions` in the mail catcher, `GoogleOptions` in the
  client of the identity provider and `GoogleStandInOptions` in the Google stand-in are the classes that are
  bound from the settings; the
  [host's document](../resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md#settings)
  lists their settings.
- Mapping between entities, application DTOs and HTTP DTOs is written by hand, with constructors. There is no
  mapping library.
- A domain enum never leaves the backend: the HTTP contract has its own enums.

## Folders and namespaces

- Inside a project, code is grouped by feature in PascalCase folders (`Health/`, `Json/`), and the namespace is
  the root namespace plus the folder path. `IDE0130` enforces that the namespace follows the folder, without
  regard to case, and `SourceFileTests` enforces the casing of the folder.
- A project's own document is `docs/README.md` with the sections Responsibility, Allowed dependencies and Rules.
  Enforced by `ProjectDocumentationTests`.

## JSON contract

The HTTP JSON settings are set once, in `JsonContract.Configure`. The tests in `IntegrationTests/Json/` prove
the settings below; that no other code changes the JSON options is a review item.

- Property names are camelCase.
- An enum is written as its pinned name, as a value and as the key of a dictionary, and an incoming enum must
  equal a pinned name exactly: a number, another casing or `Unknown` is rejected.
- Null properties are left out of responses; unknown request properties are ignored.
- A missing required value, or a null for a non-nullable one, is rejected before app code runs.
- A number is read and written only as a JSON number: a number given as a JSON string is rejected.

## Published contract

The backend publishes its HTTP contract in one OpenAPI 3.1 document, named `v1`, at `/openapi/v1.json`. The
document is shaped once, in `OpenApiContract.Configure`. The tests in `IntegrationTests/OpenApi/` enforce the
rules below, unless a rule says that it is a review item.

- The document is served in the Development environment only. In any other environment its address answers
  `404`.
- Every product route sits under `/api/`, in lower-case kebab-case, with no version segment. The monitoring route
  `/health` stays outside `/api` and outside the document.
- The document names no server address, so it is the same on every machine, and its title is fixed.
- The document holds no text taken from the code: no summary or description on a schema, whether it sits under
  `components` or is written in place under `paths`, and none on a path, an operation, a parameter, a request
  body or a header. The one text of an operation is the description that OpenAPI requires of each answer, and it
  is the reason phrase of the status code. `DocumentTextTests` prove on sample documents that the search of these
  tests finds such a text.
- The OpenAPI package brings a source generator that compiles the XML comments of a project into its assembly
  and copies them into the document. [`Directory.Build.targets`](../resume-constructor-core/Directory.Build.targets)
  removes it from every project, so no assembly holds its code. A route is not given a summary or a description
  in code either.
- An enum is the list of its pinned names and never offers `Unknown`. A number is typed as a number, with no
  string form.
- An error answer is described as `ProblemDetails` with the members `traceId`, `code` and `errors`. `code` is a
  value of the contract enum `ProblemCode`. `errors` is a list of `FieldErrorResponseDto`, each with `field`,
  `code`, a value of the contract enum `FieldErrorCode`, and `limit`. Every answer with a status from `400` on is
  described so. Enforced by `ProblemDocumentTests`.
- A field error names a nested member by its path with dots: the JSON names from the body down, such as `role.start`. A
  path through a list names the list and no position in it, such as `runs.link`. A review item.
- Every operation declares its success answer, an answer whose status starts with `2`, so a generated call has
  the type of its answer. Enforced by `ProblemDocumentTests`.
- A nullable member of a response DTO is not required in the document, because the JSON contract leaves a null
  member out of an answer. A request DTO keeps its required list. Enforced by `ProblemDocumentTests`.
- A product route is mapped with an operation name in camelCase (`getServiceStatus`) and one tag in kebab-case
  (`service-status`), because a client generator names its calls after the first and its files after the second.
  The tests check this for the status route; for a new route it is a review item.
- A response carries codes and values, never a sentence for a person to read: an enum of the contract, or
  `ProblemDetails` with a `traceId`, a `code` and `errors`. The client turns them into text. That no DTO holds
  such a sentence is a review item.
- Two kinds of routes are mapped and left out of the document, each with `ExcludeFromDescription`. The callback
  of a sign-in with Google, `GET /api/account/google/callback`, is no request of the web app: the identity
  provider sends a browser to it, and its answer is a redirect that a client cannot read, so a generated call of
  it would be of no use. The routes of the Google stand-in under `/dev/google-stand-in/` are no part of the
  product: they stand in for the identity provider in local runs and tests. The committed copy of the document
  therefore holds neither. Enforced by `UnpublishedRouteTests`.

## Enums

- An enum of the HTTP contract starts with `Unknown = 0`, which is never sent and never accepted, and every member
  pins its wire name with `[JsonStringEnumMemberName]`. Enforced by `ContractTypeTests`.
- Values are only added, never renamed or removed. A new value of an enum in the published contract is still a
  change of the contract: the web app checks an answer against the values of its committed copy and rejects a
  value it does not know. So the copy is written again and the web app is updated before the backend sends the
  new value. A review item.

## Time

- Time is a `DateTimeOffset`, read from an injected `TimeProvider`. Reading the current time from `DateTime` or
  `DateTimeOffset` is banned (`RS0030`). Using the `DateTime` type or the static `TimeProvider.System` is a
  review item. `TimeProvider.System` is named once, in the registration of Application.
- One exception, inside DAL: ASP.NET Core Identity counts three times on the system clock and not on the injected
  `TimeProvider`. They are the lifetime of the token of a verification link, the lifetime of the token of a reset
  link, and the time an account stays locked after too many wrong passwords.
  [0005 Accounts on Identity inside DAL](decisions/0005-accounts-on-identity-inside-dal.md) records why. Product
  code still reads time only from the injected `TimeProvider`: the exception is what Identity does, and no line
  of the product reads the system clock. A test clock therefore does not move these three times. A test of one
  of them sets a short time by a setting of the section `Account`, on a host of its own, and waits in real time:
  `AccountLinkStoreTests` for the two lifetimes and `AccountSignInStoreTests` for the lockout.

## Errors

- An unhandled exception becomes a `500` ProblemDetails body (RFC 9457), and an empty error response gets a
  ProblemDetails body too. No exception text reaches a client, in any environment. Enforced by the tests in
  `IntegrationTests/Http/`.
- A client decides by the member `code` of an error answer, a value of the contract enum `ProblemCode`, and
  never by its `title` or its `detail`. The server sends no sentence for a user: an answer that an endpoint
  writes has no `detail`, and the client shows its own text for a code.
- What is wrong with a field of a request travels in the member `errors`: one item for a field, with `field`, the JSON
  name of the member of the request or [its path with dots](#published-contract), `code`, a value of the contract enum
  `FieldErrorCode`, and an optional `limit`, the least or the greatest length.
- An endpoint writes an error answer only through `ProblemResults`: `Problem` for a status with a code,
  `Validation` for `400` with the code `ValidationFailed` and the field errors, and `Unavailable` for `503`
  without a code, which only the start of a Google sign-in answers, when the identity provider cannot be
  reached. A review item.
- An answer the framework writes gets a code by its status only for `401` (`NotSignedIn`) and for `429`
  (`RateLimited`), and only when it has no code yet. No other status gets a code.
- A JSON body that cannot be bound answers `400` as a problem body in every environment, never `500`.
- `ProblemCodeTests` in `IntegrationTests/Http/` enforce the four rules above that are not a review item.
  [0004 Error codes and request protection](../../../docs/architecture/decisions/0004-error-codes-and-request-protection.md)
  records the decision and what each code means.
- A missing session is the code `NotSignedIn` with the status `401`, on every route that needs a session.
  `LanguageTests` in `IntegrationTests/Account/` enforce it, and the rules of a session are under
  [Sessions](#sessions).

## Request protection

The browser sends the session cookie by itself, so a page of another site can make a signed-in browser call the
service. The request header and the JSON-only rule stand against that, the limits per client address stand
against guessing a password and flooding an inbox, the limit per account slows how fast one account makes the
database grow, and the greatest size of a request body stands against a request that makes the service read and keep
more than it needs. `RequestHeaderTests`, `RateLimitTests`, `ContentChangeLimitTests` and `RequestBodyLimitTests` in
`IntegrationTests/Protection/` enforce the rules below, unless a rule says that it is a review item.
[0004 Error codes and request protection](../../../docs/architecture/decisions/0004-error-codes-and-request-protection.md)
records the decision.

- Every request under `/api` whose method is not `GET`, `HEAD` or `OPTIONS` carries the request header of the
  contract, `ApiHeaders.Request`, with exactly the value `ApiHeaders.RequestValue`. A request without it, or with
  another value, answers `400` as a problem body with the code `RequestHeaderMissing` and reaches no endpoint. A
  plain HTML form cannot set a custom header, and a script of another origin cannot send one without the consent
  of the service, which it never gives.
- `RequestHeaderMiddleware` makes the check from the path and the method only. It needs no endpoint, so a new
  route that changes something is covered without any code, and a path under `/api` without a route is refused
  too. `RequestHeaderTests` reads the mapped routes of the host, so a new route is tested without a change of
  the test.
- A route with the method `GET`, `HEAD` or `OPTIONS` needs no header, so it changes nothing. A review item.
- The one exception is the callback of a sign-in with Google, `GET /api/account/google/callback`, which signs an
  account in. The identity provider sends the browser to it, and a browser that comes from another site can send
  neither another method nor the header. The state value protects it instead: the start of a sign-in keeps a
  random state in the flow cookie of the browser and gives it to the provider, and the callback goes on only
  when the state of its address equals the one of the cookie. It compares the two in fixed time, before it reads
  or changes anything else. The cookie is used once, so a callback cannot be sent twice, and a page of another
  site cannot make a browser finish a sign-in that this browser did not start. The callback reads the state, the
  error value and the code of its address and nothing else of the request, and every answer of it is a redirect
  to a page of the web app under `App:PublicAddress`, never to an address a request names, also when the work of
  the callback fails with an exception, which `GoogleCallbackErrorTests` prove. A reviewer of a new `GET` route
  checks that it is not a second exception. `GoogleCallbackRefusalTests` and `GoogleSignInFlowTests` in
  `IntegrationTests/Google/` and `UnpublishedRouteTests` in `IntegrationTests/OpenApi/` enforce it, and
  [0007 Google sign-in through an identity port](decisions/0007-google-sign-in-through-an-identity-port.md)
  records the decision.
- A request body is JSON only. A body that a plain HTML form can send, such as a form body, answers `415`.
- The check stands after request logging, so a request it refuses writes its request log line, and before the
  rate limiter, so a request it refuses takes no permit of a limit. Otherwise a page of another site, which
  can make a browser send a request without the header, could use up the permits of a visitor's address. The
  [API project's document](../resume-constructor-core/ResumeConstructor.Core.API/docs/README.md#pipeline-order)
  lists the whole order of the pipeline.
- Nine limits count the requests of one client address: sign-up, sign-in, send-again, forgot-password, the two
  routes that use a link, verify-email and reset-password, and the three routes of Google sign-in that cost
  something, the start, the callback and the sign-up. Each is a policy class with a `Name` constant
  (`SignInLimitPolicy.Name`), with a permit limit and a window from the section `RateLimits` of the settings.
  The section has eight entries, and seven of them belong to these nine limits; the eighth, `ContentChange`, is
  the limit per account below. The limit of a route that uses a link takes the numbers of the route that sends
  that link, `ResendVerification` for verify-email and `ForgotPassword` for reset-password, and counts on
  its own, so the two routes do not share their permits. A route takes a limit with `RequireRateLimiting` and
  the name of the policy. A limit counts every request that passed the header check, whether it succeeds or
  not, and has no queue. `VerifyEmailTests` and `ResetPasswordTests` in `IntegrationTests/Account/` enforce the
  limits of the two routes that use a link, and `GoogleStartTests`, `GoogleSignUpTests` and `GoogleLimitTests`
  those of Google sign-in. `GoogleLimitSettingsTests` enforce that none of the three is switched off by a
  setting.
- The route that adds a password takes the limit of reset-password, `ResetPasswordLimitPolicy`, and shares its
  count, because both cost one password hash. `PasswordWayInTests` enforce that it is limited. The two routes that
  remove a way in take no limit: each needs a session, sends nothing and checks no secret.
- One limit counts the changes of one account to everything the user wrote or chose, 600 in ten minutes by
  `RateLimits:ContentChange`. A person who types cannot reach the number. The limit is the endpoint filter
  `ContentChangeLimit` on the group of the routes that change something in the library, once for the whole group. A
  later route of this kind stands in a group with the same filter. All routes under it share one count, whichever
  client of the account sends the change, and no change is counted for another account.
- The limit per account bounds how many changes an account makes in a time, and so it slows the growth of the
  database. It does not bound how much is stored. Each change stores a record that is kept, and the records differ in
  size: an order records every item that moved, each with its whole state before and after. The history of an account
  gets its bound with the history screen in Phase 16, which decides how long history is kept.
- The limit per account stands at the endpoint and not at the rate limiter. The rate limiter runs before
  authentication, where no request has an account yet, so a policy there would count all accounts together and
  one account could lock out every other. An endpoint filter runs after authorization, when the account of the
  session is known.
- A request that is refused for its header, its missing session or a body that cannot be read as the JSON of the
  route takes no permit of an account. A body of another media type than JSON is one of those. A request that
  reaches the filter takes one, also when it is refused after that: a change that a rule refuses, an empty body,
  the JSON value `null`, and an id in the path that is no id.
- `GET /api/library` takes no limit: a read stores nothing. `ContentChangeLimitTests` enforce it.
- The client address is the remote address of the connection. An IPv4 address counts whole, also when it
  arrives in its IPv6-mapped form. An IPv6 address counts by its network, the first 64 bits: one subscriber
  holds a whole such network, so a client that changes the rest of its address stays one client. A host behind
  a reverse proxy sees the address of the proxy, so every client shares one limit there until the host reads
  the forwarded address, which comes with the proxy.
- A request over a limit answers `429` as a problem body with the code `RateLimited` and a `Retry-After` header
  in whole seconds, which is never longer than the window of the limit.
- The callback of a sign-in with Google is the one route whose limit answers otherwise. Its caller is a browser
  that shows whatever the answer is, so a callback over its limit (`GoogleCallbackLimitPolicy`, with the
  numbers of `RateLimits:GoogleCallback`) is sent to the sign-in page of the web app with the result `failed`,
  as after every other refusal of the callback: the status `302`, no body and no `Retry-After`. The answer
  deletes the flow cookie, so the sign-in the callback carried has ended, and reads nothing of the request.
  `GoogleLimitTests` in `IntegrationTests/Protection/` enforce it.
- Every limit but that of sign-in counts in a fixed window. Sign-in counts in a sliding window of ten
  segments (`SignInLimitPolicy.Segments`): a spent permit comes back when its segment leaves the window, which
  is nine tenths of the window after the request at the earliest.
- A locked account is answered exactly as an address without an account: `401` with the code
  `InvalidCredentials`, the same body and headers, no `Retry-After` header, and the work of one password hash,
  whatever the password is and whichever client address asks. Only an account that exists can be locked, so any
  other answer would tell that an address has an account. The account stays locked for
  `Account:LockoutDuration`, and the right password is refused until then. `SignInTests` and
  `AccountSignInStoreTests` in `IntegrationTests/Account/` enforce it, with a second client address and with
  tries that are split over two windows.
- The sign-in window, less one segment, is longer than the time an account stays locked
  (`Account:LockoutDuration`), so a client that used up its tries is refused for every address until the
  lockout has ended. The rule is a second line: the answer of a locked account does not depend on it. A host
  whose settings break the rule does not start, and the error names both settings.
- A host whose permit limit or window is not greater than zero does not start, and the error names the setting,
  so no limit is switched off by a setting. A test raises or lowers a limit with a setting of its own host.
- A new route that sends an e-mail or checks a secret, such as a password or the token of a link, takes a limit
  policy: one of the existing ones, or a new class that derives from `ClientAddressLimitPolicy`. A review item.
- A new route that changes what the user wrote or chose stands in a group with `ContentChangeLimit`.
  `ChangeLogRouteTests` fail for a changing route of the library without a row in `RouteSamples`, and
  `ContentChangeLimitTests` for a row without the limit.
- A request body has at most 24576 bytes (`RequestBodyLimitMiddleware.MaxBodyBytes`). A larger one answers
  `413` as a problem body without a code and reaches no route, whether the request says its length or not. The
  check stands after the header check and the rate limiter, so no body of a request they refuse is read. A new
  route that needs a larger body gets a bound of its own, never a host without one. A review item.
- Sign-in hashes no value that no account can have: an address of more than 254 characters and a password
  longer than `Account:PasswordMaxLength` are answered `401` with the code `InvalidCredentials`, as a wrong
  password is, without a hash. `SignInLongValueTests` in `IntegrationTests/Account/` enforce it. A host that
  lowers `Account:PasswordMaxLength` refuses the longer passwords of the accounts it already has, so the
  setting is raised and not lowered.
- A request that the header check, a limit or the body limit refuses writes its request log line like any
  other. None of the three writes a log entry of its own, and the request log line holds no client
  address, so no client address reaches a log.

## Sessions

A signed-in browser holds one cookie, and the service keeps no list of sessions. `SessionTests`,
`LanguageTests`, `SignInTests` and `ResetPasswordTests` in `IntegrationTests/Account/`, `SessionLifetimeTests`,
`SessionStampTests`, `WayInStampTests` and `OutdatedSessionTests` in `IntegrationTests/Session/` and
`SessionStartupTests` in `IntegrationTests/Hosting/` enforce the rules below, unless a rule says that it is a
review item. [0005 Accounts on Identity inside DAL](decisions/0005-accounts-on-identity-inside-dal.md) records
why the session is built this way.

- The session is one cookie, `rc_session`: `HttpOnly`, `SameSite=Lax`, the path `/`, and an expiry, so it
  outlives the browser session. The section `Session` of the settings gives its lifetime
  (`Session:Lifetime`), whether it is `Secure` on every answer (`Session:CookieSecure`) and how often the
  security stamp is to be compared (`Session:StampCheckInterval`). The
  [API project's document](../resume-constructor-core/ResumeConstructor.Core.API/docs/README.md#session) lists
  every attribute and where it comes from.
- Authentication is one plain cookie scheme, `SessionAuthentication.Scheme`, registered in API. Its principal
  holds two claims, the id of the account and the security stamp the account had when it signed in, and nothing
  else: no address, no name and no role.
- No type of ASP.NET Core Identity is named above DAL. API signs in, signs out and reads the principal with the
  authentication services of ASP.NET Core, and asks the ports of `Application.Abstractions` about the account.
  A review item: no test stops such a type from being named there.
- A route that needs a session requires authorization (`RequireAuthorization`) and reads the id of the account
  with `SessionAuthentication.TryGetAccountId`. A request without a session, or with a cookie that cannot be
  read, answers `401` as a problem body with the code `NotSignedIn`. It is never a redirect: the answer has no
  `Location` header and no status of the 300 range, and the service has no sign-in page to send anyone to.
- A session whose account is gone answers the same `401` with the code `NotSignedIn`, and that answer deletes
  the cookie.
- `GET /api/account/session` always answers `200`, with the state `SignedIn` and the address and the language
  of the account, or with the state `SignedOut` and nothing else. It is the one source of who is signed in: the
  app reads no cookie and keeps no copy of the state. The answer is never stored (`Cache-Control: no-store`).
  A request that reads as signed out and still carries the cookie gets the cookie deleted, whether the cookie
  was broken or its account is gone, so the answer does not tell the two apart.
- Sign-out, `POST /api/account/sign-out`, deletes the cookie of the one browser that calls it and answers `204`,
  also for a caller who is not signed in. It ends no other session of the account.
- The lifetime slides. A session that is not used for `Session:Lifetime` ends. A request in the second half of
  the lifetime gets the cookie again, and the session lives a full lifetime from then; a request in the first
  half gets no cookie. `SessionLifetimeTests` prove it on a test clock, and they prove that a second host on
  the same database accepts the cookie and a host on another database does not.
- A session ends in four ways: by sign-out, by a password reset, by a change of a way in and by the lifetime.
  Sign-out ends the session of one browser. A change of a way in ends every session of the account but the one
  of the browser that made it, as a rule below says. A successful password reset,
  `POST /api/account/reset-password` with the answer `204`, ends every session of the account: the session of
  the browser that did the reset at once, by the answer, and every other session through the security stamp,
  at its stamp check.
- The answer of a successful password reset deletes the cookie of the browser that did it, as the answer of
  sign-out does, whether that browser was signed in or not. So the browser that did the reset reads as signed
  out with its next call and does not wait for a stamp check. An answer that sets no password, `400` for a new
  password that breaks a rule or for a link that cannot be used, leaves the session as it was. No answer of the
  route signs anybody in. `ResetPasswordTests` prove it, with one test on a host whose stamp check is not due
  for forty days, so the sign-out can only come from the answer.
- A password reset ends every other session of the account through the security stamp. Setting a password again
  changes the stamp of the account. Once the cookie of a session is as old as `Session:StampCheckInterval`,
  `SessionCookieEvents` compares the stamp in the principal with the stored one through
  `ISessionService.IsStampCurrentAsync`. A session whose stamp is current gets the cookie again with a new issue
  time, so the account is asked once in an interval and not on every request. A session whose stamp is
  outdated, or whose account is gone, ends: it reads as signed out, a route that needs a session answers `401`
  with the code `NotSignedIn`, and the answer deletes the cookie. `SessionStampTests` prove the check, and
  `ResetPasswordTests` prove it after a reset through the route, on a test clock.
- The stamp check leaves a window: between a password reset and the next check, at most one interval, a session
  of another browser still works. A shorter interval narrows the window and reads the account more often. In
  that window the session reads, and it changes the language, but it changes no way in, as the next rule says.
- A session that has ended changes no way in, also before its next stamp check. Adding or removing a password,
  and storing or removing a link to a Google account, is asked for with the security stamp of the session, and
  the data access layer compares it with the stored stamp in the try that makes the change, right before the
  write. The write holds only for the version of the account row that was read, so a password reset that commits
  in between makes the try repeat and then fail the comparison. Nothing is stored, and the answer is the one of
  a session whose account is gone: `401` with the code `NotSignedIn` and the end of the session, and the result
  `failed` with no new cookie at the callback of a connect. The start of a connect compares the stamp too. So
  whoever holds a session that a reset should have ended cannot turn it into a lasting way into the account. A
  change that the ways in themselves refuse, such as the removal of the last one, is answered with that refusal,
  whatever the stamp. `OutdatedSessionTests` prove it with two browsers and a reset between them. A new route
  that changes a way in reads the stamp with `SessionAuthentication.TryGetSession` and passes it on. A review
  item.
- A change of a way in renews the security stamp. A way in is a password or a link to a Google account, and
  adding or removing one gives the account a new stamp, which outdates every session of the account. The route
  that made the change issues the cookie of this browser again, with the new stamp, so the browser that made
  the change stays signed in. The routes that add a password, remove a password and disconnect Google do so
  through `WayInAnswers`; a connect ends at the callback, which issues the cookie itself before it redirects.
  Every other session of the account ends at its next stamp check. An answer that changes nothing sets no cookie
  and ends no session. `WayInStampTests` prove it on a test clock for the two routes of the password,
  `GoogleUnlinkTests` for the disconnect and `GoogleConnectTests` for the connect. A new route that changes a
  way in answers through `WayInAnswers`. A review item.
- Two requests of one browser at the same moment are the accepted exception to "the browser that made the change
  stays signed in". A request that is due for a stamp check can find the earlier stamp current and renew the
  cookie while the other request changes a way in. When the renewed cookie arrives last, the browser keeps the
  earlier stamp: it is refused at its next change of a way in, signed out at its next stamp check at the latest,
  and the user signs in again. Of two changes at the same moment, the second can find the stamp of its session
  outdated by the first, which ends the session in the same way. Nobody gains access by it, and the change that
  was made stays. A review item.
- A host outside the Development environment refuses to start when `Session:CookieSecure` is not `Always`, and
  the error names the setting. So no such host issues a session cookie that a browser would send over plain
  HTTP. Only the Development settings file lets the cookie follow the request, because the local run is on
  plain HTTP. `SessionStartupTests` prove it.
- A new route that reads or changes something of one account requires authorization. `WrongUserTests` fail for a route
  under `/api/` that asks for no session and is not on their list of public routes. That the reason on the list is a
  good one is a review item.

## The linking rule

A sign-in with Google opens an account only when that account stores a link to this Google account, and a
Google account is known by its subject, the identifier Google gives it, never by its e-mail address. So an
address of Google that equals the address of an account opens nothing and links nothing. The rule is one
method, `GoogleSignInService.CompleteAsync` in `Application/Account/`, which reads from top to bottom. The
tests are in `IntegrationTests/Google/`: `LinkingRuleTests` holds one test per case, and the two cases that
end well are also tested in `GoogleSignInFlowTests`.
[0007 Google sign-in through an identity port](decisions/0007-google-sign-in-through-an-identity-port.md)
records the decision.

| Case | What happens | Test |
|------|--------------|------|
| An account stores a link to the Google account | The account is signed in, whatever address Google reports for its account and whether or not Google calls that address verified | `Callback_LinkedAccount_SetsTheSessionCookieAndRedirectsToSignIn`, `Callback_SameSubjectWithAnotherAddressAtGoogle_OpensTheSameAccountAndKeepsItsAddress`, `Callback_LinkExistsAndGoogleDoesNotVerifyTheAddress_SignsIn` |
| No link, and Google does not call the address verified | Nothing is made and nothing is opened. The result is `email-not-verified` | `Callback_NoLinkAndGoogleDoesNotVerifyTheAddress_MakesAndOpensNothing` |
| No link, and an account whose address is verified holds the address | The account is neither opened nor linked, also when it is linked to another Google account. The result is `account-exists` | `Callback_NoLinkAndAVerifiedAccountOfTheAddress_OpensAndLinksNothing`, `Callback_VerifiedAccountLinkedToAnotherGoogleAccountOfTheSameAddress_OpensNothing` |
| No link, and no account holds the address, or only one that never verified it | A sign-up with Google starts: the browser gets the cookie of a pending sign-up and goes to the page that finishes the sign-up. No account is made yet, and an unverified account is neither opened nor changed | `Callback_NewAddress_SetsThePendingSignUpCookieAndRedirectsToTheConsentPage`, `Callback_NoLinkAndAnUnverifiedAccountOfTheAddress_StartsASignUpAndOpensNothing` |
| A link leads to an account whose address is not verified | The product stores no such link, and the rule does not rely on that: nothing is opened. The result is `failed` | `Callback_LinkedAccountWhoseAddressIsNotVerified_OpensNothing` |

- A disconnect wins over a sign-in that runs at the same moment. The use case looks the link up again after it
  read the security stamp, and a link that is gone ends the sign-in as `failed`, so no session with the new
  stamp outlives the link. `Callback_DisconnectCommitsDuringTheLookUp_OpensNothing` enforces it.
- An account whose address is not verified is never opened, by a password or by Google: it belongs to nobody
  yet.
- The lockout after wrong passwords belongs to the password. A sign-in with Google neither asks for it nor
  resets the count of wrong passwords, so a locked account is opened through its link, and wrong passwords
  before and after a sign-in with Google count together. `Callback_LockedAccountWithALink_SignsIn` and
  `Callback_GoogleSignIn_DoesNotResetTheCountOfWrongPasswords` enforce it.
- The use case makes no account, links nothing and signs nobody in: it reports the outcome, and the HTTP layer
  sets the cookies. It writes no log line, so no code, no state value and no subject reaches a log through it;
  `Callback_AnyOutcome_WritesNoSecretToALog` reads every log line of a sign-in and of a sign-up that starts.

A link is stored at two places only, and neither compares an address to find an account to link:

- **The acceptance of a sign-up with Google.** When the visitor accepts the two documents, `GoogleSignUpService`
  makes the account through `IAccountRestartStore.CreateLinkedAsync`: the account with its verified address and
  no password, its consent rows and its link, in one transaction. Who signs up comes from the cookie of the
  pending sign-up, never from the body. An account that holds the address and never verified it is deleted
  whole in the same transaction, and the new account gets a new id, so a password or a link of an e-mail from
  before opens nothing. An account that verified the address since the callback, or a Google account that was
  linked since, ends the sign-up with the code `GoogleSignUpExpired` and changes nothing. `GoogleSignUpTests`
  and `UnverifiedReplacementTests` enforce it.
- **The connect on the account page.** A signed-in user links a Google account to the account of the session.
  The link is stored by the subject. The address of the Google account is not compared, need not be verified
  and is not stored, so it may differ from the address of the account, which stays. A Google account that is
  linked to another account is refused with `google-in-use`, and an account has one Google link at most.
  `GoogleConnectTests` enforce it.

## Request log

- Each request writes one log line with the method, the path, the duration and the status code that the client
  gets, also when an endpoint throws. The health endpoint writes none. Enforced by the tests in
  `IntegrationTests/Http/`.
- The query of a request is never logged. The line of the request log holds the path without the query, and
  no header and no body. The reason is the callback of a Google sign-in: its query carries the code and the
  state value, and the query of the page of the stand-in carries the state value and the nonce.
- The web host has request lines of its own, "Request starting" and "Request finished" in the category
  `Microsoft.AspNetCore.Hosting.Diagnostics`, and both hold the query. The host keeps them out with a floor that
  is set in code, `AddRequestLineFloor` of `Hosting/HostLogging` in CompositionRoot: nothing of that category is
  written below `Warning`, whatever level a setting asks for, under `Logging:LogLevel` or under the name of a
  log provider. The
  [host document](../resume-constructor-core/ResumeConstructor.Core.CompositionRoot/docs/README.md#rules)
  describes the floor.
- A route that sends a browser to an address with a secret in it, as the page of the stand-in does with the
  code and the state value, writes the redirect to the response itself. A redirect result of the framework
  logs its destination.
- Enforced by `GoogleSecretLogTests` in `IntegrationTests/Google/`. Every flow with Google runs on a host that
  is asked for every level of every category, and no entry holds a code, a state value, a nonce, a Google
  subject, the client secret, a cookie value or a password.
  `Host_RequestLineCategorySetToTheLowestLevel_WritesNoLineOfThatCategoryBelowWarning` proves the floor and
  `Callback_AnyRequest_IsLoggedWithItsPathAndWithoutItsQuery` the line of the callback. `SecretLogTests` in
  `IntegrationTests/Account/` is the same proof for the account flow with a password.

## Health checks

The tests in `IntegrationTests/Health/` enforce the rules below, unless a rule says that it is a review item.
The check of the identity provider has its tests in `GoogleHealthTests`, in `IntegrationTests/Google/`.

- `GET /health` reports the registered health checks. Only the statuses and the durations reach a client: no
  description, exception, data or tag of a check.
- An external dependency has a health check, registered by hand by the layer that owns the dependency, with no
  health check package. The database is the first one: DAL registers `DatabaseHealthCheck` under the name
  `database`. The check asks the reader that the service status route asks, so it is Healthy when the database
  file opens and holds every committed migration and none that the build does not know, and Unhealthy otherwise. The
  mail adapter is the second one: its own project, `Integration.MailCatcher`, registers `MailCatcherHealthCheck` under
  the name `mail`. The check is Healthy when the folder of the catcher is there or can be made, and Unhealthy when the
  file system refuses. The identity provider is the third one: the project of its client, `Integration.Google`,
  registers `GoogleHealthCheck` under the name `google`. The check reads one flag of the client, whether a configuration
  of the provider is held, and asks the provider nothing: it is Healthy when a configuration is held and
  Degraded when none was loaded yet. A request to `/health` never causes a call to the provider. The warm-up of
  the client, `GoogleWarmUp`, loads the configuration once right after the host started, bounded to five
  seconds; a later sign-in that needs the configuration loads it too. A host that cannot reach its provider
  still starts, writes one warning and reads Degraded until a load succeeds. That a new external dependency
  comes with its check is a review item.
- A health check has exactly one of the tags `critical` and `non-critical`. The database check is `critical`:
  the service cannot work without its database. The mail check is `non-critical`: signed-in users can work
  while e-mail is down, so a failing mail adapter degrades `/health` and never takes the product out of a load
  balancer. The check of the identity provider is `non-critical` too: sign-in with a password works while the
  provider is away. A test reads the registrations of the product host and fails on a check with neither tag or with
  both.
- The HTTP layer reads the tags. `HealthResponseWriter` is the one place that decides the overall status and the
  status code, from the status and the tags of each check:
  - a check that is Unhealthy and tagged `critical` makes `/health` Unhealthy (`503`);
  - a check that is Unhealthy and tagged `non-critical`, or that is Degraded, makes it Degraded (`200`);
  - a check with neither tag, or with both, counts as `critical`.
- The entry of a check in the body always shows the check's own status, whatever its tag.

## Versions

- The version is one value, `VersionPrefix` in `Directory.Build.props`. Nothing else states a version.

## Review checklist

No tool checks these rules yet, so a reviewer does:

- the layer graph table matches the Allowed dependencies sections of the projects;
- Domain uses only the base class library, and Application uses no infrastructure type;
- no code gives SQL text to the model builder or to the connection of the context;
- no exemption allows a bulk write or a lifted filter on a table with user data;
- a use case, a port and a job that touch user data take the account id as an argument;
- an `.Abstractions` project other than the HTTP contract holds no behaviour;
- an implementation project has exactly one public type, its registration class, besides the scaffolded
  migration classes of DAL;
- entities, options classes and DTOs outside the HTTP contract follow the type rules;
- no code other than `JsonContract.Configure` changes the JSON options;
- every product route has an operation name and one tag;
- no response DTO holds a sentence for a person to read;
- an endpoint writes an error answer only through `ProblemResults`;
- a new code of an error answer is a new value of a contract enum, `ProblemCode` or `FieldErrorCode`, so the
  copy of the document is written again in the same pull request;
- a route with the method `GET`, `HEAD` or `OPTIONS` changes nothing; the callback of Google sign-in is the one
  exception;
- a new route that sends an e-mail or checks a secret takes a limit policy;
- no type of ASP.NET Core Identity is named above DAL;
- a route on the list of public routes in `WrongUserTests` has a good reason to ask for no session;
- no code uses the `DateTime` type or the static `TimeProvider.System`;
- mapping is written by hand;
- a domain enum does not appear in the HTTP contract;
- a new external dependency comes with its health check;
- contract enum values are only added;
- a package under `packages/` names nothing of the product.

When one of these gets a check, it moves out of this list.
