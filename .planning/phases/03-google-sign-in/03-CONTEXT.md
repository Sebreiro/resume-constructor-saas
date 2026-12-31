# Phase 3: Google sign-in - Context

**Gathered:** 2026-12-31
**Status:** Ready for planning

<domain>
## Phase Boundary

This phase delivers sign-up and sign-in with Google, and an account that has a password, a Google link or both (requirement ACCT-06).

- A visitor signs up with Google, accepts the terms of service and the privacy policy, and has an account without a password.
- A user signs in with Google and reaches the same account every time.
- A user with a password connects Google on the account page. A user who came through Google adds a password there. After that both ways in open the same account.
- A user removes one way in while the other stays, and cannot remove the last one.
- A Google sign-in opens an account only through a stored link. It never opens an account because the e-mail addresses are equal, and it never opens an account whose address is not verified.
- The phase also settles the open risk of Phase 2 (open question 57, review finding M3, security item U-02-01): an unverified account that somebody else made in advance can no longer be kept by that person, through the password or through Google.

The owner has no Google OAuth client yet. The phase is built, tested and proved end to end on the local run and in CI with no Google account, no secret and no network call to Google: a local stand-in identity provider speaks OpenID Connect to the same client code that later talks to Google. The real Google client is a matter of settings only.

Not in this phase: changing an existing password while signed in, changing the e-mail address, a second identity provider, storing a name or a picture from Google, notice e-mails about a changed way in, a second factor, per-user data (Phase 4), account export and deletion (Phase 20), the proof against the real Google on the real address (Phase 34).

The owner answers no question during this run. The run settled every grey area below by itself. A point that is hard to reverse, or that only the owner can give or confirm, is also listed in `.planning/QUESTIONS.md`.

</domain>

<decisions>
## Implementation Decisions

### The linking rule and the ways in
- The written linking rule, in one sentence: a Google sign-in opens an account only when that account stores a link to this Google account, and a link is stored only at a Google sign-up or by a signed-in user on the account page. The Google account is known by its subject identifier (the `sub` claim), never by its e-mail address. The rule is written in the backend's code architecture doc and in the new decision record, and every case below has a test. — **Reversibility:** costly — the stored links, the tests of success criterion 5 and the texts of the screens all follow this rule; a looser rule later (linking by equal address) would open accounts that this rule keeps closed.
- Case 'link exists': the Google sign-in signs that account in, whatever e-mail address Google reports now. The account keeps its own address.
- Case 'no link, Google does not say the address is verified' (`email_verified` is not `true`): nothing is made and nothing is opened. The visitor returns to the sign-in page with a text that says so.
- Case 'no link, no account with that address': a Google sign-up starts. The account is made only after the visitor accepts both documents on the consent page.
- Case 'no link, an account with that address exists and its address is verified': the account is not opened and not linked. The visitor returns to the sign-in page with a text that says to sign in with the password (or to reset it) and to connect Google on the account page. Auto-linking by equal verified addresses is not built: Google's verified flag can be older than the present owner of a mailbox. (run default, see QUESTIONS.md)
- Case 'no link, an account with that address exists and its address is not verified': that account is never opened. It belongs to nobody yet, so the Google sign-up goes on as for a new address, and when the visitor accepts the documents the unverified account is deleted whole (password, consent rows, mail stamps, queued e-mails, by the cascade of Phase 2) and a new account with a new id is made in the same transaction. The password of the earlier signer and every earlier verification link stop working. — **Reversibility:** costly — it is the rule that closes the takeover; later phases may rely on 'an unverified account holds no data', which holds because sign-in waits for the verification.
- The password sign-up path changes too, and settles open question 57: a sign-up for an address whose account is not verified removes the stored password of that account, renews its security stamp (so earlier verification links stop working), replaces its consent rows and its language with those of this sign-up, and sends the verification e-mail again. The new password is not stored either, and the request does the same hashing work as before, so the answer and its time stay the same as for a new address. No password of an account that two sign-ups touched survives. (run default, see QUESTIONS.md)
- Verifying the address of an account that has no password and no Google link queues the existing reset-password e-mail, so the person who reads the mailbox sets the password. The verify route still answers `204`; the 'verified' text of the page says to use the link in the second e-mail when sign-in asks for a password. The honest price: a person who signs up twice before verifying sets the password by e-mail.
- A sign-up with a password for an address whose account is verified changes nothing, as in Phase 2, also when that account has only a Google link: the address gets the 'you already have an account' e-mail. No answer of any route tells who has an account, except to a person for whom Google states that the address is verified.
- The reset-password link keeps working for an account that has only a Google link: it sets a password, because the link proves the mailbox. This is the second way to add a password, beside the account page.
- A Google sign-up makes an account whose address is verified from the start (Google says so), with no password, with the two consent rows of the current document versions, with the interface language the app sends, and with the link to the Google account. No e-mail is sent.
- One account has at most one Google link, and one Google account is linked to at most one account. Connecting a Google account that is linked to another account is refused with a code of its own.
- Connecting Google on the account page needs the session and a Google sign-in in the same browser. The e-mail address of the Google account does not have to equal the address of the account, because the user proves both: the session and the Google sign-in.
- Adding a password on the account page is possible only while the account has none; the same length rule of 12 to 128 applies. Changing an existing password while signed in is not built: the reset link does it.
- Removing the password or disconnecting Google is refused by the server with a code of its own when it is the last way in. A way in is 'a password' or 'a Google link'; the reset link is not counted as one.
- Every change of the ways in (add a password, remove it, connect Google, disconnect Google) renews the security stamp of the account. The route that made the change issues the cookie of this browser again, so the user stays signed in here and every other session ends at its next stamp check. No password is asked again and no notice e-mail is sent. (run default, see QUESTIONS.md)
- The lockout after wrong passwords does not block a Google sign-in, and a Google sign-in does not reset the count.

### The flow with Google and the HTTP contract
- The flow is the OpenID Connect authorization code flow, run by the server as a confidential client, with a state value, a nonce and PKCE (S256). The browser never sees a token of Google, and no Google script is loaded by the app. The scopes are `openid` and `email` only. The request asks Google to show the account chooser (`prompt=select_account`). — **Reversibility:** costly — the redirect address, the registered client type at Google and the stand-in all follow this flow.
- The new routes are under `/api/account/`, in the shape of Phase 2: `POST google/start`, `GET google/callback`, `GET google/pending-sign-up`, `POST google/sign-up`, `POST google/unlink`, `GET sign-in-methods`, `POST set-password`, `POST remove-password`. — **Reversibility:** costly — the published contract and the generated client build on them, and the callback address is registered at Google.
- `POST google/start` is called by the app through its transport, so it carries the request header like every changing route. Its body names the purpose (sign in, or connect to the signed-in account) and, for a sign-in, the return path the app holds. It answers `200` with one value, the address of the provider to go to, and sets the flow cookie. The app then moves the browser to that address. Connecting needs a session (`401` otherwise).
- `GET google/callback` is the one `GET` of the product that changes something: the provider sends the browser there. It is protected by the state value, which must equal the one in the flow cookie of this browser; the flow cookie is used once and deleted. The request-protection section of the code architecture doc and the repository-wide record on request protection name this exception openly. The redirect address sent to the provider is built from `App:PublicAddress`, never from the `Host` header.
- The callback never answers with a problem body and never with a page of its own. It always redirects to a page of the app under `App:PublicAddress`: to `/sign-in` (with the `returnTo` the app gave, which only the app interprets, by its own safe list) after a sign-in, to `/sign-up/google` when a Google sign-up starts, and to `/account` after a connect. A refusal or a failure adds one query value `google=<code>` from a short fixed list (cancelled, failed, address not verified by Google, account exists and is not linked, Google account already in use, connected); the code names are constants of the HTTP contract project. The app shows the text of the code and removes the value from the address.
- The state between the steps lives in two short-lived cookies protected by Data Protection, not in a table: the flow cookie (state, nonce, PKCE verifier, purpose, the account id for a connect, the return path; about ten minutes) and the pending sign-up cookie (the Google subject and the address; about fifteen minutes). Both are `HttpOnly`, `SameSite=Lax`, limited to the path `/api/account/google`, and `Secure` by the same setting as the session cookie.
- `GET google/pending-sign-up` answers the e-mail address of the pending Google sign-up, or says there is none. `POST google/sign-up` carries the acceptance, the two document version names and the language, as the password sign-up does; it refuses without the acceptance or with other version names with the codes of Phase 2, answers a code of its own when the pending sign-up is missing or too old, and on success makes the account, issues the session cookie and answers `204`.
- `GET sign-in-methods` needs a session and answers two values: whether the account has a password and whether it has a Google link. The session answer of Phase 2 does not change.
- New problem codes are added to the contract enum for: the last way in cannot be removed, a password is already set, a Google account is already connected, and the pending Google sign-up is missing or too old. The plan names them.
- The stored link is Identity's external-login table, added by a new migration as `account_login` (the provider name, the subject, the account id; unique by provider and subject; deleted with the account). Nothing else from Google is stored: no e-mail address of the Google account, no name, no picture, no token. — **Reversibility:** costly — a stored table; Phase 20 adds it to the export and the deletion.
- The start route, the callback and the Google sign-up are limited per client address with the rate limiter of Phase 2, with their numbers in configuration; the callback makes a call to the provider, so it must not be free.
- No code, token, state value, nonce or Google subject is written to a log; a log line names an account by its id.

### The identity port, the real client and the local stand-in
- Application reaches the identity provider through a new port in `Integration.Abstractions` (build the address to go to; redeem a code for an identity with subject, address and the verified flag). The port names no vendor type. — **Reversibility:** costly — the use cases, both adapters' tests and the layer graph build on it.
- The one adapter is a new project `ResumeConstructor.Core.Integration.Google`: an OpenID Connect client that reads the provider's discovery document, exchanges the code at the token endpoint over an `HttpClient`, and validates the ID token (signature by the provider's published keys, issuer, audience, lifetime, nonce) with Microsoft's `Microsoft.IdentityModel.Protocols.OpenIdConnect` package, pinned exactly. No signature check and no token parsing is written by hand. The ready-made authentication handlers of ASP.NET Core (`AddGoogle`, `AddOpenIdConnect`) are not used: they sit in the HTTP layer with sign-in schemes and pages of their own, outside the port and the code-only contract. — **Reversibility:** costly — a new external dependency and a new project in the layer graph.
- The same adapter talks to Google and to the stand-in: only the settings differ (the authority, the client id, the client secret). So every line of the real client runs on every local run and in every test.
- The stand-in is a new project `ResumeConstructor.Core.Integration.GoogleStandIn`: a small OpenID Connect provider inside the backend host, in the manner of the local mail catcher. It serves a discovery document, its public keys, an authorize page, and a token endpoint, signs ID tokens with a key it makes in memory at each start, and keeps its codes in memory, each for one use and a short time. It calls nothing over a network and needs nothing installed. Only CompositionRoot references it.
- The authorize page of the stand-in is a plain HTML form, sent with `GET`, with no script: the e-mail address to sign in as, a box 'the provider says this address is verified' (ticked at first), an optional subject (by default derived from the address, so one address is always the same Google account), and the actions continue and cancel. It is a developer page in English, not a screen of the product: the record states this one exception to the translation rule and to 'the server sends no sentence'.
- The routes of the stand-in are under `/dev/google-stand-in/`, outside `/api` and outside the published contract, so the rules of `/api` (the request header, JSON bodies) are not weakened for the token endpoint's form body. The browser tests may only reach the app's own origin (frontend rule F-13), so the dev server of the web app forwards this one path to the backend too. The repository-wide record 0003 says the dev server forwards every request under `/api/`; this phase amends that sentence openly: it also forwards `/dev/google-stand-in/`, in development only.
- The backend reaches the stand-in's discovery document, keys and token endpoint at its own listening address (the authority setting); the discovery document gives the authorize address under `App:PublicAddress`, where the browser is. In integration tests the adapter's `HttpClient` is given the handler of the in-process test host, so no port is opened.
- A new backend decision record, 0007, states the port, the client, the stand-in, the linking rule and the start rules. The layer graph table, the backend index and the solution get the two new projects, each with its `docs/README.md`.
- The identity adapter registers a health check named for it, tagged `non-critical`, that reports whether the provider's discovery document is loaded. It makes no call per request to `/health`. The test that pins the exact list of health checks changes with it.

### Settings, secrets and start rules
- The settings live in one section, `Google`: `Provider` (`Google` or `StandIn`), `Authority`, `ClientId`, `ClientSecret`. `appsettings.json` holds `Provider` = `Google` and the authority `https://accounts.google.com`, and no client id or secret. `appsettings.Development.json` holds `Provider` = `StandIn`, the stand-in's authority on the backend's local address, and the stand-in's fixed client values, which are named as not secret.
- No real client secret is ever committed. The owner gives the real values through environment variables (`Google__ClientId`, `Google__ClientSecret`) or the .NET user secrets of the host; the root README says how, and names the redirect addresses to register.
- A host outside Development refuses to start, and names the setting, when `Google:Provider` is `StandIn`, when the client id or the client secret is missing, or when the authority is not an `https` address. There is no setting that allows the stand-in outside Development. The stand-in's routes are mapped only when the environment is Development and the provider is `StandIn`.
- There is no switch that turns Google sign-in off: outside Development the host needs the real settings. The research called Google sign-in optional; an off switch would also need the app to hide its buttons, and it is left for the owner to ask for. (run default, see QUESTIONS.md)
- A developer who has real values can run the local product against Google by setting `Provider` = `Google` and the two values through user secrets; nothing else changes.
- The test host and the browser tests' backend use the stand-in with the same settings mechanism as Phase 2 (`UseSetting`, environment variables of `playwright.config.ts`).

### Screens
- The sign-in page and the sign-up page get one button, 'Continue with Google', apart from the password form, with a short 'or' between them. It is a plain button of `shared/ui` with text; Google's own button look (the logo and its wording rules) waits for the owner's Google client and design. (run default, see QUESTIONS.md)
- A new page `/sign-up/google` finishes a Google sign-up: it shows the address that came from Google, the same consent checkbox with the links to both documents as the sign-up form, and the action that creates the account. Without a pending Google sign-up it shows a text and a link back to the sign-up page. After success the user is on `/account`. A signed-in user who opens it is sent to `/account`.
- The sign-in page shows the text for a `google=<code>` value as a form message and removes the value from the address; the account page does the same for a connect.
- The account page gets a section 'Ways to sign in' with two rows. Password: 'set' with the action 'Remove password', or 'not set' with a small form (one password field with 'Show password', as in Phase 2) and the action 'Add a password'. Google: 'connected' with 'Disconnect Google', or 'not connected' with 'Connect Google'. The remove action of the last way in is shown as unavailable with a sentence that says why; the server refuses it anyway.
- Removing a way in asks no confirmation: it can be added again, as sign-out asks none. (run default, see QUESTIONS.md)
- The draft privacy policy states the new facts in both languages: the product stores the identifier of the connected Google account, sets two short-lived cookies during a Google sign-in, and exchanges sign-in data with Google. Its version name changes, in the backend setting and in the app's constant together. The 'you already have an account' e-mail says in general words that the account may be opened with the password or with Google.
- Every screen text of this phase is in the translation files in English and Spanish, as drafts, under the rules of Phase 1. No dependency is added to the web app.

### Decided autonomously
- [The linking rule and the ways in] Q: "Is the unverified account changed in place or deleted and made again at a Google sign-up?" → Selected: "Deleted and made again with a new id, in one transaction" — an unverified account holds no data, and the choice is inside one store method
- [The linking rule and the ways in] Q: "Does a wrong password for an account without a password cost the same time as for any other?" → Selected: "Yes; the sign-in store does the work of one password check for an account without a hash, as it does for an unknown address, and answers the one code for a wrong address or password" — it is local to the sign-in store
- [The linking rule and the ways in] Q: "Where are the rules of the ways in checked?" → Selected: "In Application use cases behind new ports of Application.Abstractions; DAL gets port methods over Identity's user manager for the login rows and the password; no Identity type leaves DAL" — it follows record 0005 and is local code
- [The flow with Google and the HTTP contract] Q: "Who makes the state value, the nonce and the PKCE verifier?" → Selected: "The identity adapter makes them with the system's random generator and returns them with the address; API keeps them in the flow cookie" — it is the shape of one port method
- [The flow with Google and the HTTP contract] Q: "How does the result of the callback reach the app?" → Selected: "As one query value on the page the callback redirects to; the app reads it in the route's search check and removes it with a replacing move" — the codes are not secret and the reader is one place in the router
- [The flow with Google and the HTTP contract] Q: "How does the account page learn the ways in?" → Selected: "A query of its own for GET sign-in-methods, asked on the account page only and asked again after each change" — it is local to the api module
- [The flow with Google and the HTTP contract] Q: "How does the app leave for the provider?" → Selected: "After the start call answers, the app assigns the address to the window's location; the mock of component tests answers a fixed address and the test spies on the move" — it is one helper of the api module
- [The identity port, the real client and the local stand-in] Q: "How is the stand-in registered and mapped?" → Selected: "Its registration class adds its services and maps its routes, and CompositionRoot calls both; each does nothing unless the provider setting names the stand-in and the environment is Development" — it is registration code
- [The identity port, the real client and the local stand-in] Q: "How do the tests drive the stand-in?" → Selected: "Integration tests call its authorize address with the query a form would send and follow the redirects by hand; browser tests fill the form through one shared step in e2e/account.ts" — it is test setup
- [The identity port, the real client and the local stand-in] Q: "How is a failure of the provider shown?" → Selected: "The adapter answers a failed outcome, logs one warning with no secret, and the callback redirects with the code for 'failed'" — it is local to the adapter and one endpoint
- [Settings, secrets and start rules] Q: "Where are the settings read and checked?" → Selected: "One options class with a validator in the identity adapter's project, checked at start, in the options pattern of Phase 2" — one class
- [Screens] Q: "Where does the new app code live?" → Selected: "In the existing feature folder src/features/account, with the calls and the new query in the api module and the new route in the router" — folders can be moved
- [Screens] Q: "Which proof belongs to which success criterion?" → Selected: "1: a browser test that signs up through the stand-in, cannot go on without the tick and ends on the account page with no password, plus integration tests of the stored rows; 2: a browser test that signs out and signs in with Google twice and sees the same address, plus an integration test with a changed Google address and the same subject; 3: browser tests that connect Google to a password account and add a password to a Google account, each followed by a sign-in the other way; 4: a browser test that removes one way and sees the last one unavailable, plus an integration test of the refusal; 5: integration tests of every case of the linking rule and a browser test that a Google sign-in with the address of a verified password account opens nothing; and the test of Phase 2 that pinned 'the first password stays' is replaced by tests that sign up twice, verify, and assert that neither password signs in" — tests can be added or moved without touching the product

### Claude's Discretion
The plan may choose these freely, inside the decisions above:
- The names: the port and its DTOs, the use-case ports, the route constants and operation names, the new problem codes, the result codes of the callback, the two cookies, the settings keys inside the `Google` section, the health check, the translation keys.
- The exact lifetimes of the two cookies and the numbers of the new rate limits, as configuration with sensible defaults.
- How the Identity login table is mapped in the one context, and which of its columns are left out.
- The exact version of the token validation package, and whether a second package of the same family has to be pinned with it.
- The layout and the CSS of the Google button, the consent page and the 'Ways to sign in' section, with the existing tokens and `shared/ui`.
- How the in-process test host hands its handler to the adapter's `HttpClient`.
- The wording of the stand-in's page and of the draft texts.
- Which docs are split or joined, and the file names of the records, inside the documentation rules.

</decisions>

<code_context>
## Existing Code Insights

### Reusable Assets
- `IAccountStore`, `IAccountSignInStore`, `IAccountLinkStore` (DAL.Abstractions, implemented in `DAL/Accounts/`): accounts on Identity's user manager. `AccountStore.CreateAsync` already writes the account, its consent rows and the queue row in one transaction; a Google sign-up and the replacement of an unverified account join it or stand beside it.
- `SignUpService` (Application): the checks of a sign-up (fields, document versions, known address). Its branch for a known, unverified address (`TellTheOwnerAsync`) is where the password path changes. `AccountMailRequest.QueueAsync` queues an account e-mail; `OutboxSignal.Notify()` wakes the worker.
- `EmailVerificationService` and `AccountLinkStore.ConfirmEmailAsync`: where 'verified with no way in' queues the reset e-mail.
- `SessionAuthentication`, `SessionCookieEvents`, `SessionCookieSetup`, `SignInEndpoint` (API): how the session cookie is issued with the account id and the stamp; `ResetPasswordEndpoint` signs the scheme out after a stamp change, and the new routes issue the cookie again instead.
- `LanguageEndpoint`: the pattern for a route that needs a session. `ProblemResults.Problem` and `ProblemResults.Validation`, `FieldErrorMapping.ToResponse`, `ProblemCode`: the error shape.
- `ClientAddressLimitPolicy` and the six policies in `API/Protection/`, with `RateLimitOptions`: the pattern for a new limit.
- `MailCatcherRegistration`, `MailCatcherOptions`, `MailCatcherOptionsValidator`, `MailCatcherHealthCheck`: the pattern for an integration project with settings checked at start and a health check.
- `PublicAddressOptions` (Application/Mail): `App:PublicAddress`, already refused outside Development when it is missing or not `https`.
- Data Protection with its keys in the database (`DalRegistration`): protects the two new cookies with purposes of their own.
- `ResumeApiFactory`, `TestAccounts` (`CreateVerifiedAsync`, `SignInAsync`, `AddStoredAsync`), `TestClock`, `CaughtMail`, `MailLink`, `CapturedLogs`, `SecretLogTests`: the test host and its helpers.
- App: `useFormRequest`, `use-error-lines.ts`, `FormMessage`, `PasswordField`, `CheckboxField`, `sign-up-form.tsx` (the consent checkbox with `RichText`), `account-screen.tsx`, `sessionQueryOptions`, `markSessionStale`, `account-calls.ts`, `applyAccountMock`, `screen-harness.tsx`, `screen-cases.tsx`, `VisitorOnly`, `RequireSession`, `safeReturnPath`.
- Browser tests: `e2e/account.ts` (`makeVerifiedAccount`, `signIn`, `openMailLink`), `e2e/fixtures.ts` (the guard against foreign origins), `playwright.config.ts` (the backend's settings).

### Established Patterns
- An implementation project has one public type, its registration class. Only CompositionRoot and the tests reference an implementation project. Each project has `docs/README.md`, compared with its project file by `ProjectDocumentationTests`, and is in the solution file and in the layer graph table.
- Only DAL names Identity and EF Core. The schema changes only by a committed migration. Times are UTC ticks through the model-wide converter.
- A new route, problem code or declared answer changes the served OpenAPI document: the same plan runs `contract:write`, `generate:api` and `generate:worker`, and a route with a JSON answer adds its entry to `schemaOfMock` in `generated-mocks.test.ts`.
- Every request under `/api` that is not `GET`, `HEAD` or `OPTIONS` needs the request header; a test covers every mapped route. A body over 16384 bytes answers `413`.
- An options class has private setters, is bound with `BindNonPublicProperties` and has a validator that runs at start. Two failing options classes at one start give an `AggregateException`.
- No answer tells who has an account; a known and an unknown address cost about the same time.
- Tests go through the real host, are named `Method_State_Expected`, and reach Application types by reflection. Lifetimes that Identity counts on the system clock are tested with short settings and real waits.
- App: a module is imported through its `index.ts`; screen text comes from the translation files in both languages; a new route is added to `returnPaths` or the agreement test fails; a test-only file under `src` needs the two tsconfig entries.
- Component tests use the generated mocks; browser tests use the real backend on Chromium, Firefox and WebKit (Firefox is proved by CI only).

### Integration Points
- `Program.cs` of CompositionRoot: the two new registrations and the mapping of the stand-in. `appsettings.json` and `appsettings.Development.json`: the `Google` section and the new limits.
- `ResumeDbContext` and a new migration: the table `account_login`. `DalRegistration` and `AccountIdentitySetup`: Identity's login store.
- `ApiRoutes`, `AccountEndpoints.MapAccount`, `ApiRegistration.ConfigureRateLimiter`: the eight routes and their limits. `ProblemCode`: the new codes.
- `ResumeApiFactory`: the stand-in settings of every test host, and the handler for the adapter's `HttpClient`. Hosts that tests start outside Development (`SessionStartupTests`, `HostProcessTests`, `MailSettingsTests`) need the `Google` settings to start.
- `HealthEndpointTests` (the exact list of checks), `RequestHeaderTests` (every mapped route that is not a `GET`), `SignUpKnownAddressTests` (the test that pins the old rule), `SecretLogTests`.
- `contract/api.json`, the generated client and mocks. `src/api/account-calls.ts`, `account-mock-scenarios.ts` and `index.ts`.
- `router.tsx` (the route `/sign-up/google`, the `google` search value on `/sign-in` and `/account`), `sign-in-screen.tsx`, `sign-up-screen.tsx`, `account-screen.tsx`, the `account` and `legal` translation files, `src/shared/legal/document-versions.ts` with `tooling/document-versions.test.ts`.
- `vite.config.ts`: the second forwarded path. `playwright.config.ts`: the `Google__*` settings of the test backend. `e2e/account.ts`: the stand-in step.
- Docs that must follow: the root `README.md` (the stand-in, the real settings, the redirect addresses), the backend's `AGENTS.md`, `code-architecture.md` (layer graph, request protection, sessions, the linking rule, health checks) and `testing.md`, backend record 0007, the repository-wide records 0003 and 0004 (amended by a new record or a note, as the documentation rules allow), the frontend's `docs/README.md`, and `.planning/QUESTIONS.md`.

</code_context>

<specifics>
## Specific Ideas

- Tests while the phase is built: run only the tests of what changed, never the full suite. The full test suite runs once, at the end of the phase. After a fix, run again only the tests that failed.
- The phase is built and proved on a local run with no Docker, no container and no database server.
- Use "versions" (v1, v2), never "MVP", in every text. Repository docs name no AI tool or agent.
- No test, no local run and no CI job makes a network call to Google or needs a Google account or a secret.
- The research named the package `Microsoft.AspNetCore.Authentication.Google`. It is not taken: it is a plain OAuth handler in the HTTP layer that reads the user-info endpoint and checks no ID token. ROADMAP.md, PROJECT.md, STATE.md and the decisions above win over the research.
- Check when the phase is planned that `Microsoft.IdentityModel.Protocols.OpenIdConnect` has a version that works on .NET 10, is older than the age the package check accepts, and has no open advisory. If it does not fit, the plan records what it takes instead, and it is listed in QUESTIONS.md.
- The redirect address is exactly `<App:PublicAddress>/api/account/google/callback`. On the local run that is `http://localhost:5173/api/account/google/callback`; the owner registers it and the production one at Google.
- The stand-in must behave like Google where the client can tell: the code is single use, the ID token carries `iss`, `aud`, `exp`, `iat`, `sub`, `email`, `email_verified` and the nonce, the token endpoint checks the PKCE verifier and the redirect address, and 'cancel' returns `error=access_denied`.
- Tests of the client's refusals need a provider that misbehaves: a wrong nonce, a wrong audience, an expired token, a token signed with another key, a wrong state, a second use of a code. The stand-in gets test-only switches through the test host, or the tests give the adapter a scripted handler; no such switch is reachable from the authorize page.
- An unverified account never holds user data, because sign-in waits for the verification. Phase 4 and later phases must keep this true, or the replacement rule of this phase has to be looked at again.
- The answers of the password sign-up stay equal in status and about equal in time for a new address, a verified address and an unverified address, after the change of this phase too.
- Sign-in with a password for an account that has only a Google link answers the one code for a wrong address or password.
- The flow cookie must be sent on the redirect that comes back from the provider, which is a top-level `GET` from another site: `SameSite=Lax` allows it, `Strict` would not.
- After a way in changes, this browser must not be signed out by its own stamp change: the route issues the cookie again with the new stamp, and a test proves that a second browser is signed out after the check interval.
- WebKit keeps no `Secure` cookie on `http://localhost`: the two new cookies follow the session cookie's setting.
- The stand-in's page is never reachable outside Development; a test starts a host in another environment with the stand-in named and sees the refusal with the setting's name.

</specifics>

<deferred>
## Deferred Ideas

- The proof against the real Google on the real address, over HTTPS: Phase 34, as the roadmap says. Before that the owner can try it on the local run with the real settings.
- Google's own button look and the final wording: when the owner has the Google client and a design.
- Linking by equal verified addresses without the password, if the owner wants it: a change of the linking rule and its tests.
- A switch that turns Google sign-in off for a host, with the app hiding its buttons: when the owner asks for it.
- Changing an existing password while signed in, asking for the password again before a change of the ways in, and a notice e-mail when a way in changes: a later version or the backlog.
- Showing which Google account is connected (its address), and storing a name or a picture from Google: not needed by the requirements of v1.
- A second identity provider: the port allows it; not in the requirements of v1.
- The link rows in the account export and the deletion: Phase 20.
- The clean-up of accounts that were never verified: Phase 20, as Phase 2 recorded.
- Asking users to accept a new version of a document: when the owner gives the final texts.
- The page security policy, which will have to allow nothing new for this flow (no Google script is loaded): the phase that adds the policy.

</deferred>
