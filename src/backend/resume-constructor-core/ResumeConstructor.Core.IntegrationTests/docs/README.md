# ResumeConstructor.Core.IntegrationTests

## Responsibility

The integration tests of the backend, an xUnit v3 test executable. They run the real host in process and prove the
HTTP behaviour: the health endpoint, the service status endpoint, the seventeen account routes, the library routes,
the routes of the resumes, the session, the request protection, the JSON contract, the published contract, the error
responses and the request log. They also prove what the host does with its database: the start-up step, the migration
chain, the ban on raw SQL, the stored key ring, the ports of the account, of the library, of the resumes and of the
e-mail queue, and the user data that stays with its account. They prove the e-mail too: the worker that sends the
queue, its retries, and the local mail catcher with the file it writes and the start it refuses when a host does not
name it. They prove the Google stand-in as well, over HTTP only: the provider a Development host serves when its
settings name it. They prove the client of the identity provider against that stand-in, in process: what it answers,
every token it refuses and the cache of the provider's keys. They prove the flows with Google through the routes too:
the sign-in with its linking rule, the sign-up, the connect and the disconnect. Their run also measures the coverage
gate of the product assemblies.

| Folder | What its tests prove |
|--------|----------------------|
| `Account/` | The account routes, each in the class of its route (`SignUpTests`, `SignUpRulesTests`, `SignUpKnownAddressTests`, `VerifyEmailTests`, `ResendVerificationTests`, `SignInTests`, `SignInLongValueTests`, `SessionTests`, `LanguageTests`, `LanguageConcurrentWriteTests`, `ForgotPasswordTests`, `ResetPasswordTests`, `SignInMethodsTests` for the ways to sign in, and `PasswordWayInTests` for the two routes that add and remove a password); that two sign-ups for one unverified address leave no password (`SignUpTwiceTests`); the password routes for an account without a password (`PasswordlessSignInTests`); the names of the results the Google callback gives the web app (`GoogleResultCodeTests`); the five account ports of the data access layer (`AccountStoreTests`, `AccountSignInStoreTests`, `AccountLinkStoreTests`, `AccountLoginStoreTests` with `AccountPasswordStoreTests`, and `AccountRestartStoreTests`); that Identity takes its numbers from the settings (`IdentitySettingsTests`); that the whole account flow writes no secret to a log (`SecretLogTests`); and the stored account of the tests (`StoredAccountTests`) |
| `Domain/` | The rules of the domain: the canonical form and the limits of a formatted text (`FormattedTextTests`), the link addresses that are allowed and refused (`LinkAddressTests`), the date of a year with an optional month (`PartialDateTests`), the rules every formatted text and every web address shares (`TextRuleTests`), the checks of the values of the profile, the contacts, the jobs, the roles and the bullets (`ItemRuleTests`), of the kinds that stand directly in the library with nothing under them (`FlatItemRuleTests`), and of the skill groups and the custom sections with what stands under them (`GroupedItemRuleTests`), what may change in a library (`UserLibraryTests`), and what may change in a resume (`ResumeRuleTests`). These tests call the rules directly, because a rule has more cases than a test through a route can show one by one; the tests of the routes prove that each route uses it |
| `Google/` | The five Google routes on the real host with the stand-in: the start with its flow cookie (`GoogleStartTests`); the callback that signs in or starts a sign-up (`GoogleSignInFlowTests`) and the callback that refuses (`GoogleCallbackRefusalTests`); the two routes that finish a sign-up with Google (`GoogleSignUpTests`); the connect of a signed-in user (`GoogleConnectTests`); and the disconnect (`GoogleUnlinkTests`); and the linking rule, one test per case (`LinkingRuleTests`), and the unverified account that a sign-up with Google replaces (`UnverifiedReplacementTests`); and the settings a host refuses to start with (`GoogleStartRuleTests`), and the health check and the load of the provider's configuration at the start of a host (`GoogleHealthTests`); and the Google stand-in, the identity provider of local runs and tests: its discovery document, its keys, its page with the two actions, what the page refuses and the hosts that do not serve it (`StandInProviderTests`); and its token endpoint with the client check, the codes it refuses, the lifetime of a code and the times of a token on a test clock (`StandInTokenTests`); and the identity port on the client of the identity provider, taken from the services of a host: the address to go to with its state value, nonce and PKCE challenge, a provider that cannot be reached, the discovery document that is read once, a code of the stand-in redeemed for the subject, the address and the verified flag, the redemptions that fail (a code used twice, another verifier, another redirect address, another nonce, an unknown code), and a log that holds no code and no token after a failure (`IdentityProviderTests`); every refusal of that client, each with one switch of the stand-in on: a token with another nonce, another audience or another issuer, a token whose lifetime is over, a token signed by a key the provider does not publish, a token without a subject or without an address, the verified flag read from a JSON string, the one warning of a refusal in a log that holds no part of the sign-in, a switch that no query value and no form field sets, and a page whose redirect leaves neither the code nor the state value in the log (`ClientRefusalTests`); and the cache of that client on a test clock: a changed signing key that is accepted after thirty seconds, an unknown key id that is refused without a call inside thirty seconds, a stream of unknown key ids that makes one load, the load after twelve hours, a failed load that keeps the old configuration, a provider that is unavailable from the start of the host, and many starts of a sign-in on such a host that make one load (`KeyRolloverTests`); and the password routes of an account that has only a Google link, made through the real sign-up with Google: the forgot-password route sends the reset e-mail and answers as for an unknown address, the reset link sets a password that signs in and ends the other sessions, a password sign-in answers exactly as a wrong password and locks only the password way, and a password sign-up and a request for the verification e-mail answer as for any address and change nothing (`GoogleOnlyAccountTests`); and that the flows with Google write no secret to a log: every Google route and every route of the ways to sign in, run on a host that is asked for every level, leave no code, state value, nonce, Google subject, client secret, cookie value or password in any entry, no entry at `Error` or above and no address of an account in an entry of the product, a level setting for the request lines of the web host, also one under the name of a log provider, writes none of them below `Warning`, the request log holds the path of a callback without its query, and no settings file of the host holds a level rule under a log provider (`GoogleSecretLogTests`); and an unexpected error in the work of the callback, for a sign-in and a connect, that ends as a redirect with the result failed and one error line (`GoogleCallbackErrorTests`); and the addresses in the provider's own document: under an `https` authority a document that names one plain `http` address, for its keys, its authorize endpoint or its token endpoint, starts no sign-in and is asked nothing there (`ProviderAddressTests`) |
| `Health/` | The health endpoint with the checks of the database and of the mail catcher; the check of the identity provider is tested in `Google/` |
| `Hosting/` | The host itself: the defaults of the settings files, the values of every test host with the four Google values that no machine can change, and the user secrets id of the host project (`HostSettingsTests`), a start on a new database without an error line (`FreshHostLogTests`), the start that a host outside Development is refused when its session cookie is not always `Secure` (`SessionStartupTests`), and what keeps a test host cheap: it builds its routes once and leaves the memory when it is disposed (`HostCostTests`) |
| `Http/` | The pipeline as a whole: the problem bodies, the codes of an error answer and the request log |
| `Json/` | The JSON contract and the enum converter |
| `Library/` | The library routes, the read of the whole library (`LibraryReadTests`), the save of the profile (`ProfileTests`), the add, the edit and the deletion of a contact (`ContactTests`), of a job (`JobTests`), of a role (`RoleTests`) and of a bullet (`BulletTests`), the values that are kept and refused for a summary (`SummaryTests`), an education entry (`EducationTests`), a spoken language (`SpokenLanguageTests`), a project (`ProjectTests`), a certification (`CertificationTests`), a skill group and a skill (`SkillTests`), and a custom section and an item in it (`CustomSectionTests`), which share their steps in `SectionProofs`; that a skill group and a custom section keep equal items apart, may be empty, take their items along and take none from elsewhere (`SkillTests` and `CustomSectionTests`, with the steps of `GroupProofs`); and for each list of the table `LibraryLists` its order (`LibraryOrderTests`) and the moment an item was made (`CreationMomentTests`); the JSON form of the types of the contract (`LibraryContractTests`); that no text of a library reaches a log, with every changing route refused, stored and failing (`LibrarySecretLogTests`); the use cases of the library on a store in memory, `InMemoryLibraryStore`: what every use case has in common (`LibraryUseCaseTests`), the profile and the contacts (`ProfileAndContactUseCaseTests`), the jobs, the roles and the bullets (`WorkUseCaseTests`), the summaries, the education entries, the spoken languages, the projects and the certifications (`FlatKindUseCaseTests`), and the skill groups and the custom sections with what stands under them (`GroupedKindUseCaseTests`); that the store of the product answers the same calls alike (`LibraryUseCaseStoreTests`); what the change log holds after a change (`ChangeLogTests`); that every changing route writes exactly one change set with its action (`ChangeLogRouteTests`); and the saves that fail, that another save beats, or that bring no record or one made by hand (`LibrarySaveTests`) |
| `Mail/` | The e-mail: the mail worker that sends a queued e-mail (`OutboxWorkerTests`), the retries and the parking of a failed one (`OutboxRetryTests`), a failure of the account port while an e-mail is composed (`OutboxComposeFailureTests`), the signal between a use case and the worker (`OutboxSignalTests`), the settings an e-mail needs (`MailSettingsTests`) and the local mail catcher (`LocalMailCatcherTests`) |
| `OpenApi/` | The published contract and its copy in the web app (`ApiContractTests`), how it describes error answers (`ProblemDocumentTests`), the search for comment texts in it (`DocumentTextTests`), and the routes it leaves out: the callback of Google sign-in and the routes of the stand-in (`UnpublishedRouteTests`) |
| `Outbox/` | The queue port of the data access layer: which rows are due, one taker per row, and the end of a row (`OutboxStoreTests`) |
| `Persistence/` | The database: the start-up step, the exit code of the real process, a start on a database of a later build, the migration chain (with `EarlierBuild`, the model from before the sections), the ban on raw SQL (`RawSqlBanTests`), the ban on lifting a query filter and on bulk writes (`IsolationBanTests`), the key ring that is stored in the database (`KeyRingTests`), the time convention of every stored moment (`TimeConventionTests`), what a context of one account reads (`OwnedContextTests`) and saves (`OwnedSaveTests`), the check that every table has an owner or a reason (`OwnedModelTests` with `OwnedModelCheck` and its bad samples `SampleWithoutOwnerContext` and `SampleWithoutFilterContext`) and the table of the links to Google accounts with its two unique rules (`AccountLoginTableTests`) |
| `Protection/` | The request protection: the request header check (`RequestHeaderTests`), the limits per client address (`RateLimitTests`), the limit of content changes per account, on every changing route (`ContentChangeLimitTests`), that every mapped route needs a session or is on a list with its reason, that a user gets nothing from another user through any route and any id, and that the id of a deleted item is answered as an unknown one (`WrongUserTests`, a walk over the mapped routes, which `MappedRoutes` reads, with the sample calls of `RouteSamples`, whose ids `ContractIds` compares with the published document), the redirect of a Google callback over its limit (`GoogleLimitTests`), the settings of the three Google limits (`GoogleLimitSettingsTests`) and the greatest size of a request body (`RequestBodyLimitTests`) |
| `Resumes/` | The JSON form of the types of the contract (`ResumeContractTests`); the routes of the resumes: a new resume, its names, the list, the rename and the deletion (`ResumeTests`), the items that are put in and left out, stored as they were sent, up to 500 at once, with every refusal (`ResumeItemTests`), and the order of a list and of the sections, with two tabs of one session and a table of the order routes that a later one cannot miss (`ResumeOrderTests`); that no name of a resume and no id of a body reaches a log, with every changing route refused and stored (`ResumeSecretLogTests`); the use cases of a resume on a store in memory, `InMemoryResumeStore` (`ResumeUseCaseTests`); the same use cases on the store of the product: what another host reads, the record of each change, a resume of another account and a deleted one, and the library that stays as it is (`ResumeStoreTests`); and the saves that meet another one, that fail, or that touch the counter or a row of another resume (`ResumeSaveTests`) |
| `ServiceStatus/` | The service status endpoint |
| `Session/` | The life of a session on a test clock: the sliding lifetime of the cookie (`SessionLifetimeTests`) and the stamp check that ends a session after a password reset (`SessionStampTests`) and after a password is added or removed, while the browser that made the change stays signed in (`WayInStampTests`); and, with two browsers and a reset between them, that a session the reset ended changes no way in before its stamp check (`OutdatedSessionTests`) |
| `Infrastructure/` | Nothing: it holds what the tests share |

## Allowed dependencies

- `ResumeConstructor.Core.CompositionRoot`
- `ResumeConstructor.Core.API`
- `ResumeConstructor.Core.API.Abstractions`
- `ResumeConstructor.Core.DAL`: the shared factory closes the pooled connections of the database driver, whose
  connection type arrives with this project
- `ResumeConstructor.Core.DAL.Abstractions`: a test replaces a port of the data access layer, such as
  `IDatabaseStatusReader`, in its test host
- `ResumeConstructor.Core.Domain`: a test calls a rule of the domain directly when the rule is hard to reach through
  a route
- `ResumeConstructor.Core.Integration.Abstractions`: a test sends an e-mail through the mail port `IMailSender`
  of its test host, and a test of the identity client calls the identity port `IIdentityProvider`
- `ResumeConstructor.Core.Integration.Google`: the shared factory names the HTTP client of the identity adapter,
  `GoogleRegistration.HttpClientName`, to give it the handler of the in-process server
- `ResumeConstructor.Core.Integration.GoogleStandIn`: a test of the identity port names the base path of the
  routes of the stand-in, `GoogleStandInRegistration.BasePath`, and takes the state of the stand-in,
  `StandInState`, from the services of its host to reach its switches, its key change and its counters
- `ResumeConstructor.Core.Integration.MailCatcher`: a test names the type and the log category of the catcher

As a test project it may reference implementation projects. Another product project joins this list in the change
that first references it.

The project file also copies two banned-API lists beside the test assembly, the shared list
`build/BannedSymbols.txt` and the list of the isolation `build/BannedSymbols.Isolation.txt`, so `RawSqlBanTests` and
`IsolationBanTests` read the real files. They are content items, not references.

## Rules

- Every in-process host is a `ResumeApiFactory` from `Infrastructure/`. Constructing a plain
  `WebApplicationFactory` and using a `TestServer` directly are banned (`RS0030`), and an architecture test
  allows no other factory class.
- The ban on the test server has one exemption: the method `InProcessHandler` of `ResumeApiFactory`, which
  hands the handler of the in-process server to the HTTP client of the identity adapter. It is recorded as a
  `[SuppressMessage]` with its reason at that method, as
  [decision record 0007](../../../docs/decisions/0007-google-sign-in-through-an-identity-port.md) states. The
  factory does so for every host, in every environment, so a call of the adapter to its provider reaches the
  host itself: no test opens a port, and no test calls Google. In Development the call finds the stand-in;
  elsewhere it finds an unknown path, which reads as a provider that cannot be reached.
- A host of the factory starts only when the factory listens for the outcome (`HeldHost` and `StartHold` in
  `Infrastructure/`). A test of a refused start therefore gets the error of the host itself: without the hold, a fast
  refusal on a busy machine arrived as "disposed".
- A host builds its routes once, and a disposed host leaves the memory (`HostCostTests`). The factory registers
  `PoliciesWithoutCache` for the first and `PipelineLimiters` for the second, both from `Infrastructure/`, and no test
  host watches its settings files for a change. A test that starts a timer, a watch of files or a thread in a host ends
  it with the host. [What one host costs](../../../docs/testing.md#what-one-host-costs) says why.
- A test of the Google sign-in uses the page of the stand-in through `StandInPage.SubmitAsync` from
  `Infrastructure/`: it sends what the form of the page sends for the address the product built, and returns
  the address the stand-in redirects to. The client of such a test follows no redirect by itself. A test of the
  Google routes uses `GoogleFlow` from `Infrastructure/`, which takes a browser through the whole trip: the
  start, the page of the stand-in and the callback.
- A test makes the stand-in misbehave through `StandInState`, which it takes from the services of its host: it
  turns on a switch of `StandInSwitches`, changes the signing key with `RollKey()`, and reads how many discovery
  documents and keys documents were served. A test that needs a switch on before the host starts adds a state of
  its own to the test services. A test sets back what it turned on, or uses a host of its own. The
  [testing document](../../../docs/testing.md#answers-of-external-providers) describes the harness.
- Tests sit in feature folders. A test folder has the name of the production folder it tests, in whichever product
  project that folder is; the table above lists them. `Domain/` holds the direct tests of the domain project, `Http/`
  holds the tests of the pipeline as a whole, and `Infrastructure/` holds what the tests share: the factory
  `ResumeApiFactory`, the captured log (`CapturedLogs`, with its entry `CapturedLogEntry`), the capture of the secrecy
  tests, which keeps every entry whole at every level (`EveryLogEntry`, with its entry `LoggedEntry` and the value that
  no entry may hold, `LoggedSecret`), the steps of a flow over every changing route under one address, the host that
  writes every level for it and the check that no route was forgotten (`SecretLogFlow`, which the secrecy tests of the
  library and of the resumes use), the test-only route that throws (`ThrowingRoute`), the test-only middleware that
  gives a request a client address (`ClientAddress`), the repository root (`RepositoryRoot`), the settings files of the
  host without the environment variables of the machine (`HostSettingsFiles`), the login port that runs a step of a test
  inside a use case (`HookedLoginStore` with `LoginStoreHooks`), the gate at which two calls meet (`PairGate`), a
  migration of a later build (`LaterMigration`), the step of a test before a transaction of the host (`WriteSeam` with
  `HeldTransactionInterceptor`), the failing write of a record (`FailingLogInterceptor`), the inserts into one table
  that fail a given number of times (`FailingInsertInterceptor`), the full library of an account (`LibraryFiller`), a
  resume with every form of a row on such a library (`ResumeFiller`), the calls of the library routes with their
  bodies and answers (`LibraryCalls`, `LibraryBodies`, `LibraryAnswer`), the calls of the routes of the resumes with
  their bodies, the rows an answer has to hold and a library as great as a bound (`ResumeCalls`), every stored row of
  user data of an account (`StoredLibraryRows`), a session that names no account (`SessionWithoutAccount`), the two
  helpers of the Google sign-in, `GoogleFlow` and `StandInPage`, and the helpers of the account tests, `TestAccounts`,
  `CaughtMail`, `MailLink`, `TestClock` and `ScriptedMailSender`.
  [Account tests](../../../docs/testing.md#account-tests) says how each is used.
- Every host of a `ResumeApiFactory` gets the test values of the settings, in every environment: a public
  address, the local mail catcher with a sender and the mail folder of the factory, a low password hash iteration
  count, no wait between two e-mails to one account, a mail poll time of one hour, rate limits that no test
  reaches and the four settings of the identity provider: the stand-in in Development, Google with test client
  values elsewhere, never a value of the machine. So the mail worker of a test host runs a pass only when a use case
  announces an e-mail, and a test that needs it to send by time sets `Mail:PollInterval` on a host of its own. Every
  client of the factory sends the request header of `ApiHeaders`. `HostSettingsTests` prove these values.
- The project references neither `Application` nor `Application.Abstractions`. A test that runs a type of the
  application layer by hand loads it by its name from the assembly of that layer, which arrives with the host.
- The tests that need a database run on SQLite files through EF Core, with no container and no database server.
  Every host that a `ResumeApiFactory` builds gets a new database file in the temp folder of that factory, and
  the host makes and migrates it at its start. Disposing the factory closes the pooled connections and deletes
  the folder.
- An e-mail of a test host is a file in the mail folder of its factory, `ResumeApiFactory.MailFolder`, inside the
  temp folder of that factory. A test reads it with `CaughtMail` from `Infrastructure/`: `ReadAll` gives the
  e-mails of a folder in the order of their file names, and `WaitForAsync` waits for the newest e-mail of one
  recipient. The caller bounds the wait with a token that ends after a time-out, so a missing e-mail fails the
  test and never hangs it. `Mail/` holds the tests of the catcher itself.
- A test never uses the database file of another test and never uses an in-memory database. A test that proves
  what a second host reads from the database of the first, as after a restart or with other settings, builds
  both hosts itself. A test that removes or replaces the file of its host calls
  `ResumeApiFactory.ClearConnectionPools()` first.
  [Database tests](../../../docs/testing.md#database-tests) describes the harness, and
  [decision record 0003](../../../docs/decisions/0003-database-tests-run-on-sqlite.md) states what these tests
  cannot show until they move to PostgreSQL in Phase 33.
- Test methods are named `Method_State_Expected`, in exactly three parts.
- Assertions use Shouldly; `Xunit.Assert` is banned.
- Settings reach a host only through `UseSetting`. A test never changes the environment variables of the test
  process, and a test of the settings files reads them with `HostSettingsFiles`, so a real client value that a
  developer set on the machine neither fails it nor reaches its failure text.
- Never enable xUnit's `ParallelMode.All`.
- Its run must cover at least 90% of the lines and 80% of the branches of the product assemblies.
- Every rule in [code style](../../../docs/code-style.md) and [testing](../../../docs/testing.md) applies.
