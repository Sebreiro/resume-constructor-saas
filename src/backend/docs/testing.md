# Backend testing

The backend has three test projects. All of them are xUnit v3 executables that run on Microsoft.Testing.Platform,
and all of them follow the production code rules; [code style](code-style.md#tests) lists the few differences.

| Project | What it proves | How it runs |
|---------|----------------|-------------|
| `ResumeConstructor.Core.IntegrationTests` | The behaviour of the product | The real host in process |
| `ResumeConstructor.Core.ArchitectureTests` | The structure rules: docs, references, contract types, source files, workflows | Reads the working tree and the contract assembly |
| `Sebreiro.CodeRules.Analyzers.Tests` | Every analyzer rule | Compiles samples in memory |

## Behaviour is tested through the host

There is no project of isolated unit tests for product code. A behaviour is tested the way a client meets it:
through the real host, its middleware, its JSON settings and its registrations. The
[decision record](decisions/0002-tests-are-integration-tests.md) states why. A piece of pure logic that is hard
to reach through HTTP may be tested directly in the same project; `InternalsVisibleTo` already gives the
integration tests access to the internals of every product project. The test project does not reference the
application layer or its abstractions, so the tests that run a type of that layer by hand, such as a use case of the
library, the sender of the e-mail queue, the signal of the mail worker and the retry delay, load it by its name from
the assembly of the application layer, which arrives with the host.

## Writing an integration test

- Tests are grouped by feature in folders. `Account/`, `Health/`, `Hosting/`, `Json/`, `Library/`, `Mail/`,
  `OpenApi/`, `Outbox/`, `Persistence/`, `Protection/`, `ServiceStatus/` and `Session/` match the production folders of
  the same names, `Domain/` holds the direct tests of the domain project, `Google/` holds the tests of Google sign-in
  through every layer, with its client and its stand-in, `Http/` holds the tests of the pipeline as a whole, and
  `Infrastructure/` holds what the tests share. The
  [test project's document](../resume-constructor-core/ResumeConstructor.Core.IntegrationTests/docs/README.md)
  says what each folder proves.
- A test method is named `Method_State_Expected`, in exactly three parts. Enforced by `TestNameTests`.
- A public test class and a public test method have an XML doc comment that says what the test proves
  (`CS1591`).
- The host is always a `ResumeApiFactory`. Constructing a plain `WebApplicationFactory` and using a `TestServer`
  directly are banned (`RS0030`), and no other class derives from `WebApplicationFactory` (`SourceFileTests`), so
  every test host is built the same way.
- A test changes the host through the factory: test-only services through its constructor or
  `ConfigureTestServices`, settings through `UseSetting`. A test never changes the environment variables of the
  test process.
- A test that needs a database uses the database file of its own host. It never uses the database file of
  another test, the database of a local run or an in-memory database; [Database tests](#database-tests)
  describes the harness.
- Assertions use Shouldly. `Xunit.Assert` is banned (`RS0030`).
- Tests of one class run in order and classes run in parallel, the xUnit default. Do not enable
  `ParallelMode.All`.
- A test awaits with the test's cancellation token, `TestContext.Current.CancellationToken` (`xUnit1051`).

## Account tests

The helpers of an account test are in `Infrastructure/`. A test uses them and not a port of the product, so it
does not depend on the shape of a port.

- **The settings of a test host.** Every host of a `ResumeApiFactory` gets the values a test needs, in every
  environment: the public address `https://app.test`, the local mail catcher with the sender
  `no-reply@app.test` and a mail folder of its own, a low password hash iteration count, no wait between two
  e-mails to one account, a mail poll time of one hour and rate limits that no test reaches. It also gets all
  four settings of the identity provider, `Google:Provider`, `Google:Authority`, `Google:ClientId` and
  `Google:ClientSecret`. In Development they name the stand-in with its fixed client values, at
  `http://localhost/dev/google-stand-in`, where the in-process host reaches itself. In every other environment
  they name Google itself, with client values that are no values of a real client. A setting of the factory wins
  over the user secrets and the environment variables of the machine, so the real values of a developer never
  reach a test; `HostSettingsTests` prove it. A test that needs another value sets it with `UseSetting` on a
  host of its own. Every client of the factory sends the request header that a changing request must carry.
- **An account.** `TestAccounts.SignUpAsync` signs an address up through the route, with the body of
  `TestAccounts.ValidSignUp` and the password `TestAccounts.Password`. `TestAccounts.CreateVerifiedAsync` does
  the same and verifies the address, and `TestAccounts.SignInAsync` then signs in; a client of the factory keeps
  the session cookie. `TestAccounts.AddStoredAsync` puts one account row into the database with no request, so
  the test decides alone which rows its host stores.
- **An e-mail.** An e-mail of a test host is a file in `ResumeApiFactory.MailFolder`.
  `CaughtMail.WaitForAsync` waits for the newest e-mail of one recipient and `CaughtMail.ReadAll` reads every
  e-mail of the folder. The caller bounds the wait with a token that ends after a time-out, so a missing e-mail
  fails the test and never hangs it. `MailLink.Parse` reads the one link of a caught e-mail the way the page of
  the app reads it: the path of the page, the account id and the token. It refuses an e-mail with no link or
  with more than one, such as the "you already have an account" e-mail.
- **When an e-mail leaves.** A use case tells the mail worker of every e-mail it queued, so on every test host
  the e-mail of a sign-up, of a resent verification and of a forgotten password is sent at once and its queue row
  is deleted. A test therefore proves that an e-mail was queued by the mail stamp of the account and the kind,
  which stays, and never by the queue row. A test that asserts on a stored queue row makes the account with
  `AddStoredAsync` and queues through the account port, and through no route. A test that needs the worker to
  send by time alone sets `Mail:PollInterval` to 100 ms on its own host.
- **Time.** `TestClock` takes the place of the `TimeProvider` of a host through the test services of the
  factory, and `Advance` moves it. It moves what the product counts itself: the lifetime of the session cookie,
  the stamp check of a session and the due times of the e-mail queue. No such test waits in real time. The
  catcher names a file by the time of the host's clock, so a test that reads two e-mails to one recipient in
  order moves the clock between them. A test of the session lifetime or of the stamp check sends the cookie
  itself, because a client that keeps cookies drops them by the real clock.
- **The three times Identity counts.** The lifetime of the verification link, the lifetime of the reset link and
  the time of a lockout are counted by ASP.NET Core Identity on the system clock, and no test clock moves them.
  A test of one sets a length of a second or two (`Account:VerificationLinkLifetime`,
  `Account:ResetLinkLifetime`, `Account:LockoutDuration`) on a host of its own and waits in real time.
  [0005 Accounts on Identity inside DAL](decisions/0005-accounts-on-identity-inside-dal.md) records the
  exception. A host with a short lockout keeps `RateLimits:SignIn:Window` long enough, because a host whose
  sign-in window does not outlast the lockout does not start.
- **Limits.** A test host has no client address, so every call of one host counts as one client. A test of a
  limit lowers the number with `UseSetting` on a host of its own. A test that needs more than one client adds
  the test-only middleware `ClientAddress` to its host and makes a client per address with
  `ClientAddress.CreateClient`: the middleware sets the address the client names as the remote address of the
  connection, where the product reads it.

## What one host costs

Almost every test starts a host of its own, so a run starts more than a thousand hosts in one process, and the cost of
one host decides how long the run takes. Two things make up most of that cost, and the factory keeps both small.

**The routes.** ASP.NET Core writes and compiles the code that reads the request of a route and calls its handler while
the host runs. That is most of the processor time of a test host, and it grows with every route of the product. The
framework also builds all routes twice in each host. The first time is only for a cache of the authorization policies.
`PoliciesWithoutCache` turns that cache off in a test host, so the routes are built once; the policy of a route is then
made at each request, by the same code. The product keeps the cache, because it starts once and answers many requests.

**The hosts before it.** A host that stays in memory after its test keeps its compiled code too, and the more of that
code there is, the longer the runtime takes to compile more. So when nothing frees the hosts, every test is slower than
the one before it. Three things kept a disposed host in memory, and `ResumeApiFactory` ends each of them:

| What kept the host | What the factory does |
|--------------------|-----------------------|
| The timer with which the HTTP client factory changes a handler after two minutes | The handler of the in-process server is never changed (`SetHandlerLifetime`) |
| The limiter that the rate limiter middleware makes for itself and never disposes, with a timer that runs every 100 ms | `PipelineLimiters` disposes it with the host |
| The watch of the user secrets file, which a host does not close; only on a machine that has user secrets | A test host does not watch its settings files (`hostBuilder:reloadConfigOnChange`) |

Measured with 800 hosts on four cores, each with a signed-in account and a full library:

| | Time per host, first 100 | Time per host, last 100 | Hosts in memory at the end |
|---|---|---|---|
| Routes built twice, hosts kept | 266 ms | 799 ms | 801 |
| The factory as it is | 220 ms | 184 ms | 2 |

`HostCostTests` in `Hosting/` guard both. They count how often a host builds a route, and how many disposed hosts are
still in memory. They measure no time, because the time of a run depends on the machine.

What to avoid:

- a timer, a thread, a watch of files, a static event or a static list that outlives its host, in the product and in a
  test. `HostCostTests` fail for one in the product;
- a second reader of the routes at the start of the host, such as a service that takes `EndpointDataSource` and reads it
  in its constructor: it builds every route once more;
- a second host in a test that needs only one;
- the [request delegate generator](https://learn.microsoft.com/aspnet/core/fundamentals/aot/request-delegate-generator/rdg)
  as a way to save the compilation. In ASP.NET Core 10 it changes answers of the product: a body that is empty or
  `null` is refused before the filters of a group run, so such a call takes no permit of the limit of content changes,
  and an empty value of a number in the query, such as `?version=`, is read as `0` and not refused.
  `ContentChangeLimitTests` and `ContactTests` fail with it.

## Coverage gate

The integration test run must cover at least 90% of the lines and 80% of the branches of the product assemblies,
and the analyzer test run the same share of the analyzer assembly. CI fails below either value. A change that
drops coverage adds tests; it never lowers a threshold.

To measure locally, from `src/backend/resume-constructor-core/`:

```sh
dotnet tool restore
dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release \
  --coverage --coverage-output-format cobertura --results-directory artifacts/coverage
dotnet reportgenerator "-reports:artifacts/coverage/**/*.cobertura.xml" "-targetdir:artifacts/coverage/summary" \
  "-assemblyfilters:+ResumeConstructor.Core.*;-*Tests" "-reporttypes:TextSummary"
```

## Review checklist

No tool checks these rules, so a reviewer does:

- a test folder matches the production folder of the feature it tests;
- a test changes a host only through the factory and never changes the environment variables of the process;
- no test uses an in-memory database, the database file of another test or the database of a local run;
- `ParallelMode.All` is not enabled.

## Database tests

The tests that need a database run on SQLite files through EF Core, the engine the product itself runs on today.
Nothing is installed or started for them: no database server and no other program beside the tests.
[0003 Database tests run on SQLite](decisions/0003-database-tests-run-on-sqlite.md) records the decision, lists
what these tests cannot show, and says that they move to PostgreSQL in Phase 33.

- Every `ResumeApiFactory` has a temp folder of its own, and every host it builds gets a new database file in
  that folder, through the setting `Database:Path`. The host makes and migrates the file itself at its start,
  with the committed migrations, as the product does. No test makes the schema another way.
- Disposing the factory closes the pooled connections of the database driver and deletes the folder, so a test
  always disposes its factory (`await using`).
- Test classes stay parallel, because no two tests share a file.
- A test that removes or replaces the database file of its host calls `ResumeApiFactory.ClearConnectionPools()`
  first. On Windows a file stays locked while a pooled connection is open.
- A test that proves where the file is made, or that it cannot be made, gives the factory the `databasePath`
  itself and owns that place.
- A test gets a database that is not ready, without touching the file, by migrating the chain down to the empty
  database: it takes the factory of the context from the services of its host and asks the migrator of EF Core
  for the target `Migration.InitialDatabase`. `LaterMigration.AddAsync` makes a database look as if a later build had
  changed it: it writes a migration that no build has into the history.
- The tests in `Persistence/` prove the start-up step, the exit code of the real process, the migration chain
  down and up again, and the banned-API entries for raw SQL. They also prove that the database path has a default
  in the Development environment only: one test reads the settings of the host for Development without building
  a host, so the database of a local run is never opened, and one starts the real process in Production with no
  path and expects it to end. `KeyRingTests` prove that the keys of the session cookie and of the link tokens
  are stored in the database, so a second host on the same file reads what the first protected, and
  `TimeConventionTests` prove that every moment is stored as UTC ticks in a whole-number column.
  `MigrationChainTests` also prove that the build before the sections of the library, for which `EarlierBuild` stands,
  uses a library after the way down.
- Three classes in `Persistence/` prove that user data stays with its account. `OwnedContextTests` prove what a
  context reads, and that the deletion of an account leaves no row. `OwnedSaveTests` prove what a context saves and
  what the keys of the database refuse. `OwnedModelTests` walk the model of the host with `OwnedModelCheck` and fail
  on a table that has no owner and is not on the list in that check; small models with one mistake each prove the
  check itself. [User data](user-data.md#in-a-test) says how a test reads the rows of every owner.
- Two classes in `Library/` prove that a change of a library and its record are stored together. `ChangeLogTests` prove
  what the record holds: one entry for each item that was touched, every stored field before and after, and nothing for
  a change that changes nothing or is refused. `LibrarySaveTests` prove the saves that go wrong: a record that cannot be
  written, another save in between, a child added while its group is deleted, five saves at once, a failure that is
  tried only once, and a save that names no action, brings a row of the log of its own or changes the counter by hand.
  `LibraryFiller` fills a library with every kind of item through the port of the product, and `FailingLogInterceptor`
  lets the write of a record fail in the middle of a save.
- The tests of the use cases of the library run on `InMemoryLibraryStore`. `LibraryUseCaseStoreTests` make the same calls
  on that store and on the one of the product and expect the same answers, so what the others prove holds for the
  stored library too. A new use case joins that run.
- `LibraryAnswer` and `LibraryCalls` call the library routes as the app does. `LibraryAnswer.WithoutTheTraceId` gives
  the status, the headers and the body of a problem answer, so a test can prove that two answers do not differ.
- `ContentChangeLimitTests` prove the limit per account on the route that saves the profile, on a host of their own with
  a limit of one or two changes: what takes a permit and what does not, that two accounts count apart and two clients
  of one account together, and that a refused change stores nothing. Two cases run on a route that exists only in the
  tests: the one count over two routes, and an id in the path that is no id. One more calls every changing route of the
  library for an account that is over its limit, and expects 429 and no change.
- `LibrarySecretLogTests` prove that no text of a library is in any log entry of any level. A flow calls every changing
  route, first with refused values and then with stored ones, and once more on a host whose saves fail. The test
  collects the texts from the bodies of the flow and from the library it reads, so nobody lists them by hand. A later
  kind of item gets one `Step` for each of its routes: an invented text in every member of the body, one stored call
  that names an item no other step deletes, and refused calls for an old version, for a broken rule and for a body that
  cannot be read. `StepsOfAList` and `StepsOfAnInnerList` make the steps of an add and an edit from such values, for a
  list of the library and for one under an item. A member with an enum gets one more refused call, with a text the
  contract does not name. The dates (`start`, `end`, `issued` and `expires`) are not looked for, because
  their few digits stand in ids and times by chance. A changing route without a step fails the test.
- `LibraryLists` is the table of the lists that a user orders, with one entry for each. `LibraryOrderTests` prove the
  order and `CreationMomentTests` the moment an item was made for every entry, and an order route without an entry fails
  the first of them. `SectionProofs` adds and edits an item of such a list and compares the whole answer and the read of
  the library, with the items that it holds. `GroupProofs` have the steps for a list whose items hold a list that may be
  empty.
- Three walks cover the routes a host has mapped, so a later route cannot be forgotten. `MappedRoutes` reads the routes,
  and `RouteSamples` is the table with one row for each route that needs a session: the named ids of its call, its
  body, and the action of its change set. `RouteSamples.RowsOfAList` makes the four rows of a list: its add, edit,
  deletion and order. `WrongUserTests` fail for a route without a session that is not on their list
  of public routes, for a route with one that has no row, and for a row whose body lacks an id that the published
  document takes there, which `ContractIds` reads. They take each id of a row once from another user, and all of them
  together, and expect the answer for ids that nobody has. Then the caller deletes the same items of its own, and the
  call with their ids gets that answer too. Both users have a full library, and `StoredLibraryRows` compares the rows
  before and after a call. `ChangeLogRouteTests` call each changing route of the library as its owner and expect exactly
  one change set with the action of the row. The third walk is the one over the limit, above.
  [A new route](user-data.md#a-new-route) says what to add for one.
- A test that proves what a second host reads from the database of the first, as after a restart or with other
  settings, builds both hosts itself. It derives the second from the factory with `WithWebHostBuilder` and
  gives it the `Database:Path` of the first, or it gives two factories one `databasePath` in a folder it owns.
  `KeyRingTests`, `SessionLifetimeTests` and the tests of a link lifetime do so.

## Answers of external providers

The backend reaches two services outside the product: e-mail, through the mail port `IMailSender`, and the
identity provider, through the identity port `IIdentityProvider`. No test calls either of them over a network.

E-mail:

- The mail adapter of every test host is the local mail catcher, which is the adapter of the local run too. It
  sends nothing over a network and writes each e-mail as a file into the mail folder of the factory, where
  `CaughtMail` reads it. So a test meets the e-mail a user would get, and no test needs a mail service.
- `ScriptedMailSender` stands in for a provider that fails. A test puts it in place of the catcher through the
  test services of the factory: its first sends fail, as many as the test said, or all of them with
  `ScriptedMailSender.Always`, and it records every later e-mail in `Sent`. Its failure text holds the
  recipient, as the failure of a real mail service can, so a test can prove that the address reaches no log.
  `OutboxRetryTests` use it to prove the retries and the parking of an e-mail.

The identity provider is called over HTTP. Its harness is the
[Google stand-in](../resume-constructor-core/ResumeConstructor.Core.Integration.GoogleStandIn/docs/README.md)
inside the test host: a small OpenID Connect provider that runs in the same process, signs real tokens and
misbehaves when a test asks it to. There are no recorded responses and no `Fixtures/` folder.

- **No request leaves the process.** `ResumeApiFactory` gives the named HTTP client of the identity adapter the
  handler of the in-process server, for every host and in every environment. One method does so,
  `ResumeApiFactory.InProcessHandler`, and it is the one exemption of the ban on the test server:
  [decision record 0007](decisions/0007-google-sign-in-through-an-identity-port.md) states it, and a
  `[SuppressMessage]` with the reason records it at the method. So a call of the adapter to its provider reaches
  the host itself. A Development host finds the stand-in there. A host outside Development has no stand-in: it
  asks its own process, finds an unknown path, which is a provider that cannot be reached, and its health answer
  reads Degraded. No test opens a port, and no test calls Google.
- **A sign-in.** A test takes the identity port from the services of its host, starts a sign-in, and sends the
  form of the page of the stand-in with `StandInPage.SubmitAsync` from `Infrastructure/`, as a browser would:
  the address the product built, an e-mail address, the verified flag, a subject, and the button continue or
  cancel. The helper returns the address the stand-in redirects to, which holds the code. The client of such a
  test follows no redirect by itself.
- **A flow through the routes.** A test of the routes uses `GoogleFlow` from `Infrastructure/`, which is a
  browser in that flow. `CreateClient` makes a client that keeps cookies and follows no redirect. `StartAsync`
  posts the start and returns the address of the provider, and `CallbackAsync` sends the browser to the
  callback. `SignInAsync` and `ConnectAsync` make a whole trip, from the start through the page of the stand-in
  to the answer of the callback. `ReachConsentPageAsync` ends a trip at a pending sign-up, and `AcceptAsync`
  accepts the documents. `AddLinkedAccountAsync` stores an account with its link and no trip. The class also
  reads the cookies and the redirect address of an answer, so a test states what it expects and not how the
  header is read.
- **A provider that misbehaves.** The state of the stand-in, `StandInState`, holds its switches,
  `StandInSwitches`. A test takes the state from the services of its host and turns one switch on; the next ID
  token then breaks one rule (another nonce, another audience, another issuer, a lifetime that is over, a key
  the provider does not publish, no subject, no address, the verified flag as a string), or the discovery
  document and the keys answer 503. `StandInState.RollKey()` changes the signing key, as a provider does, and
  the state counts the discovery documents and the keys documents it served, so a test can prove that the client
  asked, or did not ask. No request sets a switch: no query value, no form field and no header.
  `ClientRefusalTests` prove every refusal of the client this way, and that a request cannot set a switch.
- **The clock.** The stand-in and the client read the `TimeProvider` of the host. A test puts a `TestClock` in
  its place and moves it, which moves the provider and the client together: the lifetime of a code and of a
  token, the thirty seconds between two loads for an unknown key id and the twelve hours a configuration is
  kept all pass without a wait. `KeyRolloverTests` prove the cache of the client this way. The five seconds
  the client gives its first load run in real time, and a busy machine can use them up: a second load and one more
  warning follow. A test that counts calls or warnings from the start of its host therefore takes a clock without
  timers, `TestClock.AddWithoutTimers` or `timersRun: false`.
- **A provider that is unavailable from the start.** A test that needs the stand-in to misbehave before the
  host starts makes a `StandInState` itself, sets the switch, and adds the instance to the test services of the
  factory, where it replaces the one of the host.
- **Logs.** A test that proves that a sign-in writes no secret adds `EveryLogEntry` to the test services, which
  keeps every entry of the host with its level, category, event id and text and with the scopes around it, and
  raises the default level of the host to `Trace`. `EveryLogEntry.ShouldHoldNone` then looks for the secrets and
  names a hit without printing it. A test writes no capture of its own: one that drops the scopes proves less.
  `LibrarySecretLogTests` do the same for what a user wrote into a library, as
  [Database tests](#database-tests) says.
  The category `Microsoft.AspNetCore.Hosting.Diagnostics` stays at `Warning` whatever the test asks for, because
  the host holds it there in code: the request line of the framework writes the whole query of every request,
  and a query of the sign-in holds the state value and the nonce. The stand-in writes its redirect on the
  response itself, because the redirect result of the framework writes its destination, with the code and the
  state value, to the log.
- **What a host writes at its start.** Right after its start a host loads the configuration of its identity
  provider, and the factory hands out a client or the services of the host only after that load has ended. On a
  Development host the load is two requests to the stand-in, each with its request line. On a host outside
  Development it is one request for an unknown path, with its request line, and one warning of the client. A
  test that counts the request lines or the warnings of its own calls starts its host first and reads only what
  was written afterwards: `CapturedLogs.ForgetTheStart` drops the entries of the start, and
  `CapturedLogs.RequestLines` reads the request lines.
