# Phase 3: Google sign-in - Research

**Researched:** 2026-12-31
**Domain:** OpenID Connect authorization code flow run by the server (ASP.NET Core 10 minimal API, a hand-held confidential client behind a port), a local stand-in identity provider, Identity's external-login store on EF Core and SQLite, a React single-page app behind a forwarding dev server
**Confidence:** HIGH for everything listed under "Measured results" (run on this machine, .NET SDK 10.0.404, in a scratch solution outside the repository that used the repository's central package versions); MEDIUM for what Google's documentation states; LOW only for the items of the Assumptions Log

**How to read the tags.** `[VERIFIED: …]` is a result measured in this session or a value read from the named file in this session (path and lines given, text quoted). `[CITED: …]` is a statement of official documentation. `[ASSUMED]` is knowledge that was not checked in this session; every such claim is in the Assumptions Log.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions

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

### Discretion Areas (the section of CONTEXT.md that lists what the plan may choose freely)
The plan may choose these freely, inside the decisions above:
- The names: the port and its DTOs, the use-case ports, the route constants and operation names, the new problem codes, the result codes of the callback, the two cookies, the settings keys inside the `Google` section, the health check, the translation keys.
- The exact lifetimes of the two cookies and the numbers of the new rate limits, as configuration with sensible defaults.
- How the Identity login table is mapped in the one context, and which of its columns are left out.
- The exact version of the token validation package, and whether a second package of the same family has to be pinned with it.
- The layout and the CSS of the Google button, the consent page and the 'Ways to sign in' section, with the existing tokens and `shared/ui`.
- How the in-process test host hands its handler to the adapter's `HttpClient`.
- The wording of the stand-in's page and of the draft texts.
- Which docs are split or joined, and the file names of the records, inside the documentation rules.

### Specific Ideas (from CONTEXT.md)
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

### Deferred Ideas (OUT OF SCOPE)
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
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| ACCT-06 | User can sign up and sign in with Google, and one account can have a password, a Google link or both | Standard Stack (one package, one transitive pin, measured against .NET 10 and locked restore); Patterns 1 to 9 (the port, the client with its own key cache on the clock port, the stand-in, the two cookies, the callback, the `account_login` table on Identity's user-only store, the ways-in rules, the dev-server forward, the app side); Measured results M1 to M12; Change Inventory (every test, doc and matrix row that follows); Validation Architecture (the proof of each success criterion through the stand-in) |
</phase_requirements>

## Summary

Every locked decision can be built, and the risky parts were run in a scratch solution outside the repository with the repository's central package versions on .NET SDK 10.0.404: the real client code (discovery, PKCE, the token endpoint, signature, issuer, audience, lifetime, nonce) against an in-process stand-in made of base-library code only, through the test host's handler with no port, through a real listening host that calls itself, through the web app's dev server with a second forwarded path, and in Chromium and WebKit under the same guard as the browser tests. Identity's external-login store was run on a plain context with the table `account_login`, and the migration was scaffolded with the repository's tool version. All results are in "Measured results".

Six findings change how the plan must be written, and none of them changes a decision. (1) The package pulls `Microsoft.Bcl.Cryptography` 10.0.2, which has an open high advisory; a central transitive pin to `[10.0.16]` clears it, and the two newest versions of the package are younger than thirty days, so the pin is `[8.23.0]`. (2) The library's own configuration manager cannot be used for key rollover as it stands: its refresh runs in the background, is throttled for five minutes on the system clock, and its clock member is not public; a small cache of the adapter's own on the clock port, filled by the library's public retriever, passed every probe. (3) A health check that only reports "loaded" makes a fresh host read `Degraded` and breaks an existing test, unless the adapter loads the discovery document once when the host has started; that warm-up was measured in a test host and in a listening host. (4) Handing the in-process handler to the adapter's `HttpClient` needs the banned type `TestServer`, so `ResumeApiFactory` gets one recorded exemption. (5) The callback answers only redirects, and an existing test requires every published operation to declare a success answer, so the callback stays out of the published document. (6) Identity renews the security stamp when a login is removed and when a password is added or removed, but not when a login is added, and a second Google link for one account surfaces as a database error from the unique index, not as a result.

**Primary recommendation:** Build the adapter around `OpenIdConnectConfigurationRetriever.GetAsync` with its own document retriever over `IHttpClientFactory` and its own cache on `TimeProvider`; validate with `JsonWebTokenHandler` and `OpenIdConnectProtocolValidator`; build the stand-in with base-library code only; pin `Microsoft.IdentityModel.Protocols.OpenIdConnect [8.23.0]` and `Microsoft.Bcl.Cryptography [10.0.16]`; load the discovery document once in `StartedAsync`; keep the callback and the stand-in out of the published document.

## Project Constraints (from AGENTS.md and the indexed docs)

These are the directives of the root `AGENTS.md`, `src/backend/AGENTS.md` and `src/frontend/AGENTS.md` that bind this phase.

- Rules are enforced by tools: backend rules fail the build or the architecture tests, frontend rules fail `pnpm check`. Never weaken a check to make it pass; fix the code, or record an exemption with its reason at the place the rule names for it.
- Repository docs are tool-neutral and name no tool that writes code. Use "versions" (v1, v2), never "MVP".
- Every change follows the git workflow: a feature branch, a pull request, the owner merges.
- Docs rules (checked by the architecture tests): every relative link points at an existing file with the same casing; every doc is reached from the root `AGENTS.md` by links; a decision record is `NNNN-short-name.md` in a `decisions/` folder with a `Status:` line and the sections Context, Decision and Consequences; an `AGENTS.md` uses plain Markdown links and never an `@` import.
- Backend: CompositionRoot is the only host and the only production project that references implementation projects; transitive project references are disabled; consumers reference only `.Abstractions` projects; only DAL references an EF Core package; raw SQL and `EnsureCreated` are build errors; no production code outside CompositionRoot resolves services from `IServiceProvider`; each project has `docs/README.md` checked against its project file, is in the solution file and in the layer graph table.
- Backend exemptions are recorded with `[SuppressMessage]` and a `Justification` on the smallest member, or in a scoped `.editorconfig` section; `#pragma warning disable` is not used in hand-written code (`src/backend/docs/code-style.md`, section Exemptions).
- Frontend: a module is imported through its `index.ts`; screen text comes from the translation files in both languages; no dependency is added in this phase.
- Run rules of this phase: no Docker; never run `dotnet build-server shutdown`; ports 5080, 5081, 5173, 5174 and 63315 belong to the product's runs; tests while the phase is built run only what changed, the full suite runs once at the end.

## Architectural Responsibility Map

| Capability | Primary Tier | Secondary Tier | Rationale |
|------------|-------------|----------------|-----------|
| Build the provider address; make state, nonce and PKCE verifier | Integration adapter (`Integration.Google`) behind the port | — | Locked: the adapter makes the values and returns them with the address |
| Keep state, nonce and verifier across the redirect | API (two Data Protection cookies) | Database (the key ring, already stored) | Cookies are an HTTP matter; no table is added |
| Redeem the code, validate the ID token | Integration adapter | — | The only place that names the vendor package |
| The linking rule and the rules of the ways in | Application (use cases behind ports of `Application.Abstractions`) | — | Locked: Application checks the rules, DAL only stores |
| The link rows, the password hash, the security stamp, delete-and-recreate | DAL (port methods over Identity's user manager) | Database (`account_login`, cascade) | No Identity type leaves DAL (record 0005) |
| The callback: read the cookie, compare the state, redirect with a code | API | — | The one changing `GET`; the redirect targets are built from `App:PublicAddress` |
| Session cookie after a sign-in or a changed way in | API (`SessionAuthentication`) | — | Same scheme as Phase 2 |
| The stand-in provider (discovery, keys, authorize page, token endpoint) | Integration project `Integration.GoogleStandIn`, mapped by CompositionRoot | — | Development only, outside `/api` |
| Forward `/dev/google-stand-in/` to the backend | Dev server of the web app (`vite.config.ts`) | — | The browser stays on the app's origin (rule F-13) |
| The buttons, the consent page, the ways-in section, the text of a `google=<code>` value | Browser (React app) | — | The server sends codes, never sentences |
| Leaving for the provider | Browser (one helper of the api module that assigns the window's location) | — | Locked |
| Provider reachable or not | API health endpoint through a `non-critical` check of the adapter | — | No call per `/health` request |

## Standard Stack

### Core

| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| `Microsoft.IdentityModel.Protocols.OpenIdConnect` | `[8.23.0]` (published 2026-09-18, 104 days old on 2026-12-31) | Discovery document and key set parsing (`OpenIdConnectConfigurationRetriever`), ID token validation (`JsonWebTokenHandler` comes with it), nonce and `at_hash` checks (`OpenIdConnectProtocolValidator`) | Locked by CONTEXT.md; Microsoft's own library, the one ASP.NET Core's OpenID Connect handler is built on. [VERIFIED: nuget.org registration metadata read this session: authors Microsoft, licence MIT, project `github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet`, a `net10.0` dependency group in every version 8.22.0 to 8.26.0, no vulnerability entry on any of its 145 versions] |

### Supporting

| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| `Microsoft.Bcl.Cryptography` | `[10.0.16]` (published 2026-12-08), as a central transitive pin, never a direct reference | Clears advisory GHSA-jhxf-6qff-p2jg, which every version 10.0.0 to 10.0.15 carries | Always, together with the package above: `Microsoft.IdentityModel.Tokens` 8.23.0 asks for `Microsoft.Bcl.Cryptography [10.0.2, )` on `net10.0` and restore takes the lowest. [VERIFIED: scratch restore printed `warning NU1903: Package 'Microsoft.Bcl.Cryptography' 10.0.2 has a known high severity vulnerability, https://github.com/advisories/GHSA-jhxf-6qff-p2jg`; with the pin `dotnet list package --vulnerable --include-transitive` printed "has no vulnerable packages"] |
| Shared framework `Microsoft.AspNetCore.App` | the SDK's | `IHttpClientFactory`, Data Protection, minimal API routing, health checks, `QueryHelpers`, `System.Buffers.Text.Base64Url`, `RSA`, `SHA256` | Both new projects take it as a `FrameworkReference`, as `Integration.MailCatcher` does; the stand-in needs no package at all. [VERIFIED: the scratch stand-in built with a `FrameworkReference` only, and Microsoft's validator accepted its hand-built RS256 tokens] |

The web app gets no new dependency (locked). The dev-server forward is a second key in the existing `server.proxy` object of Vite 8.3.5, the version installed in the repository. [VERIFIED: `node_modules/vite/package.json` read by a command this session printed `vite 8.3.5`]

### What the two pins change

- `Directory.Packages.props`: two new `PackageVersion` lines, `Microsoft.IdentityModel.Protocols.OpenIdConnect` `[8.23.0]` and `Microsoft.Bcl.Cryptography` `[10.0.16]`, the second with a comment in the manner of the existing one for `System.Security.Cryptography.Pkcs` ("Pinned transitively: …").
- Resolved graph of the adapter [VERIFIED: scratch `packages.lock.json`]: direct `Microsoft.IdentityModel.Protocols.OpenIdConnect 8.23.0`; transitive `Microsoft.IdentityModel.Protocols`, `System.IdentityModel.Tokens.Jwt`, `Microsoft.IdentityModel.JsonWebTokens`, `Microsoft.IdentityModel.Tokens`, `Microsoft.IdentityModel.Logging`, `Microsoft.IdentityModel.Abstractions`, all 8.23.0; `Microsoft.Bcl.Cryptography 10.0.16` with the lock type `CentralTransitive`.
- Lock files that change: the new `Integration.Google` (new file), the new `Integration.GoogleStandIn` (new file, no package beyond the global analyzers), `CompositionRoot` and `IntegrationTests` (both reference the adapter, so they get the eight packages as transitive or project entries). No existing lock file holds a `Microsoft.IdentityModel` or `Microsoft.Bcl.Cryptography` entry today, and `ArchitectureTests` references only `API.Abstractions`, so its lock file does not change. [VERIFIED: `git grep` over the committed lock files this session]
- Order of work: add the pins, run `dotnet restore … --force-evaluate` once to write the lock files, then `dotnet restore … --locked-mode` must pass. [VERIFIED: both passed in the scratch copy]
- The advisory warning would not fail the build by itself, because `Directory.Build.props` lists `NU1901` to `NU1904` under `WarningsNotAsErrors`; the pin is needed because the decision asks for "no open advisory", not because the build stops. [VERIFIED: the scratch build passed with the warning before the pin was added]

### Alternatives Considered

| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| `[8.23.0]` + the transitive pin | `[8.26.0]`, which asks for `Microsoft.Bcl.Cryptography [10.0.16, )` itself | Needs no second pin, but was published 2026-12-24 (7 days old) and so fails the age rule; 8.25.0 (2026-12-02) turns thirty days old on 2027-01-01 and still asks for 10.0.2, so it still needs the pin |
| The adapter's own cache | `ConfigurationManager<OpenIdConnectConfiguration>` of the package | Measured: a rollover is not picked up by the request that meets it, and the test clock cannot move it (see Pitfall 2) |
| A stand-in made of base-library code | Signing the stand-in's tokens with the same package | The provider would be tested with the client's own library; the base-library signer is about forty lines and proves more |
| `AddGoogle`, `AddOpenIdConnect` | — | Refused by a locked decision |

**Installation** (from `src/backend/resume-constructor-core`):
```bash
# after adding the two PackageVersion lines and the PackageReference in the new project
dotnet restore ResumeConstructor.Core.slnx --force-evaluate
dotnet restore ResumeConstructor.Core.slnx --locked-mode
dotnet list ResumeConstructor.Core.slnx package --vulnerable --include-transitive
```

## Package Legitimacy Audit

The legitimacy command of the planning tool accepts npm, PyPI and crates only [VERIFIED: it answered with its usage line for `--ecosystem nuget`], so the two NuGet packages were audited by hand from nuget.org's registration metadata, as the research of Phase 2 did.

| Package | Registry | Age | Downloads | Source Repo | Verdict | Disposition |
|---------|----------|-----|-----------|-------------|---------|-------------|
| `Microsoft.IdentityModel.Protocols.OpenIdConnect` 8.23.0 | NuGet | first versions years old; this version 104 days; 145 versions | not read (the registration metadata carries no count) | `github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet` | OK by hand: author Microsoft, licence MIT, named by CONTEXT.md, no vulnerability entry | Approved |
| `Microsoft.Bcl.Cryptography` 10.0.16 | NuGet | published 2026-12-08 (23 days); the package line is years old | not read | the .NET runtime repository [ASSUMED] | OK by hand: author Microsoft, a servicing release of the .NET 10 line, the first without advisory GHSA-jhxf-6qff-p2jg | Approved as a transitive pin; see Open Question 1 on its age |

**Packages removed due to a SLOP verdict:** none.
**Packages flagged as suspicious:** none.
**Web app:** no package is added, so no npm audit applies.

## Measured results

All of this ran on 2026-12-31 on Windows 10 with .NET SDK 10.0.404 and Node 24.22.1, in a scratch solution under the system temp folder that copied the repository's `global.json` and `Directory.Packages.props` (exact pins, locked restore, `TreatWarningsAsErrors`). The scratch folder is removed; nothing in the repository was changed; the two processes started for the listening run (ports 5990 and 5991) were stopped.

**M1. Package against .NET 10, the central versions and locked restore.** Restore, locked restore and build passed for a class library on `net10.0` that references the package at `[8.23.0]`, for a host that references it, and for a test-like project with `Microsoft.AspNetCore.Mvc.Testing [10.0.13]`. Versions and dates from nuget.org: 8.19.2 (2026-07-14), 8.20.0 (unlisted), 8.21.0 (2026-07-22), 8.22.0 (2026-07-29), 8.23.0 (2026-09-18), 8.25.0 (2026-12-02), 8.26.0 (2026-12-24); there is no 8.24.0.

**M2. The advisory.** Without a pin: `NU1903` for `Microsoft.Bcl.Cryptography 10.0.2` (high). With `[10.0.16]` as a central transitive pin: no warning, locked restore passes, the vulnerable-package listing is empty.

**M3. The banned test-host type.** Both `factory.Server.CreateHandler()` and `((TestServer)services.GetRequiredService<IServer>()).CreateHandler()` fail the build with `RS0030` ("The symbol 'TestServer' is banned in this project") under the repository's `BannedSymbols.Tests.txt`; one `[SuppressMessage("ApiDesign", "RS0030:…", Justification = …)]` on the one method makes it pass.

**M4. The whole flow in process, no port** (the real client code, the stand-in, a host started by `WebApplicationFactory`, the adapter's named `HttpClient` on the host's own handler):

| Probe | Result |
|-------|--------|
| 1a discovery loaded in `StartedAsync` before the first request | PASS, two documents read (discovery and keys) |
| 1b `/health` of a fresh host | PASS, `Healthy` |
| 2a the authorize address is under the public address | PASS: `https://app.test/dev/google-stand-in/authorize?client_id=…&redirect_uri=https%3A%2F%2Fapp.test%2Fapi%2Faccount%2Fgoogle%2Fcallback&response_type=code&scope=openid%20email&state=…&nonce=…&code_challenge=…&code_challenge_method=S256&prompt=select_account` |
| 2b the flow cookie | PASS: `rc_google_flow=…; max-age=600; path=/api/account/google; samesite=lax; httponly` |
| 2c the authorize page is a `GET` form without script | PASS |
| 2d the provider redirects to the registered address with `code` and `state` | PASS |
| 2e the callback redirects to the app page | PASS: `https://app.test/sign-in?google=ok` (the probe's own code name) |
| 2f the identity the client hands on | PASS: subject, `ada@example.test`, verified |
| 2g the callback deletes the flow cookie | PASS: `rc_google_flow=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/api/account/google` |
| 3 the same address in other letters gives the same subject | PASS |
| 4 a second use of a code | PASS: token endpoint `400`, callback result failed |
| 5 cancel | PASS: `error=access_denied&state=…`, callback result cancelled |
| 6a no cookie, 6b the cookie of another flow, 6c a tampered cookie | PASS: failed, no call to the provider |
| 7 the box unticked | PASS: `email_verified` false reaches the callback |
| 8a wrong nonce | PASS: `OpenIdConnectProtocolInvalidNonceException` |
| 8b wrong audience | PASS: `SecurityTokenInvalidAudienceException` |
| 8c expired token | PASS: `SecurityTokenInvalidLifetimeException` |
| 8d wrong issuer | PASS: `SecurityTokenInvalidIssuerException` |
| 8e signed with another key under the same key id | PASS: `SecurityTokenInvalidSignatureException`, no document read again |
| 9a first sign-in after a key rollover (own cache) | PASS, two documents read again |
| 9b a second rollover inside the least reload time | PASS: refused with `SecurityTokenSignatureKeyNotFoundException`, nothing read |
| 9c after the least reload time (clock moved 31 s) | PASS, the new key is read |
| 9d a sign-in with known keys | PASS, no document read |
| 9e clock moved 20 minutes | PASS, no document read, token still inside its lifetime |
| 10a wrong client secret | PASS: `401 {"error":"invalid_client"}` |
| 10b wrong PKCE verifier | PASS: `400 {"error":"invalid_grant"}` |
| 10c unregistered redirect address | PASS: `400`, no redirect |
| 11a the adapter's clock two hours ahead | PASS: a fresh token is refused with `SecurityTokenInvalidLifetimeException` |
| 11b the clock set back | PASS: the same host accepts |
| 12 a host whose authority is `https://accounts.google.com`, on the in-process handler | PASS: the host starts, the check reads `Unhealthy`, one document asked, nothing leaves the process |
| 13 the same host without the warm-up | PASS (as a finding): a fresh host's check reads `Unhealthy` |

With the package's own `ConfigurationManager` instead of the cache, probes 9a and 9b failed: see M5.

**M5. The package's configuration manager** (8.23.0, a document retriever that counts its calls):

```
A first load: calls=2 keys=key-1
B right after RequestRefresh: calls=2 sameInstance=True keys=key-1
C 500 ms later: calls=4 keys=key-2
D second RequestRefresh inside RefreshInterval (00:05:00), 500 ms later: calls=4 keys=key-2
E direct retriever call (blocking): calls=6 keys=key-3
```

`RequestRefresh()` returns at once and the next `GetConfigurationAsync` still gives the old keys (B); the new keys arrive in the background (C); a second refresh inside `RefreshInterval` (five minutes, on the system clock) is dropped (D); `OpenIdConnectConfigurationRetriever.GetAsync(address, retriever, cancel)` is public, blocking and always reads (E). Reflection showed `TimeProvider` as a non-public member of `ConfigurationManager<T>` and of `TokenValidationParameters`, and none on `JsonWebTokenHandler` or `OpenIdConnectProtocolValidator`. The assembly holds a switch named `Switch.Microsoft.IdentityModel.UpdateConfigAsBlocking`; it was not tried.

**M6. `email_verified` as Google's sample shows it.** `JsonWebToken.TryGetPayloadValue("email_verified", out bool value)` answered `True:True` for the JSON value `true` and for the JSON string `"true"`, and `True:False` for `false` and `"false"`; `TryGetClaim` gives the text `true` or `false` in all four. Reading it as a `JsonElement` answered `false` (not found) in the earlier probe, so that overload must not be used.

**M7. The time-limited protector.** `ITimeLimitedDataProtector.Protect("x", 1 s)` reads at once and throws `CryptographicException: The payload expired at …` after 1.5 s of real time; its only constructor takes an `IDataProtector`, so it has no clock to replace.

**M8. A listening host that calls itself.** A host on `http://localhost:5990` with the authority `http://localhost:5990/dev/google-stand-in` logged, in this order: `Now listening on: http://localhost:5990`, `Sending HTTP request GET http://localhost:5990/dev/google-stand-in/.well-known/openid-configuration`, `Sending HTTP request GET …/keys`, `Application started`. Its first `/health` answered `200 Healthy`.

**M9. The dev server with a second forwarded path** (Vite 8.3.5 through its JavaScript interface, on port 5991, `proxy: { "/api/": { target }, "/dev/google-stand-in/": { target } }`, no `changeOrigin`):

| Step | Result |
|------|--------|
| `POST /api/account/google/start` through the dev server | `200`, `set-cookie: rc_google_flow=…` passed through, address `http://localhost:5991/dev/google-stand-in/authorize?…` |
| The authorize page through the dev server | `200 text/html`, the stand-in's page, not the app's `index.html` |
| Continue | `302`, `location: http://localhost:5991/api/account/google/callback?code=…&state=…` passed through unchanged |
| The callback with the cookie | `302`, `location: http://localhost:5991/sign-in?google=ok`, the cookie deleted |
| The callback again without the cookie | `location: …/sign-in?google=failed` |
| `/dev/google-stand-in/keys` | `200 application/json` from the backend |
| `/dev/google-stand-in/nope` | `404` from the backend |
| `/dev/other` (not forwarded) | `200 text/html`, the app's page |

**M10. Real browsers under the guard of the browser tests** (Playwright of the repository, a context that aborts every request to another origin than the app's):

```
chromium: page "Google stand-in" -> http://localhost:5991/sign-in?google=ok ; foreign requests 0 ; flow cookie left 0
chromium: cancel -> http://localhost:5991/sign-in?google=cancelled
webkit: page "Google stand-in" -> http://localhost:5991/sign-in?google=ok ; foreign requests 0 ; flow cookie left 0
webkit: cancel -> http://localhost:5991/sign-in?google=cancelled
firefox: not started (browserType.launch: spawn UNKNOWN)
```

Firefox does not start on this machine, which fits the repository's note that Firefox is proved by CI only. The cookie was not `Secure` (the request was `http`), so WebKit kept it.

**M11. The cookie on a return from another site.** With the provider page opened on `http://127.0.0.1:5990` (another site than `http://localhost:5991`) and the redirect back to the app's callback, the `SameSite=Lax` flow cookie was sent in Chromium and in WebKit, and the flow ended on `/sign-in?google=ok`. This is the case of the real Google; the stand-in itself is same-site, so the product's own browser tests do not exercise it.

**M12. Identity's external-login store on a plain context** (`AddIdentityCore<Account>().AddEntityFrameworkStores<Db>()` at `[10.0.16]`, SQLite, a context that derives from `DbContext` and maps `IdentityUserLogin<Guid>` by hand):

```
store type: UserOnlyStore`3<Account,Db,Guid>
entity types of the model: Account->account, IdentityUserLogin`1->account_login
create ada (no password): ok hasPassword=False
AddLogin ada: ok stampChanged=False
FindByLogin: ada@example.test ; unknown: null
GetLogins ada: Google/sub-1/null
AddLogin bob with the same subject: LoginAlreadyAssociated
AddLogin ada with a second subject threw DbUpdateException: SQLite Error 19: 'UNIQUE constraint failed: account_login.account_id, account_login.login_provider'.
AddPassword ada: ok stampChanged=True hasPassword=True
AddPassword ada again: UserAlreadyHasPassword
RemoveLogin ada: ok stampChanged=True logins=0
RemoveLogin ada again (no row): ok
RemovePassword ada: ok stampChanged=True hash=null
UpdateSecurityStamp bob: ok stampChanged=True
in one transaction: delete bob: ok
  create a new account with the same address: ok
  link it: ok
  new id differs: True ; login rows now: 1 ; owner of sub-9 is the new account: True
```

`dotnet-ef 10.0.16` scaffolded the table as:

```csharp
name: "account_login",
columns: table => new
{
    login_provider = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
    provider_key = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
    account_id = table.Column<Guid>(type: "TEXT", nullable: false)
},
constraints: table =>
{
    table.PrimaryKey("pk_account_login", x => new { x.login_provider, x.provider_key });
    table.ForeignKey(
        name: "fk_account_login_account_account_id",
        column: x => x.account_id,
        principalTable: "account",
        principalColumn: "id",
        onDelete: ReferentialAction.Cascade);
});
…
migrationBuilder.CreateIndex(
    name: "ux_account_login_account_id_login_provider",
    table: "account_login",
    columns: new[] { "account_id", "login_provider" },
    unique: true);
```

A run whose model and migrations disagreed stopped at `MigrateAsync` with `PendingModelChangesWarning`, so the mapping and its migration must land in the same commit.

**M13. The class filter of the test runner.** `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release --no-build --filter-class "*ProjectDocumentationTests" --list-tests`, run in `src/backend/resume-constructor-core` against the existing build output, listed exactly the six tests of that class.

## What the real Google endpoints require, and what the stand-in imitates

| Fact about Google | Source | What the stand-in and the client do |
|-------------------|--------|-------------------------------------|
| The discovery document is at `https://accounts.google.com/.well-known/openid-configuration`; the application hard-codes that address, fetches the document and takes the endpoint addresses from it | [CITED: developers.google.com/identity/openid-connect/openid-connect] | The client builds `<Authority>/.well-known/openid-configuration` and reads `authorization_endpoint`, `token_endpoint`, `jwks_uri`, `issuer`; the stand-in serves the same four members |
| The endpoints are on different hosts: issuer `https://accounts.google.com`, authorize `https://accounts.google.com/o/oauth2/v2/auth`, token `https://oauth2.googleapis.com/token`, keys `https://www.googleapis.com/oauth2/v3/certs`; signing algorithm `RS256` only; `code_challenge_methods_supported` holds `plain` and `S256`; `token_endpoint_auth_methods_supported` holds `client_secret_post` and `client_secret_basic` | [VERIFIED: the public discovery document, read this session with a request that carried nothing of this project] | The stand-in's split is of the same kind: issuer, token and keys at the backend's listening address, the authorize page under `App:PublicAddress`. The client sends the secret in the form body (`client_secret_post`) and accepts `RS256` only |
| `redirect_uri` "must exactly match one of the authorized redirect URIs"; "the `http` or `https` scheme, case, and trailing slash ('`/`') must all match"; a mismatch fails with `redirect_uri_mismatch`, shown by Google, not redirected | [CITED: developers.google.com/identity/protocols/oauth2/web-server] | The stand-in registers exactly `<App:PublicAddress>/api/account/google/callback`, compares by ordinal equality and answers `400` without a redirect (probe 10c). The token endpoint compares the same value again (Google: "must be an authorized redirect URI") |
| Redirect addresses must be `https`, hosts cannot be raw IP addresses, no fragment, no wildcard; localhost addresses are exempt from the `https` rule | [CITED: support.google.com/cloud/answer/15549257] | `http://localhost:5173/api/account/google/callback` can be registered for the local run; the production address is `https` |
| `scope` "must begin with the `openid` value"; a basic request is `openid email`; `response_type` is `code` | [CITED: developers.google.com/identity/openid-connect/openid-connect] | The client sends `scope=openid email` and `response_type=code`; the stand-in refuses another response type |
| `prompt` values are `none`, `consent` and `select_account`; with `select_account` the server "prompts the user to select a user account" | [CITED: same page] | The client sends `prompt=select_account`; the stand-in's page is always shown, which is the same effect |
| `state` is returned as sent; a refusal by the user comes back as `error=access_denied` on the redirect address | [CITED: developers.google.com/identity/protocols/oauth2/web-server] | Probes 2d and 5 |
| Token request fields: `code`, `client_id`, `client_secret`, `redirect_uri`, `grant_type=authorization_code`; answer fields: `access_token`, `expires_in`, `id_token`, `scope`, `token_type` (always `Bearer`) | [CITED: developers.google.com/identity/openid-connect/openid-connect] | The stand-in reads a form body and answers the same five members; it adds the PKCE check on `code_verifier` |
| `iss` is "always `https://accounts.google.com` or `accounts.google.com`" | [CITED: same page] | The client accepts the issuer of the discovery document and the same value without `https://` (see Pattern 2); the stand-in's issuer is its authority |
| `aud` "must be one of the OAuth 2.0 client IDs of your application" | [CITED: same page] | `ValidAudience` is the configured client id (probe 8b) |
| `sub` is "unique among all Google Accounts and never reused", at most "255 case-sensitive ASCII characters"; "Use `sub` within your application as the unique-identifier key for the user"; the `email` claim "may not be unique to this account and could change over time" and must not be the key | [CITED: same page] | The link is keyed by `sub`; the column is 255 long and compared case-sensitively (SQLite's default comparison is binary); the stand-in derives a stable subject from the address unless the form gives one |
| `email_verified` is "True if the user's email address has been verified; otherwise false"; the page's sample payload shows it as the string `"true"` | [CITED: same page] | The client reads it with the `bool` overload, which accepts both forms (M6); anything else counts as not verified. A test sends the string form through a stand-in switch |
| `exp`, `iat` in seconds since the epoch; `nonce` is the value of the request; `at_hash` ties the access token to the ID token; `azp` is the client id of the presenter | [CITED: same page] | The stand-in writes all of them; the client's protocol validator checks the nonce and `at_hash` |
| The ID token's signature is checked against the keys at `jwks_uri`; the page also says a token received directly from Google over HTTPS with the client secret can be trusted without that check | [CITED: same page] | The locked decision asks for the full check, and it is cheap: keys are cached |
| The client secret is shown once, at creation; afterwards only its last four characters | [CITED: support.google.com/cloud/answer/15549257] | The root README tells the owner to store it at creation and to give it through `Google__ClientSecret` or user secrets |
| The discovery document says `authorization_response_iss_parameter_supported: true`, so Google may add an `iss` value (and other values) to the redirect | [VERIFIED: the public discovery document] | The callback reads only `code`, `state` and `error` and ignores every other query value; one integration test sends extra values |

What the documentation does not say and Phase 34 has to prove on the real address: that Google accepts and enforces `code_challenge` for a web-server client (the two pages read do not describe PKCE for this client type; only the discovery document lists `S256`), the lifetime of an authorization code, and the form of `iss` that the token endpoint really sends.

## Architecture Patterns

### System Architecture Diagram

```
Browser (app origin: http://localhost:5173 in development, App:PublicAddress in production)
  |
  | 1. POST /api/account/google/start  {purpose, returnTo}      (request header, rate limit)
  v
API endpoint ──> Application use case ──> IIdentityProvider.StartAsync(redirectAddress)
  |                                          └─ Integration.Google: discovery (cached) -> address, state, nonce, verifier
  |  <- 200 {address} + Set-Cookie rc_google_flow (Data Protection; state, nonce, verifier, purpose, account id, returnTo, issued-at)
  v
Browser assigns window.location = address
  |
  | 2. GET <authorize endpoint>?client_id&redirect_uri&response_type=code&scope&state&nonce&code_challenge&prompt
  v
Provider  ── Google: accounts.google.com (another site)
          └─ Stand-in: <app origin>/dev/google-stand-in/authorize  ──dev server forwards──> backend (Development only)
  |            plain GET form: address, verified box, optional subject, continue | cancel
  | 3. 302 <App:PublicAddress>/api/account/google/callback?code&state        (or ?error=access_denied&state)
  v
API callback (GET, rate limit, no request header)
  |  read + delete rc_google_flow ── missing / tampered / too old / state differs ──> 302 /sign-in?google=failed
  |  error present ───────────────────────────────────────────────────────────────> 302 /sign-in?google=cancelled
  v
Application use case ──> IIdentityProvider.RedeemAsync(code, redirectAddress, nonce, verifier)
  |                         └─ Integration.Google ──HttpClient──> token endpoint (form body, secret, verifier)
  |                               validate ID token: signature (keys of the discovery document, reload once on an unknown key),
  |                               issuer, audience, lifetime (clock port), nonce, at_hash  ── any failure ──> failed outcome + one warning
  v
The linking rule (Application, stores of DAL):
  purpose = connect ── session account = flow account? ── subject free? ──> add link, renew stamp, new session cookie ──> 302 /account?google=connected
  │                                                      └ subject linked elsewhere ──> 302 /account?google=<in use>
  purpose = sign in
    ├ link exists ───────────────────────────> session cookie ──> 302 /sign-in?returnTo=…   (the app's guard moves on)
    ├ email_verified is not true ────────────> 302 /sign-in?google=<not verified>
    ├ verified account with that address ────> 302 /sign-in?google=<exists, not linked>
    └ no account, or an unverified one ──────> Set-Cookie rc_google_sign_up (subject, address, issued-at) ──> 302 /sign-up/google
                                                   |
  4. GET /api/account/google/pending-sign-up -> address        5. POST /api/account/google/sign-up {accepted, versions, language}
                                                   v
                              DAL, one transaction: delete the unverified account if any -> create account (verified, no password)
                              -> consent rows -> login row;  then session cookie, delete rc_google_sign_up, 204
```

### Recommended Project Structure

```
src/backend/resume-constructor-core/
├── ResumeConstructor.Core.Integration.Abstractions/Identity/   # the port and its DTOs (no vendor type)
├── ResumeConstructor.Core.Integration.Google/                  # new: registration (the one public type), options + validator,
│   └── docs/README.md                                          #      client, document retriever, key cache, warm-up, health check
├── ResumeConstructor.Core.Integration.GoogleStandIn/           # new: registration (services + routes), provider state, page, signer
│   └── docs/README.md
├── ResumeConstructor.Core.Application.Abstractions/Account/    # use-case ports: Google start, callback outcome, Google sign-up, ways in
├── ResumeConstructor.Core.Application/Account/                 # the linking rule and the ways-in rules
├── ResumeConstructor.Core.DAL.Abstractions/Accounts/           # port methods for links, password, replace-and-create
├── ResumeConstructor.Core.DAL/Accounts/                        # AccountLoginMapping, store methods over the user manager
├── ResumeConstructor.Core.DAL/Migrations/                      # one new scaffolded migration
├── ResumeConstructor.Core.API.Abstractions/                    # routes, DTOs, the new problem codes, the callback result codes
├── ResumeConstructor.Core.API/Account/                         # eight endpoints, the two cookies, three limit policies
└── ResumeConstructor.Core.IntegrationTests/Google/             # the tests of the flow, the client's refusals and the linking rule
src/frontend/user-app/
├── vite.config.ts                                              # the second forwarded path
├── src/api/                                                    # calls, the sign-in-methods query, the leave helper, mock scenarios
├── src/features/account/                                       # the button, /sign-up/google, 'Ways to sign in'
├── src/app/router.tsx                                          # the new route, the google search value
└── e2e/                                                        # the stand-in step in account.ts and the new specs
```

### Pattern 1: The port takes the redirect address and returns the flow values

**What:** `Integration.Google` references only `Integration.Abstractions`, so it can read neither `ApiRoutes` nor Application's `PublicAddressOptions`. The port method therefore takes the absolute redirect address as an argument; the API endpoint builds it from `App:PublicAddress` and the route constant and passes it down through the use case. The adapter returns the address to go to together with state, nonce and verifier; it keeps nothing between the two calls.
**When to use:** Both port methods. `RedeemAsync` gets the same redirect address again, because the token endpoint compares it.
**Shape (names are the plan's to choose):**
```csharp
public interface IIdentityProvider
{
    Task<IdentityRequest> StartAsync(string redirectAddress, CancellationToken cancellationToken);
    Task<IdentityOutcome> RedeemAsync(IdentityRedemption redemption, CancellationToken cancellationToken);
}
// IdentityRequest: Address, State, Nonce, CodeVerifier.   IdentityRedemption: Code, RedirectAddress, Nonce, CodeVerifier.
// IdentityOutcome: Succeeded + ExternalIdentity(Subject, Email, EmailVerified), or failed with no detail.
```
`StartAsync` needs the discovery document (for the authorize endpoint), so it can fail when the provider is unreachable and nothing was loaded yet: the start route then answers the error the plan chooses (a `503` with no code is in line with record 0004, which gives a framework answer a code for `401` and `429` only), and the app shows its general failure text.

### Pattern 2: The client: the library parses and validates, the adapter caches on the clock port

**What:** A document retriever over `IHttpClientFactory` (the `HttpClient` constructors are banned, and the package's own `HttpDocumentRetriever` would open its own handler and bypass the test host); a cache that holds one `OpenIdConnectConfiguration` and the time it was loaded; `JsonWebTokenHandler.ValidateTokenAsync` for signature, issuer, audience and lifetime; `OpenIdConnectProtocolValidator.ValidateTokenResponse` for the nonce and `at_hash`.
**Rules that the measurement gave:**
- The cache reloads when it is older than its maximum age (twelve hours matches the library's own `AutomaticRefreshInterval`) and, on a token whose key id is unknown, once more when the last load is older than a least reload time (thirty seconds in the probe). An unknown key inside that time is refused without a call, so a stream of forged tokens cannot make the host call the provider for each one. A failed reload keeps the old document.
- The lifetime is checked by a `LifetimeValidator` delegate on `TimeProvider`, with a small allowed skew. The delegate must accept a missing `notBefore`: after a signature failure the library calls it with `DateTime.MinValue`, and `start - skew` then throws. Write the comparison as `now + skew >= start`.
- `RequireTimeStampInNonce = false`: the library's own nonce lifetime counts on the system clock, and the flow cookie already bounds the age of the nonce.
- `MapInboundClaims = false`, `ValidAlgorithms = [RsaSha256]`, `RequireSignedTokens = true`, `RequireExpirationTime = true`.
- `ValidIssuers`: the issuer of the discovery document and the same value without `https://`, because Google documents both forms. [ASSUMED for the behaviour with two values: the probe ran with the single `ValidIssuer`]
- The retriever refuses an address that is not `https` when the authority is `https` (the library's `RequireHttps` in the adapter's own words), so a discovery document cannot point the client at a plain address.
- Any failure is one outcome, "failed", and one warning that names the exception type only: an exception message of the library can hold parts of a token.

### Pattern 3: The stand-in: base-library code, the same host, test switches by service only

**What:** A singleton state object (an `RSA` key and its key id, a dictionary of codes) and five route handlers under `/dev/google-stand-in/`: `.well-known/openid-configuration`, `keys`, `authorize` (the form and its two actions), `token`. Tokens are signed by hand as RS256 (header and payload as JSON, base64url, `RSA.SignData` with PKCS#1 v1.5 and SHA-256).
**Rules:**
- Issuer, token endpoint and keys address are built from `Google:Authority`; the authorize endpoint from `App:PublicAddress`. The project binds both sections itself (as `MailCatcherOptions` binds two), because it may reference only `Integration.Abstractions`.
- `authorize` refuses an unknown client id, an unregistered redirect address, another response type and a missing challenge with `400` and never redirects there. `cancel` redirects with `error=access_denied` and the state.
- `token` reads the form with `HttpRequest.ReadFormAsync()` (no antiforgery service is involved in a minimal API that reads the form itself), answers `401 invalid_client` for a wrong secret and `400 invalid_grant` for an unknown, used or old code, another redirect address or a wrong verifier. A code is removed when it is read, used or not.
- The form's `action` is the relative path `/dev/google-stand-in/authorize`, so the page works behind the dev server and at the backend's own address alike.
- Times in the token (`iat`, `exp`) and the age of a code come from `TimeProvider`: the banned-API list forbids the system clock anyway, and a test that moves the test clock then moves the provider and the client together.
- The default subject is derived from the upper-cased address (the probe used the first 21 hexadecimal characters of its SHA-256), so one address is one Google account in every run and after a restart.
- Every route is mapped with `.ExcludeFromDescription()`: a route handler outside `/api` would otherwise enter the served OpenAPI document and break the path test and the committed copy.
- The misbehaviour switches (wrong nonce, wrong audience, wrong issuer, expired, another key, `email_verified` as a string, a key rollover) are members of the state object, reached by tests through the host's services (the test assembly sees internals). No query value or form field sets one.
- The page is English, has no script and no style sheet of the app, and says on its face that it is a development stand-in.

### Pattern 4: Two cookies, each with its issue time inside

**What:** One small helper in API that writes and reads a protected cookie: serialise a record to JSON, protect it with a purpose of its own (one purpose per cookie), write it with `HttpOnly`, `SameSite=Lax`, `Path=/api/account/google`, `Secure` as the session setting says, and a `MaxAge` equal to the lifetime; on read, unprotect, compare the issue time inside the payload with `TimeProvider`, and treat every failure (missing, unreadable, too old) as "none".
**Why the issue time is inside:** the time-limited protector counts on the system clock and takes no clock (M7), and `MaxAge` is only a request to the browser.
**Rules:** the flow cookie is deleted at the top of the callback, before anything else, with the same path; the state is compared in fixed time (`CryptographicOperations.FixedTimeEquals` over the bytes); the pending sign-up cookie is deleted when the sign-up succeeds and when the callback starts a new flow result; `GET google/pending-sign-up` only reads it.
**Size:** state, nonce and verifier are 43 characters each (32 random bytes in base64url); the protected flow cookie in the probe was well under one kilobyte.

### Pattern 5: The callback

**What:** A `GET` route handler that always returns a redirect built from `App:PublicAddress`.
**Order:** rate limit, read and delete the flow cookie, `error` present, state equal, redeem, the linking rule, redirect.
**Rules:**
- It reads only `code`, `state` and `error` from the query and ignores everything else.
- For a connect it requires the session of this browser and that its account id equals the one in the flow cookie; the session cookie is `SameSite=Lax` [VERIFIED: `ResumeConstructor.Core.API/Session/SessionCookieSetup.cs:36`, printed this session: `options.Cookie.SameSite = SameSiteMode.Lax;`], so it is sent on the return from Google as the flow cookie is (M11).
- The `returnTo` of the flow cookie is appended as a query value and never interpreted by the server; the app's `safeReturnPath` decides.
- It is kept out of the published document with `.ExcludeFromDescription()`: it has no `2xx` answer, the app never calls it (the browser is sent there), and `GetOpenApiDocument_Development_EveryOperationDeclaresASuccessAnswer` would fail on it. Its route constant and the result codes are still constants of `API.Abstractions`; the app holds the code names in one place of its own, and one integration test pins the list so that both sides change together.
- It is the one changing `GET`: `RequestHeaderMiddleware` checks only non-reading methods, so no code changes there; the docs name the exception.
- A rate-limit refusal on this route is the framework's `429` problem answer, seen by a person in the browser as JSON. That is the cost of "the callback must not be free"; give it a generous number (see the settings table) and state it in the record.

### Pattern 6: `account_login` on Identity's user-only store

**What:** Map `IdentityUserLogin<Guid>` in `ResumeDbContext` with one `IEntityTypeConfiguration` in `DAL/Accounts/`, as measured in M12:
```csharp
builder.ToTable("account_login");
builder.HasKey(login => new { login.LoginProvider, login.ProviderKey }).HasName("pk_account_login");
builder.HasOne<Account>().WithMany().HasForeignKey(login => login.UserId)
    .HasConstraintName("fk_account_login_account_account_id").OnDelete(DeleteBehavior.Cascade);
builder.HasIndex(login => new { login.UserId, login.LoginProvider }).IsUnique()
    .HasDatabaseName("ux_account_login_account_id_login_provider");
builder.Property(login => login.LoginProvider).HasColumnName("login_provider").HasMaxLength(32);
builder.Property(login => login.ProviderKey).HasColumnName("provider_key").HasMaxLength(255);
builder.Property(login => login.UserId).HasColumnName("account_id");
builder.Ignore(login => login.ProviderDisplayName);
```
**Why it works without a change of registration:** `AddEntityFrameworkStores` on a context that does not derive from Identity's context registers `UserOnlyStore<Account, ResumeDbContext, Guid>`, which reads and writes logins through `Set<IdentityUserLogin<Guid>>()`; once the entity is in the model, `AddLoginAsync`, `FindByLoginAsync`, `GetLoginsAsync` and `RemoveLoginAsync` work. Leaving the display-name column out is safe: the store sets the property, EF Core ignores it, `GetLoginsAsync` answers `null` for it.
**Rules from the measurement:**
- "One Google account, one account" is the primary key; the user manager answers `LoginAlreadyAssociated` before the insert.
- "One account, one Google link" is the second unique index; the user manager does not check it, so the store asks `GetLoginsAsync` first and also treats the `DbUpdateException` of a race as "already connected".
- `AddLoginAsync` does not renew the security stamp; `RemoveLoginAsync`, `AddPasswordAsync` and `RemovePasswordAsync` do. The connect path calls `UpdateSecurityStampAsync` itself. The store returns the new stamp to the route, which issues the session cookie again.
- `RemoveLoginAsync` for a row that is not there answers success, so "disconnect" checks the row first when it must tell the two apart.
- Delete, create and link in one transaction work with the user manager's own saves inside a `BeginTransactionAsync` scope, in the manner of `AccountStore.CreateAsync`.
- The comment in `AccountStore` that no login method is called, and the same sentence in record 0005, become untrue and change with the mapping.
- The migration is scaffolded with the repository's `dotnet-ef 10.0.16` and committed as generated code (record 0004 of the backend); no SQL is written by hand.

### Pattern 7: Settings, start rules and the health check

**Settings (keys inside the sections are the plan's to choose; the numbers are this research's proposal):**

| Key | `appsettings.json` | `appsettings.Development.json` | Notes |
|-----|--------------------|--------------------------------|-------|
| `Google:Provider` | `Google` | `StandIn` | locked |
| `Google:Authority` | `https://accounts.google.com` | `http://localhost:5080/dev/google-stand-in` | the backend's launch-profile address |
| `Google:ClientId`, `Google:ClientSecret` | absent | the stand-in's fixed values, named as not secret | locked |
| lifetime of the flow cookie | `00:10:00` | — | read by API |
| lifetime of the pending sign-up cookie | `00:15:00` | — | read by API |
| `RateLimits:GoogleStart` | `PermitLimit` 20, `Window` `00:10:00` | — | a person may start several times |
| `RateLimits:GoogleCallback` | `PermitLimit` 20, `Window` `00:10:00` | — | one per start |
| `RateLimits:GoogleSignUp` | `PermitLimit` 5, `Window` `00:10:00` | — | as `SignUp` today |

The existing section has exactly four entries [VERIFIED: `ResumeConstructor.Core.CompositionRoot/appsettings.json:35-52`, read this session: `"SignUp"`, `"SignIn"`, `"ResendVerification"`, `"ForgotPassword"`, each with `"PermitLimit": 5` and `"Window": "00:10:00"`], and the document versions are `"TermsVersion": "2026-12-draft"` and `"PrivacyVersion": "2026-12-draft"` [VERIFIED: same file, lines 31-34].

**Start rules:** one options class with private setters and a validator in `Integration.Google`, bound with `BindNonPublicProperties` and `ValidateOnStart`, in the pattern of `MailCatcherRegistration`. Outside Development it fails, naming the key, for `Provider` = `StandIn`, a missing client id, a missing client secret and an authority that is not an absolute `https` address. In Development with `Provider` = `StandIn` it also needs the authority and the two fixed values. The stand-in's registration does nothing unless the environment is Development and the provider is `StandIn`.

**The health check and the warm-up:** the check reads one flag of the cache ("a document is loaded") and calls nothing. An `IHostedLifecycleService` of the adapter loads the document once in `StartedAsync`, bounded to a few seconds, and logs one warning when it fails; it never throws, so a host without a route to the provider still starts and reads `Degraded` until the first successful load. `StartedAsync` runs after the server listens (M8), so the stand-in is reachable at the host's own address, and after the test server exists (probe 1a). Without the warm-up a fresh host reads `Degraded` until somebody starts a Google sign-in, and `GetHealth_NoFailingCheck_Returns200Healthy` fails (probe 13).

### Pattern 8: The test host

- `ResumeApiFactory.UseTestSettings` adds the `Google` settings for every host: in Development `Provider` = `StandIn`, `Authority` = `http://localhost/dev/google-stand-in` (the base address of the in-process server), and test client values; in every other environment `Provider` = `Google`, an `https` authority and test client values, so the hosts that tests start in Production and Staging keep starting and their "names only this setting" assertions keep holding.
- The factory gives the adapter's named `HttpClient` the handler of the in-process server in every environment:
```csharp
services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(InProcessHandler);

[SuppressMessage("ApiDesign", "RS0030:Do not use banned APIs", Justification = "…the one place that hands the in-process handler to the identity adapter…")]
private static HttpMessageHandler InProcessHandler(IServiceProvider services) =>
    ((TestServer)services.GetRequiredService<IServer>()).CreateHandler();
```
  The cast through `IServer` is needed because the warm-up runs while the factory is still starting the host, when the factory's own `Server` property is not ready. With this handler a Production test host asks its own process for the discovery document, gets `404`, logs the warning and reads `Degraded`; nothing leaves the process (probe 12). The name of the client is a constant the tests reach as an internal of the adapter.
- A test of the flow: `POST google/start` with the factory's client (it carries the request header), read the address, `GET` it with the query a form would send (`email`, `verified`, `sub`, `action`), read the `Location`, `GET` the callback with the cookies, read the `Location`. The client must not follow redirects by itself (`AllowAutoRedirect = false` in the factory's client options) and must keep cookies; the cookie path `/api/account/google` is honoured by the cookie container.
- `HostProcessTests` starts the real program in Production: `AddLocalOnlySettings` gets `Google__ClientId` and `Google__ClientSecret`. Both of its runs stop before the host has started, so no warm-up runs there and nothing is asked of Google.

### Pattern 9: The dev server, the browser tests and the app

- `vite.config.ts` today [VERIFIED: `src/frontend/user-app/vite.config.ts:18-20`, read this session: `proxy: {` / `"/api/": { target: backendUrl },` / `},`] gets a second key, `"/dev/google-stand-in/": { target: backendUrl }`. No `changeOrigin` and no rewrite: `Set-Cookie` and `Location` pass through unchanged (M9), and the redirect targets are built from `App:PublicAddress` by the backend, not from the `Host` header.
- `playwright.config.ts`: the backend's environment gets `Google__Authority: "http://localhost:5081/dev/google-stand-in"` (its listening address there) and the three new `RateLimits__…__PermitLimit` values at `100000`, beside the four it has. `App__PublicAddress` is already the app's address, so the authorize page opens on the app's origin and the guard of `e2e/fixtures.ts` sees no foreign request (M10).
- `e2e/account.ts` gets one step that waits for the stand-in's page, fills the label of the address field, sets the verified box and the subject when asked, and presses continue or cancel. The page's texts are constants of that file, as the other English texts are.
- The router: `/sign-up/google` is a page for visitors only ("a signed-in user who opens it is sent to `/account`"), so it goes into the guard `VisitorOnly` and into the list `visitorOnlyPaths` of `src/app/return-path.test.ts`, not into `returnPaths`. `readSignInSearch` keeps `returnTo` and now also a `google` value that is one of the known codes; `/account` gets the same search check. The value is removed with a replacing move after the text is shown.
- After a Google sign-in the callback lands on `/sign-in?returnTo=…` with the session cookie set: the existing guard sends the signed-in user on, so no new move logic is needed.
- The start call answers JSON, so its mock factory gets an entry in `schemaOfMock` of `src/api/generated-mocks.test.ts`, as do `pending-sign-up` and `sign-in-methods`.
- Leaving for the provider is one exported function of the api module that assigns `window.location`. Component tests run in a real browser, where the location object cannot be spied on and a real move would unload the test page; the test replaces the helper module (see Pitfall 11).

### Anti-Patterns to Avoid

- **Linking or opening by equal address** in any branch, including "the Google address equals the session's address" on a connect: the key is the subject only.
- **`ConfigurationManager.RequestRefresh()` followed by an immediate retry:** measured to use the old keys.
- **`ToTimeLimitedDataProtector` for the two cookies:** system clock only.
- **`HttpDocumentRetriever` or `new HttpClient()`** in the adapter: banned, and it would leave the process in tests.
- **Building a redirect from `Request.Host` or `Request.Scheme`:** behind the dev server the backend sees the app's host only by luck of the proxy; `App:PublicAddress` is the rule.
- **A problem body from the callback, or a redirect to an address taken from the query.**
- **Logging the library's exception message, the query string of the callback or the body of the token answer.**
- **A switch on the authorize page that makes the stand-in misbehave.**
- **`#pragma warning disable`** for the one exemption: the repository records it with `[SuppressMessage]`.
- **Writing the migration or the model snapshot by hand.**

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Signature check of the ID token, key selection by key id | Own RSA verification | `JsonWebTokenHandler.ValidateTokenAsync` | Locked; algorithm confusion and key matching are where hand-made code fails |
| Parsing the discovery document and the key set | Own JSON reading | `OpenIdConnectConfigurationRetriever.GetAsync` | Gives typed endpoints and `SigningKeys` in one call |
| Nonce and `at_hash` checks | String compares | `OpenIdConnectProtocolValidator.ValidateTokenResponse` | Measured (probe 8a) |
| The link table and its uniqueness | An own entity and store | Identity's `IdentityUserLogin<Guid>` and the user manager | Locked; measured |
| Password add and remove, stamp renewal | Own hash handling | `AddPasswordAsync`, `RemovePasswordAsync`, `UpdateSecurityStampAsync` | Keeps the password rules and the hasher of Phase 2 |
| Cookie confidentiality and integrity | Own encryption | Data Protection with a purpose per cookie | The key ring is already stored |
| Query strings | String concatenation | `QueryHelpers.AddQueryString` | Encoding of the redirect address and of `returnTo` |
| Base64url | `Replace('+', '-')` chains | `System.Buffers.Text.Base64Url` | In the shared framework of .NET 10 |
| Rate limits | Counters | A policy on `ClientAddressLimitPolicy`, as the six existing ones | Same options and tests |
| Forwarding in development | A script or a second origin | Vite's `server.proxy` | Measured |

**Key insight:** the only hand-made cryptography of the phase is on the stand-in's side (signing a token, hashing a verifier), where a mistake makes a test fail, never a user's account open.

## Common Pitfalls

### Pitfall 1: The transitive package with an open advisory
**What goes wrong:** the build passes with a warning that nobody reads, and the decision "no open advisory" is broken silently.
**Why it happens:** `NU1903` is listed under `WarningsNotAsErrors`; restore takes the lowest matching version, 10.0.2.
**How to avoid:** add the central transitive pin in the same commit as the package; run the vulnerable-package listing in that plan's verification.
**Warning signs:** `NU1903` in the restore output; `Microsoft.Bcl.Cryptography` at 10.0.2 in a lock file.

### Pitfall 2: Key rollover through the library's manager
**What goes wrong:** the first sign-in after Google changes its keys fails, and every one after it for up to five minutes when a second change follows.
**Why it happens:** background refresh, a throttle on the system clock, no public clock (M5).
**How to avoid:** the adapter's own cache (Pattern 2). The rollover test moves the test clock past the least reload time between two rollovers on one host.
**Warning signs:** `SecurityTokenSignatureKeyNotFoundException` in a test right after a stand-in key change.

### Pitfall 3: A fresh host that is not `Healthy`
**What goes wrong:** `GetHealth_NoFailingCheck_Returns200Healthy` fails, and the local run shows `Degraded` until the first Google sign-in.
**How to avoid:** the warm-up in `StartedAsync`. It must log at Warning at most: `FreshHostLogTests` allows no entry at Error or above on a fresh host.
**Warning signs:** a health answer with the new check `Unhealthy` on a host that just started.

### Pitfall 4: The lifetime delegate and a missing `notBefore`
**What goes wrong:** an `ArgumentOutOfRangeException` inside validation after any signature failure.
**How to avoid:** never subtract from `notBefore`; compare `now + skew >= notBefore` and `now - skew < expires`.

### Pitfall 5: Reading `email_verified`
**What goes wrong:** a verified address is treated as unverified (the `JsonElement` overload did not find the claim), or a string form is missed.
**How to avoid:** the `bool` overload; one test with the JSON boolean and one with the string.

### Pitfall 6: The stamp is not renewed on a connect
**What goes wrong:** other sessions survive a connect although the decision says every change of the ways in ends them.
**Why it happens:** `AddLoginAsync` leaves the stamp alone (M12).
**How to avoid:** the store calls `UpdateSecurityStampAsync` in the same unit of work and returns the stamp; a test with a second client proves the sign-out after the check interval.

### Pitfall 7: A second link for one account is a database error
**What goes wrong:** a `500` instead of the code "a Google account is already connected".
**How to avoid:** check `GetLoginsAsync` first and map the `DbUpdateException` of the index too.

### Pitfall 8: The password sign-up change meets the mail interval
**What goes wrong:** a second sign-up for an unverified address inside `Account:MailInterval` renews the stamp, which ends the link of the first e-mail, while the interval allows no new e-mail (`PostSignUp_KnownAddressWithinTheMailInterval_QueuesNothingAndStillReturns204` pins that). The mailbox owner holds a dead link until "send again" after the interval.
**How to avoid:** build the decision as written and pin the consequence with a test: inside the interval the earlier link stops working, the answer is still `204`, and a resend after the interval gives a working link. See Open Question 3 for the alternative.
**Warning signs:** a test that verifies with the first link after a second sign-up.

### Pitfall 9: Equal work on the changed sign-up path
**What goes wrong:** the unverified branch now writes (remove the hash, renew the stamp, replace consent rows, queue an e-mail) where it only queued before, so its time drifts from the other two branches, or it hashes twice.
**How to avoid:** keep exactly one hash per request, before the lookup, as `PostSignUp_KnownAddress_HashesThePasswordBeforeTheDuplicateCheck` pins; do the writes in one transaction; the new password's hash is computed and dropped.

### Pitfall 10: The stand-in or the callback leaks into the published document
**What goes wrong:** `GetOpenApiDocument_Development_PublishesOnlyKebabCaseApiPaths`, `OpenApiDocument_CommittedCopy_EqualsTheServedDocument` or `…EveryOperationDeclaresASuccessAnswer` fail, or the generated client gets a useless function for the callback.
**How to avoid:** `.ExcludeFromDescription()` on the callback and on every stand-in route; then `pnpm run contract:write`, `pnpm run generate`.

### Pitfall 11: Spying on the window's location in a component test
**What goes wrong:** the test page navigates away, or the spy throws because the location object of a real browser cannot be redefined.
**How to avoid:** the move is one exported function in a module of its own inside `src/api/`; the test replaces that module with the test runner's module mock in spy mode and asserts the address. Prove this in the first component test of the phase before other tests build on it. [ASSUMED: not run in this session]

### Pitfall 12: The cookie path and the app
**What goes wrong:** somebody expects the app to see or clear the two cookies, or maps a route outside `/api/account/google` that needs one.
**How to avoid:** all five Google routes are under `/api/account/google/`; the cookies are deleted with the same path and attributes they were set with.

### Pitfall 13: A different local port
**What goes wrong:** a developer starts the backend on another port; the authority still names 5080; the warm-up fails and every Google sign-in ends as "failed".
**How to avoid:** the README states that `Google:Authority` follows the backend's own address, with the environment variable to set; the warning of the warm-up names the authority.

### Pitfall 14: Tests that share a host and its stand-in state
**What goes wrong:** one test's misbehaviour switch or key rollover breaks another test of the same host.
**How to avoid:** a test that sets a switch or rotates the key makes its own factory, as the tests with settings of their own do today.

### Pitfall 15: `WebKit` and `Secure`
**What goes wrong:** the two cookies are `Secure` on `http://localhost` and WebKit drops them.
**How to avoid:** take `Secure` from `SessionOptions.CookieSecure`, which is `SameAsRequest` in development and `Always` elsewhere; the browser test of the flow on WebKit is the proof (M10 ran it without `Secure`).

## Code Examples

Measured in the scratch solution; names are placeholders.

### The document retriever over the client factory
```csharp
// Source: measured this session against Microsoft.IdentityModel.Protocols 8.23.0
internal sealed class FactoryDocumentRetriever(IHttpClientFactory factory, bool requireHttps) : IDocumentRetriever
{
    public async Task<string> GetDocumentAsync(string address, CancellationToken cancel)
    {
        if (requireHttps && !address.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The address of a provider document must be https.");
        }

        using HttpClient client = factory.CreateClient(HttpClientName);
        using HttpResponseMessage response = await client.GetAsync(address, cancel);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancel);
    }
}
```

### The cache on the clock port
```csharp
// unknownKey: true only for the one retry after SecurityTokenSignatureKeyNotFoundException
private async Task<OpenIdConnectConfiguration> ConfigurationAsync(bool unknownKey, CancellationToken cancel)
{
    OpenIdConnectConfiguration? current = _current;
    if (current is not null && _time.GetUtcNow() - _loadedAt < (unknownKey ? MinReload : MaxAge))
    {
        return current;
    }

    await _gate.WaitAsync(cancel);
    try
    {
        current = _current;
        if (current is not null && _time.GetUtcNow() - _loadedAt < (unknownKey ? MinReload : MaxAge))
        {
            return current;
        }

        try
        {
            OpenIdConnectConfiguration loaded =
                await OpenIdConnectConfigurationRetriever.GetAsync(_metadataAddress, _retriever, cancel);
            _current = loaded;
            _loadedAt = _time.GetUtcNow();
            return loaded;
        }
        catch (Exception exception) when (exception is not OperationCanceledException && current is not null)
        {
            return current;   // a failed reload keeps the old document
        }
    }
    finally
    {
        _ = _gate.Release();
    }
}
```

### Validation
```csharp
var parameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidIssuer = configuration.Issuer,
    ValidateAudience = true,
    ValidAudience = options.ClientId,
    ValidateIssuerSigningKey = true,
    IssuerSigningKeys = configuration.SigningKeys,
    RequireSignedTokens = true,
    RequireExpirationTime = true,
    ValidateLifetime = true,
    ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
    LifetimeValidator = IsInItsLifetime,   // on TimeProvider; tolerates a missing notBefore
};
TokenValidationResult result = await handler.ValidateTokenAsync(idToken, parameters);
if (!result.IsValid && result.Exception is SecurityTokenSignatureKeyNotFoundException)
{
    result = await handler.ValidateTokenAsync(idToken, /* parameters built with unknownKey: true */);
}

new OpenIdConnectProtocolValidator { RequireNonce = true, RequireTimeStampInNonce = false, RequireSub = true }
    .ValidateTokenResponse(new OpenIdConnectProtocolValidationContext
    {
        ClientId = options.ClientId,
        Nonce = nonce,
        ProtocolMessage = new OpenIdConnectMessage { IdToken = idToken, AccessToken = accessToken },
        ValidatedIdToken = new JwtSecurityToken(idToken),
    });

var token = (JsonWebToken)result.SecurityToken;
bool verified = token.TryGetPayloadValue("email_verified", out bool flag) && flag;
```

### The token request
```csharp
using var body = new FormUrlEncodedContent(new Dictionary<string, string>
{
    ["grant_type"] = "authorization_code",
    ["code"] = code,
    ["redirect_uri"] = redirectAddress,
    ["client_id"] = options.ClientId,
    ["client_secret"] = options.ClientSecret,
    ["code_verifier"] = codeVerifier,
});
using HttpResponseMessage response = await client.PostAsync(configuration.TokenEndpoint, body, cancel);
```

### State, nonce, verifier and challenge
```csharp
string verifier = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
string challenge = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
```

## Change Inventory: rules, docs, tests and proofs that must follow

### Existing backend tests that change

| File | What changes |
|------|--------------|
| `ResumeConstructor.Core.IntegrationTests/Health/HealthEndpointTests.cs` | `HealthChecks_OfTheProductHost_CarryExactlyOneOfTheTwoTags` expects `[DatabaseCheckName, MailCheckName]` [VERIFIED: lines 251-254, read this session: `expected: [DatabaseCheckName, MailCheckName],`] and its comment says "The host registers exactly two checks, <c>database</c> and <c>mail</c>" (lines 238-241): both get the third check. `GetHealth_FailingCheck_SendsOnlyStatusesAndDurations` expects `[DatabaseCheckName, MailCheckName, SampleCheckName]` (lines 216-217): it gets the new name too. A constant for the new name joins `DatabaseCheckName = "database"` and `MailCheckName = "mail"` (lines 262-263). The class comment (lines 24-28) names the two checks. `GetHealth_NoFailingCheck_Returns200Healthy` (line 34) stays as it is and is kept true by the warm-up. New tests: the check is tagged `non-critical`; a host that cannot load the document reads `Degraded` and `200` |
| `…/Account/SignUpKnownAddressTests.cs` | `PostSignUp_KnownAddressWithAnotherPassword_DoesNotChangeTheStoredHash` (line 145) pins the old rule for an unverified account (same hash, same stamp). It is replaced by: a verified account is unchanged; an unverified account loses its hash, gets a new stamp, the consent rows and the language of the second sign-up; two sign-ups, then verify, then neither password signs in; after the verification the reset e-mail is queued. The class comment that says the account is not changed (lines 28-35) is rewritten. `PostSignUp_KnownUnverifiedAddress_Returns204AndQueuesTheVerificationAgain`, `PostSignUp_KnownAddress_AnswersExactlyAsANewOne` and `PostSignUp_KnownAddress_HashesThePasswordBeforeTheDuplicateCheck` must still pass unchanged; `PostSignUp_KnownAddressWithinTheMailInterval_QueuesNothingAndStillReturns204` still passes and gets a sibling for Pitfall 8 |
| `…/Infrastructure/ResumeApiFactory.cs` | `UseTestSettings` (lines 124-138) adds the `Google` settings per environment and the three new limits to its loop; the named client gets the in-process handler, with the one recorded `RS0030` exemption; the client options that the flow tests need (no automatic redirect) |
| `…/Persistence/HostProcessTests.cs` | `AddLocalOnlySettings` (lines 109-116) adds `Google__ClientId` and `Google__ClientSecret`, or `Run_DatabasePathCannotBeMade_ExitsNonZeroAfterOneDalErrorLine` loses its one line to an options failure and `Run_ProductionWithoutDatabasePath_ExitsNonZeroNamingTheSetting` names two settings |
| `…/Hosting/HostSettingsTests.cs` | `_localOnlyKeys` (lines 181-188) gets the two client keys that only the Development file holds; `_rateLimits` (line 190: `["SignUp", "SignIn", "ResendVerification", "ForgotPassword"]`) gets the three new names; the tests that name the local values and the test values follow |
| `…/Hosting/SessionStartupTests.cs`, `…/Mail/MailSettingsTests.cs`, `…/Mail/LocalMailCatcherTests.cs`, `…/Account/SignInTests.cs`, `…/Http/ProblemDetailsTests.cs`, `…/OpenApi/ApiContractTests.cs`, `…/Persistence/DatabaseStartupTests.cs` | Each starts a host outside Development through `ResumeApiFactory`. They need no edit when the factory gives every such host valid `Google` settings; several assert that an options failure names exactly one setting, which is why the factory, not each test, must supply them |
| `…/OpenApi/ProblemDocumentTests.cs` | `GetOpenApiDocument_Development_ListsTheCodesWithoutUnknown` compares the enum with a pinned list: it gets the four new codes |
| `…/Protection/RequestHeaderTests.cs` | No edit: it reads the mapped routes, so the six new changing routes are covered by themselves; the callback is a `GET` and the stand-in's token route is outside `/api` |
| `…/Account/SecretLogTests.cs` | New cases: a full Google flow, a failed redemption and a cancel leave no code, state, nonce, verifier, token, subject or address in the log |
| `…/Hosting/FreshHostLogTests.cs` | No edit; it guards the warm-up's log level |
| `ResumeConstructor.Core.ArchitectureTests` | No edit expected: `ProjectDocumentationTests` reads the solution file and each project's `docs/README.md`, so the two new projects need the file with the required sections and their allowed references; `PackageReferenceTests` is not touched (no EF Core package outside DAL) |

The existing problem codes are [VERIFIED: `ResumeConstructor.Core.API.Abstractions/Problems/ProblemCode.cs:12-53`, read this session]: `Unknown = 0`, `ValidationFailed = 1`, `InvalidCredentials = 2`, `NotSignedIn = 3`, `EmailNotVerified = 4`, `DocumentsChanged = 5`, `LinkInvalid = 6`, `RateLimited = 7`, `RequestHeaderMissing = 8`. The new ones continue at 9, each with its `[JsonStringEnumMemberName]`. The existing route constants are [VERIFIED: `ResumeConstructor.Core.API.Abstractions/ApiRoutes.cs:9-56`, read this session]: `Health = "/health"`, `ServiceStatus = "/api/service-status"`, `AccountSignUp = "/api/account/sign-up"`, `AccountVerifyEmail = "/api/account/verify-email"`, `AccountResendVerification = "/api/account/resend-verification"`, `AccountSignIn = "/api/account/sign-in"`, `AccountSignOut = "/api/account/sign-out"`, `AccountSession = "/api/account/session"`, `AccountForgotPassword = "/api/account/forgot-password"`, `AccountResetPassword = "/api/account/reset-password"`, `AccountLanguage = "/api/account/language"`.

### New backend tests (integration, through the real host)

The flow (start, page, callback) with each result code; the client's refusals through the stand-in's switches (wrong nonce, audience, issuer, expired, another key, a second use of a code, a wrong state, no cookie, a tampered cookie, an old cookie by the test clock, an `error` value, extra query values); key rollover with the test clock; every case of the linking rule; the stored rows of a Google sign-up and of the replacement of an unverified account; the ways in (add, remove, the last one refused, a second link refused, a subject in use); the stamp and the second session; the lockout and Google; the reset link for a Google-only account; sign-in with a password for a Google-only account; the three limits; the start rules (a host in another environment with `StandIn`, without id, without secret, with an `http` authority: each names the setting); the stand-in is not mapped outside Development and not with `Provider` = `Google`; the token endpoint's own refusals; the redirect address is built from the public address whatever the `Host` header says; the migration (the table, its keys, the cascade).

### Frontend tests and files that change

| File | What changes |
|------|--------------|
| `src/frontend/user-app/vite.config.ts` | the second forwarded path |
| `playwright.config.ts` | `Google__Authority` and three limits in the backend's environment |
| `e2e/account.ts` | the stand-in step and its texts; the specs of the phase beside the existing ones |
| `e2e/fixtures.ts` | no code change; its comment says the dev server forwards the prefix `/api/` and gets the second path |
| `src/app/router.tsx`, `src/app/return-path.test.ts` | the route `/sign-up/google`; `visitorOnlyPaths` becomes three; the `google` search value on `/sign-in` and `/account` |
| `src/api/generated-mocks.test.ts` | `schemaOfMock` gets the mock factories of the three new JSON answers |
| `src/api/account-calls.ts`, `account-mock-scenarios.ts`, `index.ts`, the generated client and mocks, `contract/api.json` | the new calls, the query, the scenarios; regenerated files |
| `src/shared/legal/document-versions.ts`, `tooling/document-versions.test.ts` | the constant `privacy: "2026-12-draft"` [VERIFIED: `document-versions.ts`, printed this session] gets the new name together with `Documents:PrivacyVersion`; the tooling test compares the two and needs no edit |
| the `account` and `legal` translation files, both languages | the new texts and the changed privacy policy; `pnpm run check:translations` holds them equal |
| `tsconfig` entries | only when a test-only file under `src` is added, as the context's patterns say |

### Docs that must follow

| Doc | What changes |
|-----|--------------|
| `src/backend/docs/decisions/0007-…md` (new) | the port, the client and its own key cache, the stand-in and its English page as the stated exception, the linking rule, the start rules, the warm-up, the one test-host exemption, the callback outside the published document |
| `src/backend/docs/decisions/0005-accounts-on-identity-inside-dal.md` | lines 77-78 ("those tables are not in the model") and line 83 ("Phase 3 adds Google sign-in on Identity's external-login store") get a note that the login table is now in the model, by a link to 0007 |
| `src/backend/docs/code-architecture.md` | the layer graph table (two projects), the options classes list, request protection (the one changing `GET`), sessions (the stamp after a changed way in, the cookie issued again), the linking rule as a section, health checks (the third check and the warm-up) |
| `src/backend/docs/testing.md` | lines 166-170 say that a provider over HTTP is answered "from recorded responses in `Fixtures/<provider>/`" with a filter that fails any request to another host than loopback. The locked design is the in-process stand-in on the host's own handler; the section is rewritten to describe that harness, the switches and the rule that no request leaves the process |
| `src/backend/AGENTS.md` | the project table (two rows), the sentence of `Integration.Abstractions` ("today the mail port"), the decision record list |
| `src/backend/docs/code-style.md` or the build README | only if the plan lists exemptions there; the exemption itself lives on the member |
| each touched project's `docs/README.md` | `Integration.Abstractions` (the new port), `API`, `API.Abstractions`, `Application`, `Application.Abstractions`, `DAL`, `DAL.Abstractions`, `CompositionRoot` (two registrations, the settings), `IntegrationTests` (the harness); the two new ones |
| `ResumeConstructor.Core.slnx` | two projects |
| `docs/architecture/decisions/0003-one-address-and-the-api-contract.md` | lines 31-33: "It forwards every request under `/api/` to the backend" gets the amendment, in the manner of its existing "Amended by" note at lines 5-6: it also forwards `/dev/google-stand-in/`, in development only |
| `docs/architecture/decisions/0004-error-codes-and-request-protection.md` | lines 93 ("Reading requests change nothing. A `GET`, a `HEAD` and an `OPTIONS` need no header…") and 149-150 ("A new route that reads never changes anything…"): the callback is named as the one exception, protected by the state value and the flow cookie; the four new codes join its code table |
| a new repository-wide record, or the two notes above | the documentation rules allow either; a new record `0005-…` keeps the amendment in one place |
| `src/frontend/user-app/docs/README.md` | lines 161 and 169-170 (the dev server forwards `/api/`), lines 224-226 (the summary of record 0002), the routes and the structure of the account feature |
| `src/frontend/user-app/docs/decisions/0002-dev-and-e2e-use-the-real-backend.md` | lines 18-19: the second forwarded path, by an amendment note |
| `src/frontend/user-app/docs/rule-matrix.md`, `rules.md` | row F-13 and its rule text name `/api/` as the forwarded prefix where they describe the guard; the wording follows |
| `src/frontend/AGENTS.md` | "forwards `/api/` to the backend" gets the second path |
| root `README.md` | the stand-in on the local run, the real settings (`Google__ClientId`, `Google__ClientSecret`, user secrets), the redirect addresses to register, the authority when the backend runs on another port |
| `.planning/QUESTIONS.md` | row 57 settled; the rows this research adds (Open Questions 1 to 3) |

## How each success criterion gets its browser proof through the stand-in

Every browser test runs on the real backend (port 5081, Development, `StandIn`) through the dev server (port 5174). The stand-in's page opens on the app's origin, so the guard passes. One step in `e2e/account.ts` drives the page.

| Criterion | Browser proof | Beside it (integration) |
|-----------|---------------|-------------------------|
| 1. Sign up with Google, accept the documents, an account without a password | Sign-up page, 'Continue with Google', the stand-in step with a new address, land on `/sign-up/google` with that address shown; the create action without the tick shows the consent error and the page stays; tick, create, land on `/account`; the section shows password 'not set' and Google 'connected' | the stored rows: verified, no hash, two consent rows, one login row, no queued e-mail |
| 2. Sign in with Google, the same account every time | After criterion 1's account: sign out, 'Continue with Google' with the same address, `/account` shows the same address; sign out and repeat once more | the same subject with another address of Google opens the same account, whose address did not change |
| 3. Password account connects Google; Google account adds a password | (a) `makeVerifiedAccount`, sign in, 'Connect Google', the stand-in step, back on `/account` with the connected text, sign out, sign in with Google. (b) A Google account adds a password on the account page, signs out, signs in with address and password | a subject linked elsewhere is refused with its code; the stamp renewal and the second session |
| 4. Remove one way in, not the last | With both ways: 'Disconnect Google' (or 'Remove password'), the row changes, the remaining action is shown as unavailable with its sentence; a reload shows the same | the server's refusal with the code, called directly |
| 5. Never by equal address, never an unverified account | `makeVerifiedAccount`, sign out, 'Continue with Google' with that same address: back on `/sign-in` with the text to use the password, and the session answer is still signed out (`sessionStateOf`). A second test: the box unticked gives the 'not verified by Google' text. A third: cancel gives the cancelled text | every case of the linking rule, the replacement of an unverified account, the two-sign-ups test |

Locally the browser tests run on Chromium and WebKit; Firefox runs in CI (M10: Firefox does not start on this machine).

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| `JwtSecurityTokenHandler` and synchronous `ValidateToken` | `JsonWebTokenHandler.ValidateTokenAsync` returning a `TokenValidationResult` | the 7.x and 8.x lines of the library [ASSUMED for the exact version] | The adapter reads `result.IsValid` and `result.Exception`; nothing throws on a bad token |
| `ConfigurationManager` refresh that blocked the caller | Background refresh, with a switch to bring the blocking behaviour back | present in 8.23.0 [VERIFIED: M5 and the switch name found in the assembly] | The reason for the adapter's own cache |
| `WebEncoders.Base64UrlEncode` | `System.Buffers.Text.Base64Url` | .NET 9 [ASSUMED] | Used in the probe on .NET 10 |
| Google Sign-In script in the page | Server-side code flow, no Google script | locked for this product | Nothing to allow in a later page security policy |

**Deprecated/outdated:** `Microsoft.AspNetCore.Authentication.Google` for this product (refused by CONTEXT.md); version 8.20.0 of the package (unlisted on nuget.org).

## Assumptions Log

| # | Claim | Section | Risk if Wrong |
|---|-------|---------|---------------|
| A1 | The repository's age rule for a new NuGet package is thirty days, as the earlier phases applied it | Standard Stack | If the rule is shorter, 8.25.0 or 8.26.0 could be taken; 8.23.0 passes any plausible rule, so only the choice changes, not the build |
| A2 | `ValidIssuers` with two values behaves as the single `ValidIssuer` did in the probe | Pattern 2 | A wrong-issuer test fails at once; it is in the test list |
| A3 | Google's token endpoint accepts and checks `code_verifier` for a web-server client, and sends `iss` as `https://accounts.google.com` | What Google requires | Found only in Phase 34 or when the owner tries real values; the client would fail closed |
| A4 | Replacing the leave helper's module in a component test works in the repository's browser test runner | Pattern 9, Pitfall 11 | The first component test of the phase shows it; the fallback is to pass the move function in through a prop or a context |
| A5 | `Microsoft.Bcl.Cryptography` is published from the .NET runtime repository | Package Legitimacy Audit | None for the build; the author and the advisory data were read from nuget.org |
| A6 | Calling a login method of the user manager without the mapping throws, as the comment in `AccountStore` implies | Pattern 6 | None: the mapping and the migration are added before any such call |
| A7 | The dates given for the library's API changes | State of the Art | None for the plan |
| A8 | A minimal API route handler outside `/api` enters the served OpenAPI document unless excluded (the health route is mapped another way and has no API description) | Pattern 3, Pitfall 10 | The contract tests fail at once if it is wrong the other way; `.ExcludeFromDescription()` is harmless when not needed |

## Open Questions (RESOLVED)

Each question is settled by the run default below, recorded in `.planning/QUESTIONS.md` and built by a plan.

1. **The transitive pin is 23 days old.** RESOLVED: row 74 of `.planning/QUESTIONS.md`.
   - What we know: `Microsoft.Bcl.Cryptography 10.0.16` (2026-12-08) is the only version of the 10.0 line without the advisory; it is a servicing release of the same line as the repository's other `[10.0.16]` pins.
   - What's unclear: whether the age rule is meant to hold for a security fix of a framework package.
   - Recommendation (the run's default): take the pin, because an open high advisory is the worse of the two, and list it in `.planning/QUESTIONS.md`. The same version number is already trusted for EF Core, Identity and Data Protection.

2. **The callback outside the published document.** RESOLVED: row 75 of `.planning/QUESTIONS.md`.
   - What we know: the decision lists the callback among the new routes and says the contract builds on them; the test of the published document requires a success answer for every operation; the app never calls the callback.
   - What's unclear: whether the owner wants the route visible in `contract/api.json`.
   - Recommendation (the run's default): exclude it, keep its route and its result codes as constants of `API.Abstractions`, state it in record 0007. The other way would need a declared `302` and a changed test rule, which the repository's "never weaken a check" speaks against.

3. **A second sign-up inside the mail interval (Pitfall 8).** RESOLVED: row 76 of `.planning/QUESTIONS.md`.
   - What we know: as written, the stamp is renewed and no e-mail goes out, so the first link is dead until a resend.
   - What's unclear: whether the owner prefers the earlier link to stay alive inside the interval (safe as well, because the password is removed and a verification then queues the reset e-mail).
   - Recommendation (the run's default): build the decision as written, pin the consequence with a test, list it in `.planning/QUESTIONS.md`.

4. **The form of `iss` and PKCE at the real Google (A3).** RESOLVED: row 77 of `.planning/QUESTIONS.md`.
   - Recommendation: accept both documented issuer forms now; Phase 34 proves the rest.

5. **The start route when the provider cannot be reached.** RESOLVED: row 78 of `.planning/QUESTIONS.md`.
   - What we know: no decision names its answer; the callback's failures are covered by the code "failed".
   - Recommendation (the run's default): `503` without a code, the app's general failure text, one warning in the log; a `non-critical` check already shows the state.

## Environment Availability

| Dependency | Required By | Available | Version | Fallback |
|------------|------------|-----------|---------|----------|
| .NET SDK | backend build, tests, scaffolding | yes | 10.0.404 | — |
| `dotnet-ef` (local tool) | the migration | yes | 10.0.16 (the repository's manifest; the same version scaffolded in the probe) | — |
| nuget.org | the first restore of the two new packages | yes (reached this session) | — | none; after the lock files are written, restores are locked |
| Node, pnpm | web app checks | yes | Node 24.22.1 | — |
| Vite | the dev server | yes | 8.3.5 | — |
| Chromium, WebKit (Playwright) | browser tests locally | yes | started in the probe | — |
| Firefox (Playwright) | browser tests | no on this machine (`spawn UNKNOWN`) | — | CI runs it, as the repository already states |
| Docker | — | not installed, not needed | — | — |
| A Google client, account or secret | — | not available, not needed | — | the stand-in |

**Missing dependencies with no fallback:** none.
**Missing dependencies with fallback:** Firefox locally (CI).

## Validation Architecture

### Test Framework

| Property | Value |
|----------|-------|
| Backend | xUnit v3 `[4.0.2]` on Microsoft.Testing.Platform, Shouldly `[4.3.0]`, the real host through `ResumeApiFactory` |
| Web app | Vitest (projects `tooling` and `component`, the second in Chromium with mocks), Playwright for the browser tests on the real backend |
| Config files | `src/frontend/user-app/vitest.config.ts`, `playwright.config.ts`; the backend has none beyond the project files |
| Backend quick run (one class) | in `src/backend/resume-constructor-core`: `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*<ClassName>"` (the filter was measured, M13) |
| Backend full run | `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-build` |
| Web app full run | `pnpm check:full` in `src/frontend/user-app` |

### The narrowest command that proves a change, per area

| Area | Command (backend commands from `src/backend/resume-constructor-core`, web app commands from `src/frontend/user-app`) |
|------|-----------|
| Package pins and lock files | `dotnet restore ResumeConstructor.Core.slnx --locked-mode` and `dotnet list ResumeConstructor.Core.slnx package --vulnerable --include-transitive` |
| Any backend code rule (analyzers, banned APIs, layer lists) | `dotnet build ResumeConstructor.Core.slnx -c Release` |
| New projects, their docs, the solution file, links in docs, decision records | `dotnet test --project ResumeConstructor.Core.ArchitectureTests -c Release` |
| The client and the stand-in | `dotnet test --project ResumeConstructor.Core.IntegrationTests -c Release --filter-class "*<the flow and refusal test classes>"` |
| The table and the migration | the migration test class of the phase and `--filter-class "*DatabaseStartupTests"` |
| The linking rule, the ways in | their own test classes by `--filter-class` |
| The changed password sign-up | `--filter-class "*SignUpKnownAddressTests"` and the class with the two-sign-ups tests |
| Health | `--filter-class "*HealthEndpointTests"` |
| Start rules and test-host settings | `--filter-class "*HostSettingsTests"`, the start-rule class of the phase, `--filter-class "*SessionStartupTests"`, `--filter-class "*MailSettingsTests"`, `--filter-class "*HostProcessTests"` |
| The request header, limits | `--filter-class "*RequestHeaderTests"` and the limit class of the phase |
| The published document | `--filter-class "*ApiContractTests"`, `--filter-class "*ProblemDocumentTests"`; then, with the backend running in Development, `pnpm run contract:write`, `pnpm run generate`, `pnpm run generate:check` |
| Logs | `--filter-class "*SecretLogTests"`, `--filter-class "*FreshHostLogTests"` |
| Generated mocks | `pnpm exec vitest run --project component src/api/generated-mocks.test.ts` |
| One screen or module of the app | `pnpm exec vitest run --project component <path of the test file>` |
| The router and return paths | `pnpm exec vitest run --project component src/app/return-path.test.ts` |
| Document versions, tooling checks | `pnpm run test:tooling`; `pnpm run check:translations`; `pnpm run check:matrix` |
| Types and lint after app changes | `pnpm run typecheck` and `pnpm run lint` |
| One browser spec | `pnpm exec playwright test e2e/<spec file> --project=chromium` (then `--project=webkit` for a cookie matter) |

### Phase Requirements → Test Map

| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| ACCT-06 | Google sign-up with consent makes an account without a password | browser + integration | one spec with `--project=chromium`; `--filter-class` of the sign-up class | no — made by the phase |
| ACCT-06 | Google sign-in reaches the same account by subject | browser + integration | as above | no |
| ACCT-06 | Connect Google, add a password, sign in the other way | browser + integration | as above | no |
| ACCT-06 | Remove one way in, the last one refused | browser + integration | as above | no |
| ACCT-06 | The linking rule, every case; the unverified account replaced | integration + one browser test | `--filter-class` of the linking class | no |
| ACCT-06 | The client refuses a bad token, a bad state, a used code | integration | `--filter-class` of the refusal class | no |
| ACCT-06 | The changed password sign-up (question 57) | integration | `--filter-class "*SignUpKnownAddressTests"` | yes, changed |
| ACCT-06 | Health list and fresh-host health | integration | `--filter-class "*HealthEndpointTests"` | yes, changed |
| ACCT-06 | Start rules outside Development | integration | `--filter-class` of the start-rule class | no |

### Sampling Rate

- **Per task commit:** the build, and the one or two filtered classes or the one test file of the area changed, from the table above.
- **Per plan:** the filtered classes of every area that plan touched; for a contract change also `pnpm run generate:check`.
- **Phase gate (run once, by the caller, at the end):**
  - `dotnet restore src/backend/resume-constructor-core/ResumeConstructor.Core.slnx --locked-mode`
  - `dotnet build src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release`
  - `dotnet test --solution src/backend/resume-constructor-core/ResumeConstructor.Core.slnx -c Release --no-build`
  - the coverage gate as `src/backend/docs/testing.md` shows it (section "Coverage gate")
  - in `src/frontend/user-app`: `pnpm install --frozen-lockfile`, then `pnpm check:full` (locally the browser tests with `--project=chromium --project=webkit`; CI adds Firefox)

### Wave 0 Gaps

- [ ] The two new projects with their `docs/README.md`, in the solution file: nothing else compiles against the port before they exist.
- [ ] `ResumeApiFactory`: the `Google` settings per environment and the in-process handler. Until this is in, every existing test class that starts a host fails at start, so it lands in the same plan as the adapter's options validator.
- [ ] `HostProcessTests.AddLocalOnlySettings` and `HostSettingsTests`: in that same plan.
- [ ] The stand-in step in `e2e/account.ts` and the two entries of `playwright.config.ts` and `vite.config.ts`: before the first browser spec of the phase.
- [ ] No framework is installed: both test stacks exist.

## Security Domain

`security_enforcement` is on, at ASVS level 1.

### Applicable ASVS Categories

| ASVS Category | Applies | Standard Control |
|---------------|---------|-----------------|
| V2 Authentication | yes | The code flow with state, nonce and PKCE; full ID token validation by Microsoft's library; the linking rule by subject; equal answers for a wrong address or password, also for a Google-only account; the last way in cannot be removed |
| V3 Session Management | yes | The session cookie of Phase 2; the stamp renewed on every changed way in and the cookie of this browser issued again; two short-lived, `HttpOnly`, `SameSite=Lax`, path-limited cookies, each used once |
| V4 Access Control | yes | Connect, unlink, set and remove a password, and the ways-in query need the session; a connect checks that the session's account is the one that started the flow |
| V5 Input Validation | yes | The callback reads three query values and trusts none without the cookie; `returnTo` is interpreted only by the app's safe list; the `google` value is one of a fixed list; the password length rule of Phase 2 |
| V6 Cryptography | yes | No hand-made verification; Data Protection for the cookies; the system's random generator for state, nonce and verifier (32 bytes each); `RS256` only |
| V7 Errors and Logging | yes | No code, token, state, nonce, verifier or subject in a log; one warning per provider failure, with the exception type only |
| V13 API | yes | The request header on every changing route; the one `GET` exception stated and protected by the state; rate limits on start, callback and Google sign-up |
| V14 Configuration | yes | No secret committed; start refused outside Development for the stand-in, a missing id or secret, a plain authority; the stand-in mapped in Development only |

### Known Threat Patterns for this stack

| Pattern | STRIDE | Standard Mitigation |
|---------|--------|---------------------|
| Account takeover by pre-registering an address (open question 57, finding M3, item U-02-01) | Elevation of privilege | An unverified account is never opened; it is replaced whole at a Google sign-up; a second password sign-up removes the stored password; two tests with two signers |
| Linking by equal address | Spoofing | The subject is the only key; a verified account with the same address is neither opened nor linked |
| Login CSRF and forged callbacks | Spoofing | The state compared in fixed time with the value in a protected cookie of this browser, used once |
| Code interception or injection | Tampering | PKCE S256; the client secret at the token endpoint; the exact redirect address |
| Token replay or substitution | Spoofing | The nonce, the audience, the issuer, the lifetime on the clock port, `at_hash` |
| A forged token with an unknown key id that makes the host call the provider each time | Denial of service | The least reload time of the key cache; the limit on the callback |
| A discovery document that points at a plain address | Tampering | The retriever refuses an address that is not `https` when the authority is `https` |
| Open redirect through the callback | Tampering | Every redirect is built from `App:PublicAddress` and a fixed path; `returnTo` is passed on as data |
| Session left alive after a way in changed | Elevation of privilege | The stamp renewal and the check interval of Phase 2 |
| The stand-in reachable in production | Elevation of privilege | Mapped only in Development with the provider named; the start refusal; a test in another environment |
| Telling who has an account | Information disclosure | Only a person for whom Google states the address as verified learns that an account exists; the password sign-up answers and costs the same for all three cases |
| Secrets in logs | Information disclosure | `SecretLogTests` over the whole flow |

## Sources

### Primary (HIGH confidence)
- Measurements of this session in a scratch solution on .NET SDK 10.0.404 with the repository's central package versions (M1 to M13).
- nuget.org registration and flat-container metadata of `Microsoft.IdentityModel.Protocols.OpenIdConnect`, `Microsoft.IdentityModel.Tokens` and `Microsoft.Bcl.Cryptography` (versions, dates, dependency groups, vulnerability entries).
- `https://accounts.google.com/.well-known/openid-configuration`, read this session.
- The repository's own files named in this document, read this session.

### Secondary (MEDIUM confidence)
- https://developers.google.com/identity/openid-connect/openid-connect — the request parameters, the token exchange, the ID token claims, validation, the discovery document (the page shows no date).
- https://developers.google.com/identity/protocols/oauth2/web-server — the redirect address match, `access_denied`, the `prompt` values (the page shows no date; its last part was not read).
- https://support.google.com/cloud/answer/15549257 — the rules for redirect addresses and the client secret shown once (footer ©2026).
- https://github.com/advisories/GHSA-jhxf-6qff-p2jg — named by the restore warning; the page itself was not opened.

### Tertiary (LOW confidence)
- The items of the Assumptions Log.

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH — restored, locked, built and scanned on this machine with the repository's pins.
- Architecture: HIGH for the client, the stand-in, the cookies, the dev-server forward and the login table (all run); MEDIUM for the app side (read, one point assumed: A4).
- Pitfalls: HIGH for 1 to 7, 10, 13 and 15 (each met in a probe or pinned by an existing test); MEDIUM for 8, 9, 11, 12 and 14 (reasoned from the code read).
- Google's requirements: MEDIUM — cited from Google's pages and its public discovery document; the real endpoints were not called.

**Research date:** 2026-12-31
**Valid until:** 2027-01-30 for the package facts (8.25.0 turns thirty days old on 2027-01-01 and a newer servicing release may appear); the rest holds while the pins of `Directory.Packages.props` stay.
