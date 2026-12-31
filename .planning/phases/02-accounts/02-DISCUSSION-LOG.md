# Phase 2: Accounts - Discussion Log

> **Audit trail only.** Do not use as input to planning, research, or execution agents.
> Decisions are captured in CONTEXT.md — this log preserves the alternatives considered.

**Date:** 2026-12-30
**Phase:** 02-accounts
**Areas discussed:** Where sign-in sits in the backend, Session and request protection, Account rules, E-mail: catching, queue and texts, Terms, privacy policy and language, Screens and the HTTP contract

No question was put to the owner: the run decides every grey area by its safest default. Each table shows the options that were weighed for one question.

---

## Where sign-in sits in the backend

**Q1: What stores accounts, hashes passwords and makes the link tokens?**

| Option | Description | Selected |
|--------|-------------|----------|
| ASP.NET Core Identity with own endpoints | The framework's user manager, hashing, lockout and tokens; the product writes the routes | ✓ |
| Identity's ready-made endpoint group | Fixed routes and shapes that break the contract rules, and an answer that tells who has an account | |
| Hand-written store with the framework's password hasher | Own tables that follow the entity rule; own tokens and lockout to write and to get right | |

**Q2: Where does Identity live in the layer graph?**

| Option | Description | Selected |
|--------|-------------|----------|
| Inside DAL, behind a port of DAL.Abstractions | One context, one migration chain, one transaction with the queue; EF Core stays in DAL | ✓ |
| A project Integration.Identity with its own context | What the research proposed; needs EF Core outside DAL and a second migration chain | |
| Identity types used directly by Application and API | Least code; breaks 'Application uses no infrastructure type' | |

**Q3: Which type is the id of an account?**

| Option | Description | Selected |
|--------|-------------|----------|
| Guid, version 7, made by the application | Not guessable in order of sign-up from outside the product, the same on both databases | ✓ |
| A number from the database | Short; made differently by SQLite and PostgreSQL, and shows how many accounts exist | |
| Identity's default string id | A Guid as text; wider keys in every owner column | |

**Q4: Who issues and checks the session cookie?**

| Option | Description | Selected |
|--------|-------------|----------|
| Plain cookie authentication in API, stamp checked through an Application port | No Identity type above DAL | ✓ |
| Identity's sign-in manager and its cookie schemes | Ready-made stamp check; API would need the account entity of DAL | |

**Q5: Where are the Data Protection keys kept?**

| Option | Description | Selected |
|--------|-------------|----------|
| In the database, through the EF Core key store | The same on every machine and later in a container; one more package and table | ✓ |
| The default place of the machine | Nothing to build; a container loses the keys, and sessions and links break | |
| A folder from a setting | No package; a second thing to back up beside the database | |

**User's choice:** decided by the run default
**Notes:** Identity is the conventional choice and the one the research names. DAL is taken over a new integration project because no existing rule has to be weakened. The entity rule gets one recorded exemption, for the account entity.

---

## Session and request protection

**Q1: How long does a session last?**

| Option | Description | Selected |
|--------|-------------|----------|
| Always persistent, 30 days sliding, from configuration | Meets 'still signed in after the browser is closed' with no extra box | ✓ |
| A 'remember me' box, session cookie without it | A choice for shared computers; one more control and two paths to test | |
| Always persistent, 14 days | Shorter risk window; more sign-ins | |

**Q2: What stands against cross-site requests?**

| Option | Description | Selected |
|--------|-------------|----------|
| SameSite=Lax, JSON only, and a required custom header | No token to fetch; one check in API and one line in the transport | ✓ |
| An anti-forgery token | The framework's own mechanism; needs a route that gives the token and a check on every JSON route | |
| SameSite alone | Nothing to build; one layer only | |

**Q3: Is the cookie Secure on the local run?**

| Option | Description | Selected |
|--------|-------------|----------|
| By a setting: always, except in the Development settings | The local run stays on HTTP and works on WebKit | ✓ |
| Always, with HTTPS on the local run | The same as production; a certificate to trust on every machine and in CI | |

**Q4: Which abuse limits are built?**

| Option | Description | Selected |
|--------|-------------|----------|
| The built-in rate limiter per address, Identity's lockout, one e-mail a minute per account | No package; numbers in configuration | ✓ |
| Lockout only | Less to build; sign-up and the e-mail routes stay open to flooding | |
| A challenge for humans | Strong; a third party and a foreign origin | |

**User's choice:** decided by the run default
**Notes:** The lifetime and the limits are configuration, so another answer is one value.

---

## Account rules

**Q1: May a user sign in before the address is verified?**

| Option | Description | Selected |
|--------|-------------|----------|
| No, sign-in waits for the verification | Every signed-in user owns the address; fewer states in later phases | ✓ |
| Yes, with a notice until verified | Less friction; an account can sit on an address its user does not own | |

**Q2: Which password rules?**

| Option | Description | Selected |
|--------|-------------|----------|
| At least 12 characters, at most 128, no character classes | Length over composition, as the research advises | ✓ |
| At least 8 characters | Less friction; weaker | |
| Identity's defaults (6 characters, four classes) | Nothing to set; the pattern the research warns against | |

**Q3: What does sign-up answer for an address that has an account?**

| Option | Description | Selected |
|--------|-------------|----------|
| The same as for a new address, and an e-mail to the owner | Tells nobody who has an account | ✓ |
| 'This address is already registered' | Clear to the user; shows who has an account | |

**Q4: Does a link sign the user in?**

| Option | Description | Selected |
|--------|-------------|----------|
| No, the user signs in afterwards | A link opened by someone else gives no session | ✓ |
| Yes, after verifying and after a reset | One step less | |

**Q5: How long is a link valid?**

| Option | Description | Selected |
|--------|-------------|----------|
| Verification 24 hours, reset 1 hour | A short window for the stronger link | ✓ |
| One day for both | One setting | |

**User's choice:** decided by the run default
**Notes:** A reset also verifies the address. The token is used by a POST only, so a mail scanner cannot spend it.

---

## E-mail: catching, queue and texts

**Q1: How are e-mails caught on the local run?**

| Option | Description | Selected |
|--------|-------------|----------|
| A file per e-mail in a folder under `.local/` | Nothing to install; the developer and the tests read files | ✓ |
| A mail catcher program on the machine, over SMTP | A web page to read mail; one more program to install and to start, also in CI | |
| A route of the backend that lists caught e-mails | Easy for tests; a route that must never exist in production | |

**Q2: Is the SMTP adapter built now?**

| Option | Description | Selected |
|--------|-------------|----------|
| No, in Phase 34, behind the same port | No package and no code that this phase cannot prove | ✓ |
| Yes, with MailKit, tested against a local SMTP listener | Ready early; a new package, and a second one or a program for the test | |

**Q3: Are e-mails sent in the request or from a stored queue?**

| Option | Description | Selected |
|--------|-------------|----------|
| A stored queue on EF Core with one worker | The account and its e-mail are saved together; a slow or failing mail server does not fail sign-up | ✓ |
| In the request | Least to build; a failed send loses the e-mail or fails the sign-up | |
| A job library | Ready-made; a package with its own tables and SQL | |

**Q4: What does a queue row hold?**

| Option | Description | Selected |
|--------|-------------|----------|
| The kind, the account and the language; the token is made when the e-mail is sent | No token at rest | ✓ |
| The finished e-mail with its link | A simple worker; link tokens stored in the clear | |

**Q5: Which form have the e-mails?**

| Option | Description | Selected |
|--------|-------------|----------|
| Plain text, English and Spanish, as the backend's translation files | Nothing to design; reads everywhere | ✓ |
| HTML with a text part | The usual look; needs a design the owner has not given | |

**User's choice:** decided by the run default
**Notes:** The roadmap asks that a stored queue works on both databases without the row locks of PostgreSQL: a row is taken by a conditional update through EF Core.

---

## Terms, privacy policy and language

**Q1: Where are the two documents until the lawyer's texts exist?**

| Option | Description | Selected |
|--------|-------------|----------|
| Two pages of the app with draft texts in both languages, marked as drafts | Meets 'can read them from the sign-up form' on the local run | ✓ |
| Links to addresses from configuration | Nothing to write; no page to open on the local run, and a foreign origin | |

**Q2: How is the acceptance asked?**

| Option | Description | Selected |
|--------|-------------|----------|
| One checkbox for both documents, not ticked | One clear act | ✓ |
| Two checkboxes | Separate proof per document; more to click | |
| A sentence under the button, no box | Least friction; weaker proof | |

**Q3: What is stored as proof?**

| Option | Description | Selected |
|--------|-------------|----------|
| One row per document with the version name the user saw and the time | Later versions can be asked again | ✓ |
| One time stamp on the account | One column; does not say which text | |

**Q4: Is an age asked?**

| Option | Description | Selected |
|--------|-------------|----------|
| No; the draft terms name 16 | The minimum age is not set by the owner | ✓ |
| A box 'I am 16 or older' | A second proof; fixes a number the owner has not chosen | |

**Q5: Is the interface language kept with the account?**

| Option | Description | Selected |
|--------|-------------|----------|
| Yes, as a language code, set at sign-up and by the switcher | E-mails use it; a new language needs no contract change | ✓ |
| No, the e-mail request carries the language each time | Nothing stored; a forgot-password e-mail from another browser may come in the wrong language | |

**User's choice:** decided by the run default
**Notes:** The legal texts and the minimum age are on the questions list as inputs of the owner.

---

## Screens and the HTTP contract

**Q1: Which shape have the account routes?**

| Option | Description | Selected |
|--------|-------------|----------|
| Actions under `/api/account/` (`sign-up`, `sign-in`, …) | Reads as what the user does; one tag | ✓ |
| Resources (`/api/accounts`, `/api/sessions`, `/api/password-resets`) | Closer to REST; several tags and less plain names | |

**Q2: Where is the token in a link?**

| Option | Description | Selected |
|--------|-------------|----------|
| In the fragment of the address | No server or proxy log holds it | ✓ |
| In the query | The usual shape; the token reaches the logs of whatever serves the page | |

**Q3: Which shape has an error answer?**

| Option | Description | Selected |
|--------|-------------|----------|
| Problem details with `code` and a list of field errors, all as contract enums | One shape for rule errors and field errors; no sentence | ✓ |
| The framework's validation problem details | Ready-made; its `errors` hold sentences | |
| A code only | Simple; a form cannot mark the field | |

**Q4: What does a signed-in user land on?**

| Option | Description | Selected |
|--------|-------------|----------|
| A small `/account` page with the e-mail address | The one protected page that criterion 4 needs | ✓ |
| The start screen with a signed-in state | No new page; nothing proves 'cannot open the pages of the account' | |

**Q5: Is a form library or a component library added?**

| Option | Description | Selected |
|--------|-------------|----------|
| No; React, Zod and new `shared/ui` parts | Five small forms; no new dependency | ✓ |
| A form library now | Ready for the dense forms of Phase 4; a dependency and a record before it is needed | |

**User's choice:** decided by the run default
**Notes:** The error shape changes the 'Published contract' rule on error answers and the frontend rule F-14, openly, with their proofs.

---

## Decided autonomously

[auto] [Where sign-in sits in the backend] — Q: "Is a Domain project created now?" → Selected: "No; the account entity is an Identity type inside DAL, the consent and queue entities are internal to DAL, and the ports speak DTOs" (reversible technical — decided autonomously: a project is a folder and a solution entry)
[auto] [Where sign-in sits in the backend] — Q: "Which Identity parts are registered?" → Selected: "The core services with the EF Core stores and the token providers, with no roles; the external-login table when Phase 3 needs it" (reversible technical — decided autonomously: a later migration adds a table)
[auto] [Where sign-in sits in the backend] — Q: "How are the tables and columns named?" → Selected: "Explicit snake_case names in the mapping, singular table names, with no naming package" (reversible technical — decided autonomously: Phase 33 makes the migration chain again, and the names live in the mapping only)
[auto] [Where sign-in sits in the backend] — Q: "How are times stored so that both databases compare and sort them alike?" → Selected: "One model-wide convention in the context, with a test of a comparison and an order" (reversible technical — decided autonomously: the convention is one place, and Phase 33 writes the chain again)
[auto] [Where sign-in sits in the backend] — Q: "How does the user id reach Application?" → Selected: "API reads it from the cookie's principal and passes it as an argument" (reversible technical — decided autonomously: no stored user data exists yet)
[auto] [Session and request protection] — Q: "Is HTTPS needed on the local run?" → Selected: "No; the cookie's Secure flag follows the request in the Development settings only" (reversible technical — decided autonomously: it is one setting)
[auto] [Session and request protection] — Q: "Where are the rate limits and the header check registered?" → Selected: "In the API project, with the numbers bound from configuration" (reversible technical — decided autonomously: it is local to the HTTP layer)
[auto] [Session and request protection] — Q: "Which client address do the limits use?" → Selected: "The address of the connection; forwarded headers come with the proxy in Phase 33" (reversible technical — decided autonomously: it is one place in the limiter's setup)
[auto] [Account rules] — Q: "Where are the rules of the account checked?" → Selected: "By hand in Application, with no validation library; the app repeats the simple ones with Zod" (reversible technical — decided autonomously: the checks are local functions)
[auto] [Account rules] — Q: "Is a list of leaked or common passwords checked?" → Selected: "No" (reversible technical — decided autonomously: a check can be added in one use case)
[auto] [Account rules] — Q: "How do the two links get different lifetimes?" → Selected: "A token provider of its own for the reset link" (reversible technical — decided autonomously: it is registration code)
[auto] [E-mail: catching, queue and texts] — Q: "Where does the worker live, and how does it get scoped services?" → Selected: "A hosted service that the Application layer registers, with the recorded suppression where it opens a scope" (reversible technical — decided autonomously: it is local to one class)
[auto] [E-mail: catching, queue and texts] — Q: "How does the worker learn of a new row?" → Selected: "A signal inside the process after the save, plus a poll driven by TimeProvider" (reversible technical — decided autonomously: it is local to the worker)
[auto] [E-mail: catching, queue and texts] — Q: "Which file format does the catcher write?" → Selected: "One UTF-8 file per e-mail that a person can read and a test can parse" (reversible technical — decided autonomously: only the catcher and the test helpers read it)
[auto] [E-mail: catching, queue and texts] — Q: "How do the tests read the e-mails?" → Selected: "Each test host and each browser-test run gets a temp mail folder and reads its files" (reversible technical — decided autonomously: it is test setup)
[auto] [E-mail: catching, queue and texts] — Q: "Which format have the e-mail translation files?" → Selected: "JSON files as embedded resources, not .resx" (reversible technical — decided autonomously: the files are read in one class)
[auto] [Terms, privacy policy and language] — Q: "Where does the app get the version names of the two documents?" → Selected: "From one constant of the app's legal module; a browser test signs up, so a mismatch fails a test" (reversible technical — decided autonomously: it is one constant and one setting)
[auto] [Screens and the HTTP contract] — Q: "How does the app know who is signed in?" → Selected: "One TanStack Query for GET session; the router guards read it" (reversible technical — decided autonomously: it is local to the api module and the router)
[auto] [Screens and the HTTP contract] — Q: "Where does the account code live in the app?" → Selected: "Feature folders under src/features/, with the session query and the calls in the api module" (reversible technical — decided autonomously: folders can be moved)
[auto] [Screens and the HTTP contract] — Q: "Which decision records are written?" → Selected: "Backend 0005 and 0006, and a repository-wide record for the error shape and the cross-site rule" (reversible technical — decided autonomously: a record is a document, and a later record can supersede it)
[auto] [Screens and the HTTP contract] — Q: "Which proof belongs to which success criterion?" → Selected: "Browser tests for each of the five criteria, with integration tests for the refusals, the cookie lifetime and the second use of a link" (reversible technical — decided autonomously: tests can be added or moved without touching the product)

## Claude's Discretion

- Names of ports, DTOs, routes, enums, the cookie, the custom header, settings, translation keys and the mail catcher project.
- The exact shape of the account port and of the one transaction of a sign-up.
- The numbers of the limits and of the queue, as configuration.
- The mapping of the Identity tables and the key table in the one context.
- The layout and the CSS of the forms, the header links and the two document pages.

## Deferred Ideas

- Google sign-in, linking, accounts without a password, password change in the settings: Phase 3.
- Per-user isolation and the per-user unit of work; a form library and a component library: Phase 4.
- The general check of e-mail texts across languages: Phase 12.
- Account rows in the export and the deletion; clean-up of never-verified accounts: Phase 20.
- Queue proof with two workers on PostgreSQL, forwarded headers, HTTPS: Phase 33.
- The SMTP adapter, the real mail provider and the delivery test: Phase 34.
- Final legal texts, the minimum age, asking again for a new version: when the owner gives them.
- HTML e-mails; changing the e-mail address; 'sign out everywhere'; leaked-password check; passkeys; a second factor: later.
