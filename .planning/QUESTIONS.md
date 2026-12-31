# Questions for the owner

The autonomous run of Phases 1 to 25 asks no question while it works. This file is the list the owner reads
afterwards. Each entry says what had to be decided, what the run assumed meanwhile, and what changes if the
owner decides otherwise. An entry stays open until the owner answers it.

How to read an entry:

- **Kind** is `decision` (the owner may want another answer), `input` (something only the owner has: an
  account, a key, a legal text) or `check` (a result that only a person can confirm).
- **Assumed** is what the phase was built with. The reason is in the phase's `CONTEXT.md`.
- **Cost of change** says how much work another answer means: `small` (configuration or one place in the
  code), `medium` (several places), `large` (stored data or a public contract changes).

## Open

| # | Phase | Kind | Question | Assumed meanwhile | Cost of change |
|---|-------|------|----------|-------------------|----------------|
| 1 | 1 | decision | Are the backend's routes `/api/<resource>`, with no version segment? | Yes. The app and the backend ship together; a prefix can be added later | large |
| 2 | 1 | decision | Do committed EF Core migrations for SQLite start in Phase 1, with an empty baseline, applied at every start? | Yes | medium |
| 3 | 1 | check | May the EF Core migration files be the one exemption from the rule "no source file looks generated"? | Yes, only the `Migrations/` folder of the DAL project, with a decision record | medium |
| 4 | 1 | decision | Is `i18next` with `react-i18next` the translation library? | Yes, as the research recommends | medium |
| 5 | 1 | decision | Does the backend publish its API document with the built-in OpenAPI generator of .NET? | Yes; a test compares the committed copy with the served document | small |
| 6 | 1 | decision | Is the interface language kept out of the address (no `/es/` prefix)? | Yes; the choice is kept in the browser's storage | medium |
| 7 | 1 | decision | Does the server send codes and values only, never a sentence, with every text in the app's translation files? | Yes; e-mails are the one place with server-side texts | large |
| 8 | 1 | decision | Which Spanish variant and form of address? | One neutral `es`, informal "tú"; the texts are the run's drafts | small |
| 9 | 1 | input | The design, the brand and the wording of the first screen | A placeholder start screen with the existing styles | small |
| 10 | 1 | check | `pnpm dev` now needs the running backend, and the e2e tests start a real backend. Is that acceptable? | Yes; the mock worker stays only in the component tests | small |
| 11 | 1 | decision | Which versions of the two translation packages are pinned? The newest ones were five days old and the package check flags anything that new. | `i18next` 27.2.10 and `react-i18next` 18.0.3, the newest versions older than 30 days | small |
| 12 | 1 | decision | May the Application and DAL projects use the ASP.NET Core framework reference for service registration, hosted services and health checks, instead of new package pins? | Yes, with a note in each project doc and in the decision record | medium |
| 13 | 1 | check | Outside Development a host with no `Database:Path` refuses to start and names the setting; the path under `.local/data/` is the default in Development only. Is that the wanted rule for later environments? | Yes; Phase 33 sets the real path | small |
| 14 | 1 | check | A start after a migration that was killed waits on the database lock without a log line (the README says to delete the lock row). Should the start give up after a time and say why? | No change in Phase 1; taken up with the first real schema | small |
| 15 | 1 | input | The Spanish and English texts of the start screen, the not-found screen and the error screen are drafts. Final wording, and the Spanish word for "resume" | The drafts in `src/shared/i18n/locales` | small |
| 16 | 1 | check | Frontend rule F-21 ("no test-only exception") now names one recorded exemption, FX-33: the literal-text lint rule does not cover test files. Accept, or apply the rule to test files too? | Accepted with the exemption row | small |
| 17 | 1 | check | Firefox from Playwright does not start on the developer machine (`spawn UNKNOWN`), so the Firefox browser tests are proved by CI only. Worth fixing locally? | CI is the proof for Firefox | small |
| 18 | 1 | check | Three prohibitions of the Phase 1 plans can only be confirmed by a person: no `EnsureCreated` call, no language loader or detector package, no sample or fake-contract file left. The verification and a search both found them kept. Confirm? | Kept; the phase is closed with the verification status "human needed" | small |
| 19 | 2 | decision | Are accounts built on ASP.NET Core Identity, placed inside DAL behind a port, with one recorded exemption from the entity rule for the account entity? The research proposed a project `Integration.Identity` with its own context. | Yes, in DAL: EF Core stays in DAL and there is one migration chain | large |
| 20 | 2 | decision | Is the account id a version 7 `Guid` made by the application? Every owner column of later phases carries it. | Yes | large |
| 21 | 2 | decision | Are the account routes actions under `/api/account/` (`sign-up`, `sign-in`, `sign-out`, `session`, `verify-email`, `resend-verification`, `forgot-password`, `reset-password`, `language`)? | Yes | large |
| 22 | 2 | decision | Does an error answer carry a `code` and a list of field errors, both as enums of the contract, beside `traceId`? Every later form uses this shape. | Yes; the contract rule and frontend rule F-14 change with it | large |
| 23 | 2 | decision | Are e-mails sent from a stored queue on EF Core with one worker in the backend, not inside the request and not by a job library? | Yes; a row is taken by a conditional update, with no row locks | medium |
| 24 | 2 | decision | Are the Data Protection keys kept in the database? | Yes, through the EF Core key store, a new package in DAL | medium |
| 25 | 2 | decision | Is a required custom header with `SameSite=Lax` enough against cross-site requests, with no anti-forgery token? | Yes | medium |
| 26 | 2 | input | The legal texts of the terms of service and of the privacy policy, in English and Spanish, with their version names | Draft pages `/terms` and `/privacy`, marked as drafts, version name from configuration | small |
| 27 | 2 | decision | What is the minimum age, and is it asked at sign-up? | Not asked; the draft terms name 16 | small |
| 28 | 2 | input | The mail provider, the sender name and the sender address. Until then no e-mail leaves the machine. | E-mails are written as files into `.local/mail/`; the SMTP adapter comes in Phase 34 | medium |
| 29 | 2 | decision | May a user sign in before the address is verified? | No; sign-in waits for the verification, and a reset link also verifies | small |
| 30 | 2 | decision | How long does a session last, and is there a "remember me" box? | 30 days sliding, always kept after the browser closes, no box; configuration | small |
| 31 | 2 | decision | Password rules and abuse limits | 12 to 128 characters, no character classes; lockout after 5 failed tries for 5 minutes; rate limits per address; all configuration | small |
| 32 | 2 | decision | Does a verification link or a reset link sign the user in? | No; the user signs in afterwards | small |
| 33 | 2 | check | The links in e-mails carry the token in the fragment of the address (after `#`), so no log holds it. Accept, or use the query? | Fragment | small |
| 34 | 2 | input | The wording of the three e-mails and of the account screens, in English and Spanish; e-mails are plain text | The run's drafts | small |
| 35 | 2 | decision | Is a form library or a component library wanted before the dense forms? | None in Phase 2; decided again in Phase 4 | small |
| 36 | 2 | decision | The Data Protection keys are stored in the database without encryption at rest (the framework warns at each first start). Are they to be encrypted with a key of the production host? | Not encrypted on the local run; decided with the production host (Phase 33 or 34) | medium |
| 37 | 2 | decision | The password hash uses 220,000 iterations of PBKDF2-HMAC-SHA512, the count OWASP names on 2026-12-30; a sign-in costs about 0.1 s of processor time on the developer machine. Keep it? | 220,000 in configuration; an older hash is renewed at the next sign-in | small |
| 38 | 2 | decision | A verification link can be used again inside its 24 hours; the second use changes nothing and answers success. Only the reset link is spent by use. Accept? | Yes | small |
| 39 | 2 | decision | A locked account gets the same answer as the rate limit ("too many attempts", `429`). The sign-in limit per address is a sliding window that outlasts the lockout, so five wrong passwords in a row from one client look the same for a known and an unknown address. Tries spread over a longer time, or from many addresses, can still tell them apart. Accept, or answer a locked account like a wrong password? | Same answer as the rate limit | small |
| 40 | 2 | check | The lifetimes of the links and the lockout time are counted by the library on the system clock, not on the injected clock; this is a recorded exception to the time rule, and its tests wait in real time with short lifetimes. | Accepted and recorded | small |
| 41 | 2 | decision | The account table leaves out the library's phone and second-factor columns; a later version adds them when a second factor is built. | Left out | small |
| 42 | 2 | check | Every page gets a footer with links to the terms of service and the privacy policy, so a signed-in user can read both. Wanted? | Yes | small |
| 43 | 2 | decision | Sign-up and reset have one password field with a "Show password" checkbox, and no "repeat the password" field. Accept? | Yes | small |
| 44 | 2 | check | The product name in the header becomes a link to the start page, so the language select is no longer the first stop of the Tab key; focus moves to the page title after every move inside the app. Accept? | Yes | small |
| 45 | 2 | decision | Sign-out asks no confirmation, and the start screen still has no call to action (the header links are the way in). Accept? | Yes | small |
| 46 | 2 | input | The stand-in legal texts state facts: one cookie, no tracking, what is stored, minimum age 16. A later phase that stores more or sets another cookie must change them. Final texts from the owner | The drafts, marked as drafts on the pages | small |
| 47 | 2 | decision | When an account is deleted, do its consent rows, its mail stamps and its queued e-mails go with it? | Yes: they are deleted with the account by the database. No screen deletes an account yet | medium |
| 48 | 33 | decision | On PostgreSQL two sign-ups of one address at the same moment, or two first e-mails of one kind, can both pass the check; SQLite hides this with its one write lock. Should Phase 33 add a handler for the unique violation? | Yes, as a task of Phase 33. Nothing is done before | medium |
| 49 | 2 | decision | Should a reset be refused when the new password equals the old one, and what should a wrong reset link opened by a signed-in user do? | The same password is accepted. A wrong link shows the page 'This link does not work' and the session stays; neither corner has a test | small |
| 50 | 2 | decision | Should sign-up and reset refuse a password found in a list of leaked passwords? | No check in v1. The length rule of 12 to 128 is the only rule | medium |
| 51 | 2 | decision | `Retry-After` is rounded in two places, and `Mail:PollInterval` has no upper bound. Should both be tightened? | Left as is; neither changes behaviour a user sees | small |
| 52 | 2 | decision | Should the integration test project reference the Application projects, so tests stop loading those types by name? | No reference; tests reach the types by reflection, as the layer rules allow today | small |
| 53 | 2 | decision | Safari with default settings does not stop on links with Tab (Option+Tab does). Is that acceptable for the keyboard rules of the app? | Yes: the links are native links and the browser's own rule applies. The WebKit run on Windows therefore skips link stops in keyboard tests | small |
| 54 | 33 | decision | The key ring that signs session cookies and link tokens is stored unencrypted in the product database, so a copy of the database lets its holder make sessions and reset links. How is it protected at rest, and should a host outside Development refuse to start without that? | Left unencrypted; decided with the deployment in Phase 33. Record 0006 says so | large |
| 55 | 2 | decision | A locked account answers sign-in as a wrong password, so its user gets no hint to wait or to reset the password. Accepted? | Yes: any other answer tells which addresses have accounts | small |
| 56 | 2 | decision | A known address answers a little slower than an unknown one on forgot-password (about 2 ms on loopback) and on sign-in. Move the work off the answer path? | Accepted for v1 and not changed | medium |
| 57 | 2 | decision | An unverified account made by somebody else keeps that person's password after the owner signs up again and verifies. Should the later sign-up replace the password? | The first password stays, as the phase decided; the owner can reset it. Phase 3 (Google sign-in) must settle this before it links a Google identity to an existing account, because an account somebody else made in advance is the same risk there | medium |
| 58 | 2 | decision | Should `429` on verify-email and reset-password, and `413` for a body over 16384 bytes, be named in the published contract, and should the link routes and the body cap get settings of their own? | Not in the contract; the pages show the general failed text. The link routes reuse the limits of the routes that send the links; the cap is a constant | small |
| 59 | 2 | decision | The mail worker sends at most 20 e-mails per pass, nothing caps the e-mails to one account per hour or day, and a region language code such as `es-419` gets the English e-mail. Change before real sending? | Left as is until a real mail provider is chosen | medium |
| 60 | 2 | decision | A reset or verification link stays in the browser's history list after use (the token is single use and short-lived). Is more wanted? | See the frontend review; nothing more unless its fix is contained | small |
| 61 | 2 | decision | After 'Use another address' the sign-up form comes back with the consent box still ticked. Should it come back unticked? | It stays ticked: the visitor already agreed in this visit. A test pins it | small |
| 62 | 2 | check | The UI review left nine minor findings and a list of what only a person or a screen reader can judge (`02-UI-REVIEW.md`): among them the trace id missing when a coded problem shows the general failed text, and whether the 'link does not work' alert is announced at first paint. Which should be fixed? | None fixed; the one major finding (the sent text of the inbox view ran across the page) is fixed | small |
| 63 | 3 | input | The Google OAuth client: client id and secret, the consent screen (name, support address, links to the terms and the privacy policy, scopes `openid` and `email`), and the redirect addresses `<public address>/api/account/google/callback` (on the local run `http://localhost:5173/api/account/google/callback`) | A local stand-in provider on local runs and in tests. The real client is settings only (`Google:ClientId`, `Google:ClientSecret`, through environment variables or user secrets, never committed). A host outside Development refuses to start with the stand-in or without the two values | small |
| 64 | 3 | decision | The linking rule: a Google sign-in opens an account only through a stored link, never because the addresses are equal. A verified password account is told to sign in and connect Google on the account page. Should equal verified addresses link by themselves? | No | medium |
| 65 | 3 | decision | Settles row 57. A Google sign-up replaces an unverified account of the same address whole. A second password sign-up for an unverified address removes its password; after verifying, the set-password link is sent. So a person who signs up twice before verifying sets the password by e-mail. Accept, or ask for the password on the verification page? | As described | medium |
| 66 | 3 | decision | Are the eight new routes under `/api/account/` right, with `GET /api/account/google/callback` as the address registered at Google? | Yes | medium |
| 67 | 3 | decision | New backend dependency `Microsoft.IdentityModel.Protocols.OpenIdConnect` in a new project `Integration.Google`, with the provider behind a port, in place of the framework's Google handler that the research named. Accept? | Yes | medium |
| 68 | 3 | decision | Outside Development a host cannot run without Google sign-in (the research called it optional). Is a switch wanted that turns it off and hides the buttons? | No switch | small |
| 69 | 3 | decision | A signed-in user adds or removes a way in with the session alone: no password is asked again and no notice e-mail is sent; other sessions end. A reset link also sets a password on an account that has only Google. Accept? | Yes | medium |
| 70 | 3 | decision | Only the identifier of the Google account is stored: no address, name or picture from Google. The account page does not say which Google account is connected, and the account keeps its own address when the Google address changes. Accept? | Yes | small |
| 71 | 3 | input | Google's rules for the look of its sign-in button, and the wording of the new screens in English and Spanish | A plain button 'Continue with Google'; the run's drafts Google's branding guidelines ask that a custom button always shows the colour 'G' logo, so the plain text button does not follow them yet | small |
| 72 | 3 | check | The draft privacy policy now states that the Google identifier is stored, that two short-lived cookies are set during a Google sign-in and that sign-in data is exchanged with Google; its version name changes. Final text from the owner | The drafts | small |
| 73 | 3 | check | The stand-in's page is a developer page in English served by the backend under `/dev/google-stand-in/`, in Development only; the dev server forwards that path beside `/api/`. It is a recorded exception to the translation rule and an amendment of record 0003. Accept? | Yes | small |
| 74 | 3 | decision | The OpenID Connect package pulls in `Microsoft.Bcl.Cryptography`, whose versions before 10.0.16 carry a high advisory; 10.0.16 is 23 days old, younger than the thirty-day age rule for new packages. Is the pin accepted? | Yes: `[10.0.16]` is pinned because every older version is vulnerable; the main package is pinned at `[8.23.0]`, the newest version older than thirty days | small |
| 75 | 3 | decision | The Google callback answers only redirects. Is it left out of the published API contract? | Yes: it is excluded, and its route and result codes are constants of the contract project | small |
| 76 | 3 | decision | A second sign-up for an unverified address inside the mail interval removes the password and ends the first link, while no new e-mail goes out, so the first e-mail's link stops working until the visitor asks for the e-mail again. Accepted? | Yes: the other choice lets somebody who signed up first keep their password on the account | medium |
| 77 | 34 | check | Google's pages read for this phase do not say whether PKCE is enforced for a web-server client, nor which of the two forms of `iss` the real tokens carry. Both forms are accepted and PKCE is always sent; the first run against the real Google client has to prove it | Both handled in code; unproved until a real client exists | small |
| 78 | 3 | decision | When the identity provider cannot be reached, what does the start of a Google sign-in answer? | `503` as a problem body without a code; the page shows the general failed text | small |

## Answered

| # | Phase | Question | Answer | Date |
|---|-------|----------|--------|------|
